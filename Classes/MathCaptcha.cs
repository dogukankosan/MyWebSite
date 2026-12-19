using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Caching.Memory;

namespace MyWebSite.Classes
{
    // Math captcha shared by the contact form and blog comments.
    // The answer travels only inside an encrypted, time-limited token, so it is checked server-side; a token is valid once.
    public sealed class MathCaptcha
    {
        private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);
        private readonly ITimeLimitedDataProtector _protector;
        private readonly IMemoryCache _cache;

        public MathCaptcha(IDataProtectionProvider dp, IMemoryCache cache)
        {
            // Purpose string kept from the original contact-form captcha, so existing tokens stay valid.
            _protector = dp.CreateProtector("ContactCaptcha").ToTimeLimitedDataProtector();
            _cache = cache;
        }

        public (string Question, string Token) Create()
        {
            int a, b, answer; string op;
            switch (Random.Shared.Next(3))
            {
                case 0: a = Random.Shared.Next(1, 21); b = Random.Shared.Next(1, 11); answer = a + b; op = "+"; break;
                case 1: a = Random.Shared.Next(1, 21); b = Random.Shared.Next(1, 11); if (a < b) (a, b) = (b, a); answer = a - b; op = "-"; break;
                default: a = Random.Shared.Next(1, 11); b = Random.Shared.Next(1, 11); answer = a * b; op = "×"; break;
            }
            string token = _protector.Protect($"{answer}|{Guid.NewGuid():N}", Lifetime);
            return ($"{a} {op} {b}", token);
        }

        public bool Verify(string? token, int? answer)
        {
            if (string.IsNullOrEmpty(token) || answer is null) return false;
            string payload;
            try { payload = _protector.Unprotect(token); }
            catch { return false; } // tampered or expired
            if (!_cache.TryGetValue("captcha:" + token, out _))
            {
                _cache.Set("captcha:" + token, true, Lifetime);
                return int.TryParse(payload.Split('|')[0], out int expected) && expected == answer;
            }
            return false;
        }
    }
}
