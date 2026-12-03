using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Authorization;

namespace ShopNest.Client.Services;

public class CustomAuthStateProvider : AuthenticationStateProvider
{
    // Fields and Constructor
    private readonly AuthService _auth;
    public CustomAuthStateProvider(AuthService auth)
    {
        _auth = auth;
    }

    // This method check's the current user's authentication status and return it to Blazor.
    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        // 1. retrieve the JWT token.
        var token = await _auth.GetToken();

        // Check whether the token is Expired 
        if (!string.IsNullOrEmpty(token) && IsExpired(token))
        {
            // token is old, so remove it and treat the user as logged out
            await _auth.Logout();
            token = null;
        }

        // 2. If no token exists, we return an anonymous user.
        if (string.IsNullOrWhiteSpace(token))
        {
            return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
        }

        // 3. Create an authenticated identity.
        var identity = new ClaimsIdentity(
            GetClaims(token),
            "jwt",
            ClaimTypes.Name,
            ClaimTypes.Role
        );

        // 4. create the user.
        var user = new ClaimsPrincipal(identity);

        // 5. return the authentication state to Blazor.
        return new AuthenticationState(user);
    }

    // This method is called after successful login.
    public void NotifyUserLogin()
    {
        // This tells Blazor: The user's authentication state has changed. Update the UI.
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());

    }

    // This method is called after successful logout.
    public void NotifyUserLogout()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity());

        // This tells Blazor: The user has logged out. Update the authentication state to anonymous
        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(user)));
    }

    private static List<Claim> GetClaims(string token)
    {
        var claims = new List<Claim>();
        using var doc = JsonDocument.Parse(GetPayloadJson(token));

        foreach (var prop in doc.RootElement.EnumerateObject())
        {
            // a user with many roles gives an array
            if (prop.Value.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in prop.Value.EnumerateArray())
                    claims.Add(new Claim(prop.Name, item.ToString()));
            }
            else
            {
                claims.Add(new Claim(prop.Name, prop.Value.ToString()));
            }
        }

        return claims;
    }

    // This method checks if a JWT token has expired.
    private bool IsExpired(string token)
    {
        // JWT = header.payload.signature, so we take the middle part
        var payload = token.Split('.')[1];
        // convert base64url to normal base64
        payload = payload.Replace('-', '+').Replace('_', '/');
        payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');

        var json = Encoding.UTF8.GetString(Convert.FromBase64String(payload));
        using var doc = JsonDocument.Parse(json);

        // "exp" is the expiry time in Unix seconds
        var exp = doc.RootElement.GetProperty("exp").GetInt64();
        return DateTimeOffset.FromUnixTimeSeconds(exp) <= DateTimeOffset.UtcNow;
    }

    // JWT = header.payload.signature, so we decode the middle part
    private static string GetPayloadJson(string token)
    {
        var payload = token.Split('.')[1];
        payload = payload.Replace('-', '+').Replace('_', '/');
        payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
        return Encoding.UTF8.GetString(Convert.FromBase64String(payload));
    }
}