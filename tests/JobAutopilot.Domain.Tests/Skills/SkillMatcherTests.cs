using JobAutopilot.Domain.Resumes;
using JobAutopilot.Domain.Skills;

namespace JobAutopilot.Domain.Tests.Skills;

public class SkillMatcherTests
{
    private const string ResumeText = """
        Senior engineer. Built REST APIs in C# on ASP.NET Core with EF Core and SQL Server.
        Front end in React.js; deployed to Azure.
        """;

    private static readonly ResumeSkillIndex Index = ResumeSkillIndex.Build(
        Resume.Create("Sam", ResumeText, ["Docker"], DateTimeOffset.UnixEpoch));

    [Theory]
    [InlineData("csharp")]
    [InlineData("Entity Framework Core")]
    [InlineData("MS SQL")]
    [InlineData("React")]
    [InlineData("Docker")]
    [InlineData("Microsoft Azure")]
    public void Index_finds_skills_in_text_and_list_under_any_spelling(string skill) =>
        Index.Contains(skill).ShouldBeTrue();

    [Theory]
    [InlineData("Kubernetes")]
    [InlineData("Java")]
    [InlineData("")]
    public void Index_does_not_find_skills_the_resume_never_mentions(string skill) =>
        Index.Contains(skill).ShouldBeFalse();

    [Fact]
    public void Match_splits_required_and_nice_to_have_by_resume_evidence()
    {
        var match = SkillMatcher.Match(
            Index,
            required: ["C#", "SQL Server", "Kubernetes", "csharp"],
            niceToHave: ["Azure", "Kafka"]);

        match.MatchedRequired.ShouldBe(["C#", "SQL Server"]);
        match.MissingRequired.ShouldBe(["Kubernetes"]);
        match.MatchedNiceToHave.ShouldBe(["Azure"]);
        match.MissingNiceToHave.ShouldBe(["Kafka"]);
        match.RequiredCoverage.ShouldBe(2d / 3, tolerance: 1e-9);
    }

    [Fact]
    public void Coverage_is_full_when_job_lists_no_required_skills() =>
        SkillMatcher.Match(Index, [], []).RequiredCoverage.ShouldBe(1d);

    [Fact]
    public void Reconcile_drops_matches_the_resume_cannot_back_up()
    {
        var deterministic = SkillMatcher.Match(Index, ["C#"], []);

        var result = SkillMatcher.Reconcile(Index, deterministic, analyzerMatched: ["C#", "Kubernetes"], analyzerMissing: []);

        result.Matched.ShouldBe(["C#"]);
        result.Ungrounded.ShouldBe(["Kubernetes"]);
    }

    [Fact]
    public void Reconcile_adds_deterministic_matches_the_analyzer_left_out()
    {
        var deterministic = SkillMatcher.Match(Index, ["C#", "SQL Server"], ["Azure"]);

        var result = SkillMatcher.Reconcile(Index, deterministic, analyzerMatched: ["csharp"], analyzerMissing: []);

        result.Matched.ShouldBe(["csharp", "SQL Server", "Azure"]);
    }

    [Fact]
    public void Reconcile_never_lists_a_backed_up_skill_as_missing_and_dedupes_spellings()
    {
        var deterministic = SkillMatcher.Match(Index, ["Kubernetes", "C#"], []);

        var result = SkillMatcher.Reconcile(
            Index, deterministic, analyzerMatched: [], analyzerMissing: ["k8s", "EF Core", "Kafka"]);

        result.Missing.ShouldBe(["Kubernetes", "Kafka"]);
        result.Matched.ShouldBe(["C#"]);
    }
}
