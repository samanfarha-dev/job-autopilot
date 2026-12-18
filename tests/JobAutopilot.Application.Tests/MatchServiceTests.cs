using JobAutopilot.Application.Abstractions;
using JobAutopilot.Application.Contracts;
using JobAutopilot.Application.Services;
using JobAutopilot.Domain.Jobs;
using JobAutopilot.Domain.Matching;
using JobAutopilot.Domain.Resumes;
using NSubstitute;

namespace JobAutopilot.Application.Tests;

public class MatchServiceTests
{
    private readonly IResumeRepository _resumes = Substitute.For<IResumeRepository>();
    private readonly IJobDescriptionRepository _jobs = Substitute.For<IJobDescriptionRepository>();
    private readonly IMatchReportRepository _reports = Substitute.For<IMatchReportRepository>();
    private readonly IMatchAnalyzer _analyzer = Substitute.For<IMatchAnalyzer>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IClock _clock = Substitute.For<IClock>();

    [Fact]
    public async Task Report_keeps_only_skills_the_resume_backs_up()
    {
        var ct = TestContext.Current.CancellationToken;
        var resume = Resume.Create("Sam", "Five years of C# and EF Core on SQL Server.", [], DateTimeOffset.UnixEpoch);
        var job = JobDescription.Create(
            "Senior .NET Engineer", "Acme", "We need C#, SQL Server and Kubernetes.",
            ["C#", "SQL Server", "Kubernetes"], ["Azure"], DateTimeOffset.UnixEpoch);
        _resumes.GetAsync(resume.Id, ct).Returns(resume);
        _jobs.GetAsync(job.Id, ct).Returns(job);
        _analyzer.AnalyzeAsync(resume, job, ct).Returns(new MatchAnalysis(
            Score: 70,
            MatchedSkills: ["csharp", "Kubernetes"],   // Kubernetes is invented
            MissingSkills: ["Azure"],
            Strengths: ["Solid C# background"],
            Gaps: [],
            Recommendations: [],
            Summary: "Good fit.",
            ModelId: "test-model"));
        var service = new MatchService(_resumes, _jobs, _reports, _analyzer, _unitOfWork, _clock);

        var result = await service.GenerateReportAsync(new CreateMatchReportRequest(resume.Id, job.Id), ct);

        result.IsSuccess.ShouldBeTrue();
        result.Value.MatchedSkills.ShouldBe(["csharp", "SQL Server"]);
        result.Value.MissingSkills.ShouldBe(["Kubernetes", "Azure"]);
        _reports.Received(1).Add(Arg.Any<MatchReport>());
        await _unitOfWork.Received(1).SaveChangesAsync(ct);
    }
}
