using UrlShortener.Api.Services;

namespace UrlShortener.Tests.TestHelpers;

public class QueueSlugGenerator : IRandomSlugGenerator
{
    private readonly Queue<string> _slugs;

    public QueueSlugGenerator(params string[] slugs)
    {
        _slugs = new Queue<string>(slugs);
    }

    public string Generate() => _slugs.Dequeue();
}
