using System.Security.Cryptography;

namespace UrlShortener.Api.Services;

public class RandomSlugGenerator : IRandomSlugGenerator
{
    private const string Alphabet = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
    private const int MinLength = 6;
    private const int MaxLength = 7;

    public string Generate()
    {
        var length = RandomNumberGenerator.GetInt32(MinLength, MaxLength + 1);

        var chars = new char[length];
        for (var i = 0; i < length; i++)
        {
            chars[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        }

        return new string(chars);
    }
}
