using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;

namespace MyObjects.Identity;

public interface IJwtTokenValidator
{
    ClaimsPrincipal ValidateToken(string token);
}

public interface IJwtTokenFactory
{
    (string token, TimeSpan expiration) CreateToken(ClaimsIdentity subject);
}

public class JwtTokenFactory(string issuer, byte[] signingKey) : IJwtTokenValidator, IJwtTokenFactory
{
    private readonly JwtSecurityTokenHandler tokenHandler = new JwtSecurityTokenHandler()
    {
        MapInboundClaims = false,
    };

    public (string, TimeSpan) CreateToken(ClaimsIdentity subject)
    {
        var expiration = TimeSpan.FromHours(1);
        var token = this.tokenHandler.CreateEncodedJwt(new SecurityTokenDescriptor
        {
            Expires = DateTime.UtcNow.Add(expiration),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(signingKey),
                SecurityAlgorithms.HmacSha256),
            Issuer = issuer,
            Subject = subject
        });

        return (token, expiration);
    }

    public ClaimsPrincipal? ValidateToken(string tokenString)
    {
        if (string.IsNullOrWhiteSpace(tokenString)) throw new ArgumentNullException(nameof(tokenString));
        try
        {
            return this.tokenHandler.ValidateToken(tokenString, new TokenValidationParameters
            {
                ValidateAudience = false,
                ValidateIssuer = true,
                ValidIssuer = issuer,
                IssuerSigningKey = new SymmetricSecurityKey(signingKey)
            }, out _);
        }
        catch (Exception)
        {
            return null;
        }
    }
}