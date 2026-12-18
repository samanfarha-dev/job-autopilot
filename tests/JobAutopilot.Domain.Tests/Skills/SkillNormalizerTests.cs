using JobAutopilot.Domain.Skills;

namespace JobAutopilot.Domain.Tests.Skills;

public class SkillNormalizerTests
{
    [Theory]
    [InlineData("C#", "csharp")]
    [InlineData(" c# ", "csharp")]
    [InlineData("CSharp", "csharp")]
    [InlineData("C++", "cplusplus")]
    [InlineData(".NET", "dotnet")]
    [InlineData(".NET Core", "dotnet")]
    [InlineData("dotnet", "dotnet")]
    [InlineData("ASP.NET Core", "aspnetcore")]
    [InlineData("ASP.NET", "aspnetcore")]
    [InlineData("Entity Framework Core", "efcore")]
    [InlineData("EF Core", "efcore")]
    [InlineData("React.js", "react")]
    [InlineData("Node.js", "nodejs")]
    [InlineData("MS SQL", "sqlserver")]
    [InlineData("SQL Server", "sqlserver")]
    [InlineData("k8s", "kubernetes")]
    [InlineData("SQL Server.", "sqlserver")]
    public void Normalizes_common_spellings_to_one_key(string input, string expected) =>
        SkillNormalizer.Normalize(input).ShouldBe(expected);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("--- . /")]
    public void Returns_empty_for_input_without_letters_or_digits(string? input) =>
        SkillNormalizer.Normalize(input).ShouldBeEmpty();

    [Fact]
    public void Keeps_c_and_csharp_apart() =>
        SkillNormalizer.Normalize("C").ShouldNotBe(SkillNormalizer.Normalize("C#"));
}
