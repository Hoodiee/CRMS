using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using System.Text.Encodings.Web;
using System.Security.Claims;
using CRMS.Api.Data;
using CRMS.Api.Utils;
using Microsoft.EntityFrameworkCore;

namespace CRMS.Api.Auth;

public class BasicAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly AppDbContext _db;

    public BasicAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        ISystemClock clock,
        AppDbContext db)
        : base(options, logger, encoder, clock)
    {
        _db = db;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        // 1. Check for Authorization header
        if (!Request.Headers.ContainsKey("Authorization"))
        {
            return AuthenticateResult.Fail("Missing Authorization Header");
        }

        // 2. Read header value
        var authHeader = Request.Headers["Authorization"].ToString();

        // Must start with "Basic "
        if (!authHeader.StartsWith("Basic ", StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.Fail("Invalid Authorization Header");
        }

        // 3. Extract Base64 part
        var encodedCredentials = authHeader.Substring("Basic ".Length).Trim();

        // 4. Decode Base64
        string decodedCredentials;
        try
        {
            var bytes = Convert.FromBase64String(encodedCredentials);
            decodedCredentials = System.Text.Encoding.UTF8.GetString(bytes);
        }
        catch
        {
            return AuthenticateResult.Fail("Invalid Base64 Authorization");
        }

        // 5. Split into username:password
        var parts = decodedCredentials.Split(':', 2);
        if (parts.Length != 2)
        {
            return AuthenticateResult.Fail("Invalid Authorization Format");
        }

        var username = parts[0];
        var password = parts[1];

        // 6. Look up user in database
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == username);

        if (user == null)
        {
            return AuthenticateResult.Fail("Invalid username");
        }

        // Hash the incoming password
        var incomingHash = PasswordHasher.Hash(password);

        // Compare with stored hash
        if (!string.Equals(incomingHash, user.PasswordHash, StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.Fail("Invalid password");
        }

        // 7. Create claims
        var claims = new[]
        {
    new Claim(ClaimTypes.Name, user.Username),
    new Claim(ClaimTypes.Role, user.Role),
    new Claim("UserId", user.Id.ToString())
};

        // 8. Create identity
        var identity = new ClaimsIdentity(claims, Scheme.Name);

        // 9. Create principal
        var principal = new ClaimsPrincipal(identity);

        // 10. Create ticket
        var ticket = new AuthenticationTicket(principal, Scheme.Name);

        // 11. Return success
        return AuthenticateResult.Success(ticket);


    }
}
