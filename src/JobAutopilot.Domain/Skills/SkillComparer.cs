namespace JobAutopilot.Domain.Skills;

/// <summary>
/// Compares skill names by their canonical key, so "C#", "c#" and "CSharp" are one skill.
/// Pass it to <see cref="HashSet{T}"/>, <see cref="Dictionary{TKey,TValue}"/> or LINQ set operators.
/// </summary>
public sealed class SkillComparer : IEqualityComparer<string>
{
    public static SkillComparer Instance { get; } = new();

    private SkillComparer()
    {
    }

    public bool Equals(string? x, string? y)
    {
        if (ReferenceEquals(x, y))
        {
            return true;
        }

        if (x is null || y is null)
        {
            return false;
        }

        return string.Equals(SkillNormalizer.Normalize(x), SkillNormalizer.Normalize(y), StringComparison.Ordinal);
    }

    // Contract: if Equals(x, y) is true, GetHashCode(x) must equal GetHashCode(y).
    // Hashing the same canonical key that Equals compares guarantees it. Hashing the raw string
    // would put "C#" and "csharp" in different buckets, and HashSet.Contains would miss.
    public int GetHashCode(string obj)
    {
        ArgumentNullException.ThrowIfNull(obj);
        return StringComparer.Ordinal.GetHashCode(SkillNormalizer.Normalize(obj));
    }
}
