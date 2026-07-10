

using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;

namespace MyObjects.Identity
{
    public class  PasswordAuthenticationMethod : AuthenticationMethod, IAuthenticationMethod<UsernameAndPasswordCredentials>
    {
        protected virtual string PasswordHash { get; set; }
        
        public virtual string? PasswordResetToken { get; protected set; }
        public virtual DateTimeOffset? PasswordResetTokenExpiration { get; protected set; }

        private readonly IPasswordHasher<PasswordAuthenticationMethod> passwordHasher = new PasswordHasher<PasswordAuthenticationMethod>();
        
        protected PasswordAuthenticationMethod()
        {
        }
        
        public PasswordAuthenticationMethod(string password) : base()
        {
            this.PasswordHash = this.passwordHasher.HashPassword(this, password);
        }

        public virtual void ChangePassword(string newPassword)
        {
            this.PasswordHash = this.passwordHasher.HashPassword(this, newPassword);
        }

        public virtual Task<bool> VerifyCredentials(UsernameAndPasswordCredentials credentials)
        {
            var result = this.passwordHasher.VerifyHashedPassword(this, this.PasswordHash, credentials.Password);
            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                this.PasswordHash = this.passwordHasher.HashPassword(this, credentials.Password);
                return Task.FromResult(true);
            }

            return Task.FromResult(result == PasswordVerificationResult.Success);
        }
        
        public virtual string CreatePasswordResetToken()
        { 
            this.PasswordResetToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=');
            this.PasswordResetTokenExpiration = DateTimeOffset.UtcNow.AddMinutes(10);
            
            return this.PasswordResetToken;
        }
        
        public virtual bool ConsumePasswordResetToken(string token)
        {
            if (this.PasswordResetToken == null || this.PasswordResetTokenExpiration < DateTimeOffset.UtcNow)
                return false;

            if (this.PasswordResetToken == token)
            {
                this.PasswordResetToken = null;
                this.PasswordResetTokenExpiration = null;
                return true;
            }

            return false;
        }
    }
}
