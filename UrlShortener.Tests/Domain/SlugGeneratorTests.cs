using UrlShortener.Api.Services;

namespace UrlShortener.Tests.Domain;

public class SlugGeneratorTests
{
    [Fact]
    public void Generate_ReturnsSlugWithLengthSixOrSeven()
    {
        var generator = new RandomSlugGenerator();

        for (var i = 0; i < 200; i++)
        {
            var slug = generator.Generate();
            Assert.True(slug.Length is 6 or 7, $"Unexpected slug length: {slug.Length} ('{slug}')");
        }
    }

    [Fact]
    public void Generate_OnlyContainsLettersAndDigits()
    {
        var generator = new RandomSlugGenerator();

        for (var i = 0; i < 200; i++)
        {
            var slug = generator.Generate();
            Assert.All(slug, c => Assert.True(char.IsLetterOrDigit(c), $"Unexpected character '{c}' in slug '{slug}'"));
        }
    }

    [Fact]
    public void Generate_ProducesMostlyUniqueValues()
    {
        var generator = new RandomSlugGenerator();

        var slugs = Enumerable.Range(0, 500)
            .Select(_ => generator.Generate())
            .ToList();

        var distinctCount = slugs.Distinct().Count();

        Assert.True(distinctCount >= 495, $"Expected mostly unique slugs, got {distinctCount}/500 distinct.");
    }
}
