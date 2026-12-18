using JobAutopilot.Domain.Common;

namespace JobAutopilot.Domain.Skills;

/// <summary>
/// A skill as a value object. It keeps the name as written for display, but equality and hashing
/// use only the canonical <see cref="Key"/>, so <c>Skill.From("C#") == Skill.From("csharp")</c>.
/// </summary>
/// <remarks>
/// A record's compiler-generated equality compares every property, which would make "C#" and
/// "csharp" unequal because their <see cref="Name"/>s differ. Declaring <c>Equals(Skill?)</c> and
/// <c>GetHashCode()</c> replaces the generated members; <c>==</c>, <c>!=</c> and
/// <c>Equals(object)</c> still route through them.
/// </remarks>
public sealed record Skill
{
    private Skill(string name, string key)
    {
        Name = name;
        Key = key;
    }

    /// <summary>The skill as written, trimmed.</summary>
    public string Name { get; }

    /// <summary>Canonical form used for equality.</summary>
    public string Key { get; }

    public static Skill From(string name)
    {
        var key = SkillNormalizer.Normalize(name);
        if (key.Length == 0)
        {
            throw new DomainException("Skill name must contain a letter or digit.");
        }

        return new Skill(name.Trim(), key);
    }

    public bool Equals(Skill? other) =>
        other is not null && string.Equals(Key, other.Key, StringComparison.Ordinal);

    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Key);

    public override string ToString() => Name;
}
