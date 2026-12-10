using EmployeePayroll.Domain.Common;
using FluentAssertions;

namespace EmployeePayroll.UnitTests.Domain;

public sealed class SearchNormalizerTests
{
    [Fact]
    public void NormalizeWhitespace_ShouldTrimAndCollapseMultipleSpaces()
    {
        SearchNormalizer.NormalizeWhitespace("   Ahmed    Hamdi  ").Should().Be("Ahmed Hamdi");
        SearchNormalizer.NormalizeWhitespace("   \t   \n  ").Should().BeEmpty();
        SearchNormalizer.NormalizeWhitespace(null).Should().BeEmpty();
    }

    [Theory]
    [InlineData("Ahmed", "ahmd")]
    [InlineData("Mohamed", "mhmd")]
    [InlineData("Muhammed", "mhmd")]
    [InlineData("Muhammad", "mhmd")]
    [InlineData("Youssef", "ysf")]
    public void ToConsonantSkeleton_ShouldMatchMissingVowelAndTransliteratedNames(string canonical, string typed)
    {
        var canonicalSkeleton = SearchNormalizer.ToConsonantSkeleton(canonical);
        var typedSkeleton = SearchNormalizer.ToConsonantSkeleton(typed);

        typedSkeleton.Should().Be(canonicalSkeleton);
    }

    [Fact]
    public void ToSoundex_ShouldGroupPhoneticNames()
    {
        SearchNormalizer.ToSoundex("Ahmed").Should().Be("A530");
        SearchNormalizer.ToSoundex("ahmd").Should().Be("A530");
        SearchNormalizer.ToSoundex("Mohamed").Should().Be("M530");
        SearchNormalizer.ToSoundex("Muhammed").Should().Be("M530");
    }

    [Fact]
    public void ScoreEmployeeMatch_ShouldRankExactAndMissingVowelAndTypoMatchesAboveZero()
    {
        var missingVowelScore = SearchNormalizer.ScoreEmployeeMatch(
            "ahmd",
            "Ahmed Hamdi",
            "ahmed.hamdi@payrollpro.local",
            "Staff Engineer",
            "Engineering");

        var typoScore = SearchNormalizer.ScoreEmployeeMatch(
            "ahmes",
            "Ahmed Hamdi",
            "ahmed.hamdi@payrollpro.local",
            "Staff Engineer",
            "Engineering");

        var exactScore = SearchNormalizer.ScoreEmployeeMatch(
            "Ahmed Hamdi",
            "Ahmed Hamdi",
            "ahmed.hamdi@payrollpro.local",
            "Staff Engineer",
            "Engineering");

        exactScore.Should().BeGreaterThan(missingVowelScore);
        missingVowelScore.Should().BeGreaterThanOrEqualTo(0.45);
        typoScore.Should().BeGreaterThanOrEqualTo(0.45);
    }
}

