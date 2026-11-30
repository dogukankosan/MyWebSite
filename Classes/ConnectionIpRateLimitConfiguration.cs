using AspNetCoreRateLimit;
using Microsoft.Extensions.Options;

namespace MyWebSite.Classes
{
    // Resolve client IP only from the TCP connection; never trust client-sent headers (X-Real-IP, X-Forwarded-For).
    public class ConnectionIpRateLimitConfiguration : RateLimitConfiguration
    {
        public ConnectionIpRateLimitConfiguration(
            IOptions<IpRateLimitOptions> ipOptions,
            IOptions<ClientRateLimitOptions> clientOptions)
            : base(ipOptions, clientOptions) { }

        public override void RegisterResolvers()
        {
            IpResolvers.Add(new IpConnectionResolveContributor());
        }
    }
}
