using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace KineticShield.Api.Tests;

/// <summary>
/// Requests in memory have no IP address. This gives each one its own, so tests that sign in often do not hit
/// the login rate limit. A test about the limit picks the address with a header.
/// </summary>
internal static class TestClientAddress
{
    public const string Header = "X-Test-Client-Address";

    private static int _last;

    public static IWebHostBuilder UseTestClientAddresses(this IWebHostBuilder builder) =>
        builder.ConfigureServices(services => services.AddSingleton<IStartupFilter, Filter>());

    private sealed class Filter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, following) =>
            {
                context.Connection.RemoteIpAddress = context.Request.Headers[Header] is [{ } chosen]
                    ? IPAddress.Parse(chosen)
                    : new IPAddress([10, .. BitConverter.GetBytes(Interlocked.Increment(ref _last)).AsSpan(0, 3)]);
                return following(context);
            });
            next(app);
        };
    }
}
