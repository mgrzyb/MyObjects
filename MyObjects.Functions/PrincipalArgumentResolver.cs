using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Azure.Functions.Worker.Http;
using MyObjects.Identity;

namespace MyObjects.Functions;

public class PrincipalArgumentResolver(IJwtTokenValidator tokenValidator) : IFunctionArgumentResolver<HttpRequestData>
{
    private static ClaimsPrincipal? TryResolve(HttpRequestData req, IJwtTokenValidator tokenValidator)
    {
        if (!req.Headers.TryGetValues("Authorization", out var authHeaders))
            return null;

        var authHeader = authHeaders.FirstOrDefault();
        if (string.IsNullOrEmpty(authHeader))
            return null;

        if (authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) == false)
            return null;

        var token = authHeader["Bearer ".Length..].Trim();
        return tokenValidator.ValidateToken(token);
    }

    public Task<TValue?> TryResolve<TValue>(string name, HttpRequestData req)
    {
        if (!typeof(TValue).IsAssignableFrom(typeof(ClaimsPrincipal)))
        {
            return Task.FromResult(default(TValue));
        }

        var principal = TryResolve(req, tokenValidator);
        
        return principal == null ? 
            Task.FromResult(default(TValue)) : 
            Task.FromResult((TValue)(object)principal);
    }
}
