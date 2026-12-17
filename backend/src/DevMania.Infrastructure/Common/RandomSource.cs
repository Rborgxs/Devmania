using System.Security.Cryptography;
using DevMania.Application.Abstractions;

namespace DevMania.Infrastructure.Common;

public sealed class RandomSource : IRandomSource
{
    public double NextDouble() => Random.Shared.NextDouble();

    public string NumericCode(int digits)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(digits, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(digits, 9);

        var max = (int)Math.Pow(10, digits);
        return RandomNumberGenerator.GetInt32(0, max).ToString(new string('0', digits));
    }
}
