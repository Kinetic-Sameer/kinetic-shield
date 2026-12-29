using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;

namespace KineticShield.Api.Tests;

/// <summary>A JWT signing key made fresh for each test run, so there is none in the repo.</summary>
internal static class TestSigningKey
{
    public static byte[] Bytes { get; } = RandomNumberGenerator.GetBytes(32);

    public static IWebHostBuilder UseTestSigningKey(this IWebHostBuilder builder) =>
        builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(Bytes));
}
