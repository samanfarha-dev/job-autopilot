using JobAutopilot.Domain.Resumes;

namespace JobAutopilot.Domain.Skills;

/// <summary>
/// Everything a resume can back up: its listed skills plus every 1- to 4-word phrase in its text,
/// all stored as canonical skill keys in one <see cref="HashSet{T}"/> for O(1) lookups.
/// </summary>
public sealed class ResumeSkillIndex
{
    private const int MaxPhraseWords = 4;

    // Characters that end a word. '#', '+' and '.' are kept inside words so "C#", "C++" and
    // "ASP.NET" survive; a trailing '.' at the end of a sentence is dropped by the normaliser.
    private static readonly char[] Separators =
        [' ', '\t', '\r', '\n', ',', ';', ':', '(', ')', '[', ']', '{', '}', '|', '/', '\\', '!', '?', '"', '\'', '•', '*'];

    private readonly HashSet<string> _keys;

    private ResumeSkillIndex(HashSet<string> keys) => _keys = keys;

    public static ResumeSkillIndex Build(Resume resume)
    {
        ArgumentNullException.ThrowIfNull(resume);
        return Build(resume.Skills, resume.RawText);
    }

    public static ResumeSkillIndex Build(IEnumerable<string> listedSkills, string rawText)
    {
        ArgumentNullException.ThrowIfNull(listedSkills);

        // Keys are already canonical, so plain ordinal comparison is both correct and fastest.
        var keys = new HashSet<string>(StringComparer.Ordinal);

        foreach (var skill in listedSkills)
        {
            AddKey(keys, skill);
        }

        var words = (rawText ?? string.Empty).Split(Separators, StringSplitOptions.RemoveEmptyEntries);
        for (var start = 0; start < words.Length; start++)
        {
            var maxLength = Math.Min(MaxPhraseWords, words.Length - start);
            for (var length = 1; length <= maxLength; length++)
            {
                AddKey(keys, string.Join(' ', words, start, length));
            }
        }

        return new ResumeSkillIndex(keys);
    }

    /// <summary>True if the resume lists the skill or mentions it in its text, under any known spelling.</summary>
    public bool Contains(string skill)
    {
        var key = SkillNormalizer.Normalize(skill);
        return key.Length > 0 && _keys.Contains(key);
    }

    private static void AddKey(HashSet<string> keys, string text)
    {
        var key = SkillNormalizer.Normalize(text);
        if (key.Length > 0)
        {
            keys.Add(key);
        }
    }
}
