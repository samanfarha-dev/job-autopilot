using JobAutopilot.Application.Abstractions;
using JobAutopilot.Application.Common;
using JobAutopilot.Application.Contracts;
using JobAutopilot.Domain.Common;
using JobAutopilot.Domain.Matching;
using JobAutopilot.Domain.Skills;

namespace JobAutopilot.Application.Services;

public sealed class MatchService(
    IResumeRepository resumes,
    IJobDescriptionRepository jobs,
    IMatchReportRepository reports,
    IMatchAnalyzer analyzer,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<MatchReportDto>> GenerateReportAsync(
        CreateMatchReportRequest request, CancellationToken cancellationToken = default)
    {
        var resume = await resumes.GetAsync(request.ResumeId, cancellationToken);
        if (resume is null)
        {
            return Errors.ResumeNotFound(request.ResumeId);
        }

        var job = await jobs.GetAsync(request.JobDescriptionId, cancellationToken);
        if (job is null)
        {
            return Errors.JobNotFound(request.JobDescriptionId);
        }

        var analysis = await analyzer.AnalyzeAsync(resume, job, cancellationToken);
        if (!analysis.IsSuccess)
        {
            return analysis.Error!;
        }

        MatchReport report;
        try
        {
            var a = analysis.Value;

            // Never trust the model's skill lists on their own: check every claimed match against the
            // resume text, and fill in what a deterministic match finds but the model left out.
            var index = ResumeSkillIndex.Build(resume);
            var deterministic = SkillMatcher.Match(index, job.RequiredSkills, job.NiceToHaveSkills);
            var skills = SkillMatcher.Reconcile(index, deterministic, a.MatchedSkills, a.MissingSkills);

            report = MatchReport.Create(
                resume, job, new MatchScore(a.Score),
                skills.Matched, skills.Missing, a.Strengths, a.Gaps, a.Recommendations,
                a.Summary, a.ModelId, clock.UtcNow);
        }
        catch (DomainException ex)
        {
            // The analyzer returned something that breaks a report invariant (e.g. score out of range).
            return Error.AnalyzerFailure("analyzer.invalid_output", ex.Message);
        }

        reports.Add(report);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return MatchReportDto.From(report);
    }

    public async Task<Result<MatchReportDto>> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var report = await reports.GetAsync(id, cancellationToken);
        return report is null ? Errors.MatchReportNotFound(id) : MatchReportDto.From(report);
    }

    public async Task<Result<IReadOnlyList<MatchReportDto>>> ListByResumeAsync(
        Guid resumeId, CancellationToken cancellationToken = default)
    {
        if (await resumes.GetAsync(resumeId, cancellationToken) is null)
        {
            return Errors.ResumeNotFound(resumeId);
        }

        var list = await reports.ListByResumeAsync(resumeId, cancellationToken);
        return Result<IReadOnlyList<MatchReportDto>>.Success(list.Select(MatchReportDto.From).ToList());
    }
}
