namespace JobAutopilot.Domain.Skills;

/// <summary>Deterministic skill coverage of a job by a resume, computed without the AI.</summary>
public sealed record SkillMatch(
    IReadOnlyList<string> MatchedRequired,
    IReadOnlyList<string> MissingRequired,
    IReadOnlyList<string> MatchedNiceToHave,
    IReadOnlyList<string> MissingNiceToHave)
{
    /// <summary>Share of required skills the resume backs up, from 0 to 1. A job with none is fully covered.</summary>
    public double RequiredCoverage
    {
        get
        {
            var total = MatchedRequired.Count + MissingRequired.Count;
            return total == 0 ? 1d : (double)MatchedRequired.Count / total;
        }
    }
}

/// <summary>The analyzer's skill lists after they are checked against the resume.</summary>
/// <param name="Matched">Skills the resume backs up: the analyzer's grounded matches plus any it missed.</param>
/// <param name="Missing">Required or reported-missing skills the resume does not back up.</param>
/// <param name="Ungrounded">Skills the analyzer claimed as matched that the resume never mentions. They are dropped.</param>
public sealed record ReconciledSkills(
    IReadOnlyList<string> Matched,
    IReadOnlyList<string> Missing,
    IReadOnlyList<string> Ungrounded);

public static class SkillMatcher
{
    public static SkillMatch Match(ResumeSkillIndex resume, IEnumerable<string> required, IEnumerable<string> niceToHave)
    {
        ArgumentNullException.ThrowIfNull(resume);

        var (matchedRequired, missingRequired) = Split(resume, required);
        var (matchedNice, missingNice) = Split(resume, niceToHave);
        return new SkillMatch(matchedRequired, missingRequired, matchedNice, missingNice);
    }

    /// <summary>
    /// Enforces "never invent experience": keeps only analyzer matches the resume backs up, adds
    /// deterministic matches the analyzer left out, and never lists a backed-up skill as missing.
    /// </summary>
    public static ReconciledSkills Reconcile(
        ResumeSkillIndex resume,
        SkillMatch deterministic,
        IEnumerable<string> analyzerMatched,
        IEnumerable<string> analyzerMissing)
    {
        ArgumentNullException.ThrowIfNull(resume);
        ArgumentNullException.ThrowIfNull(deterministic);

        var claimed = Clean(analyzerMatched);
        var ungrounded = claimed.Where(s => !resume.Contains(s)).ToList();

        var matched = claimed
            .Where(resume.Contains)
            .Union(deterministic.MatchedRequired, SkillComparer.Instance)
            .Union(deterministic.MatchedNiceToHave, SkillComparer.Instance)
            .ToList();

        // Seed the set with every matched skill, then let Add() reject duplicates and contradictions.
        var seen = new HashSet<string>(matched, SkillComparer.Instance);
        var missing = new List<string>();
        foreach (var skill in deterministic.MissingRequired.Concat(Clean(analyzerMissing)))
        {
            if (!resume.Contains(skill) && seen.Add(skill))
            {
                missing.Add(skill);
            }
        }

        return new ReconciledSkills(matched, missing, ungrounded);
    }

    private static (List<string> Matched, List<string> Missing) Split(ResumeSkillIndex resume, IEnumerable<string> skills)
    {
        var matched = new List<string>();
        var missing = new List<string>();
        foreach (var skill in Clean(skills))
        {
            (resume.Contains(skill) ? matched : missing).Add(skill.Trim());
        }

        return (matched, missing);
    }

    /// <summary>Drops blanks and spelling-level duplicates, keeping first-seen order.</summary>
    private static List<string> Clean(IEnumerable<string>? skills) =>
        (skills ?? [])
            .Where(s => SkillNormalizer.Normalize(s).Length > 0)
            .Select(s => s.Trim())
            .Distinct(SkillComparer.Instance)
            .ToList();
}
