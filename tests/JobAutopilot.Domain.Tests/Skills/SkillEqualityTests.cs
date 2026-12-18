using JobAutopilot.Domain.Common;
using JobAutopilot.Domain.Skills;

namespace JobAutopilot.Domain.Tests.Skills;

public class SkillEqualityTests
{
    [Fact]
    public void Comparer_treats_spellings_of_one_skill_as_equal()
    {
        SkillComparer.Instance.Equals("C#", "csharp").ShouldBeTrue();
        SkillComparer.Instance.Equals("C#", "F#").ShouldBeFalse();
        SkillComparer.Instance.Equals(null, null).ShouldBeTrue();
        SkillComparer.Instance.Equals("C#", null).ShouldBeFalse();
    }

    [Fact]
    public void Comparer_hash_codes_agree_with_equality() =>
        SkillComparer.Instance.GetHashCode("ASP.NET Core")
            .ShouldBe(SkillComparer.Instance.GetHashCode("aspnetcore"));

    [Fact]
    public void HashSet_with_comparer_dedupes_spellings()
    {
        var set = new HashSet<string>(SkillComparer.Instance) { "C#", "csharp", "c #", ".NET", "dotnet" };

        set.Count.ShouldBe(2);
        set.Contains("CSHARP").ShouldBeTrue();
    }

    [Fact]
    public void HashSet_without_comparer_does_not()
    {
        var set = new HashSet<string> { "C#", "csharp", "c #" };

        set.Count.ShouldBe(3);
    }

    [Fact]
    public void Dictionary_with_comparer_finds_value_under_another_spelling()
    {
        var years = new Dictionary<string, int>(SkillComparer.Instance) { ["Entity Framework Core"] = 4 };

        years["EF Core"].ShouldBe(4);
    }

    [Fact]
    public void Skill_records_compare_by_key_not_by_name()
    {
        var a = Skill.From("C#");
        var b = Skill.From("csharp");

        (a == b).ShouldBeTrue();
        a.Equals((object)b).ShouldBeTrue();
        a.GetHashCode().ShouldBe(b.GetHashCode());
        ReferenceEquals(a, b).ShouldBeFalse();
        a.Name.ShouldBe("C#");
        b.Name.ShouldBe("csharp");
    }

    [Fact]
    public void Skill_records_work_as_set_members_with_default_comparer()
    {
        var set = new HashSet<Skill> { Skill.From("React.js"), Skill.From("react"), Skill.From("Vue") };

        set.Count.ShouldBe(2);
    }

    [Fact]
    public void Skill_rejects_names_without_letters_or_digits() =>
        Should.Throw<DomainException>(() => Skill.From(" . "));
}
