using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Task6.DTOs;

namespace Task6.Services;

public enum SeedPart
{
    Movie, 
    Likes,
    ReviewCount,
    Review,
    Trailer,
    Story
}

public static class SeedService
{
    public const long MaxSeed = (1L << 48) - 1;

    public static long CreateRandomSeed() => Random.Shared.NextInt64(MaxSeed + 1);

    public static int GetSeed(GenerationSettings settings, int position, SeedPart part, int item = 0)
    {
        var key = FormattableString.Invariant($"{settings.Seed}|{settings.Locale}|{settings.Page}|{position}|{part}|{item}");
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(key));
        return BinaryPrimitives.ReadInt32LittleEndian(hash) & int.MaxValue;
    }
}
