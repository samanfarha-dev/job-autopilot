using System.Collections.Frozen;
using System.Text;

namespace JobAutopilot.Domain.Skills;

/// <summary>
/// Turns a skill name as people write it ("C#", "ASP.NET Core", "React.js") into a canonical key
/// ("csharp", "aspnetcore", "react") so that different spellings of one skill compare equal.
/// </summary>
public static class SkillNormalizer
{
    /// <summary>Spellings that the character rules alone cannot unify, keyed by their normalised form.</summary>
    private static readonly FrozenDictionary<string, string> Aliases = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        // .NET family
        ["net"] = "dotnet",
        ["netcore"] = "dotnet",
        ["dotnetcore"] = "dotnet",
        ["aspnet"] = "aspnetcore",
        ["entityframeworkcore"] = "efcore",
        ["entityframework"] = "efcore",
        ["ef"] = "efcore",

        // Front end
        ["js"] = "javascript",
        ["ecmascript"] = "javascript",
        ["ts"] = "typescript",
        ["reactjs"] = "react",
        ["node"] = "nodejs",
        ["angularjs"] = "angular",

        // Data
        ["mssql"] = "sqlserver",
        ["microsoftsqlserver"] = "sqlserver",
        ["postgres"] = "postgresql",
        ["mongo"] = "mongodb",

        // Cloud and ops
        ["k8s"] = "kubernetes",
        ["microsoftazure"] = "azure",
        ["amazonwebservices"] = "aws",
        ["golang"] = "go",
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>Returns the canonical key, or an empty string if the input has no letters or digits.</summary>
    public static string Normalize(string? skill)
    {
        if (string.IsNullOrWhiteSpace(skill))
        {
            return string.Empty;
        }

        // Strings are immutable: concatenating in a loop would allocate a new string per character.
        // A StringBuilder mutates one buffer and allocates the final string once.
        var sb = new StringBuilder(skill.Length + 8);
        foreach (var c in skill)
        {
            if (char.IsLetterOrDigit(c))
            {
                sb.Append(char.ToLowerInvariant(c));
            }
            else if (c == '#')
            {
                sb.Append("sharp");
            }
            else if (c == '+')
            {
                sb.Append("plus");
            }

            // Spaces, dots, dashes, slashes and the like are dropped: "Node.js" == "nodejs" == "Node JS".
        }

        var key = sb.ToString();
        return Aliases.GetValueOrDefault(key, key);
    }
}
