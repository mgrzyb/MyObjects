namespace MyObjects.Identity;

/// <summary>
/// Controls when a <see cref="UserIdentity"/> is locked out after consecutive failed authentication attempts.
/// </summary>
public sealed record LockoutPolicy
{
    /// <summary>5 failed attempts lock the identity for 5 minutes (same as ASP.NET Core Identity).</summary>
    public static readonly LockoutPolicy Default = new(5, TimeSpan.FromMinutes(5));

    public int MaxFailedAttempts { get; }
    public TimeSpan LockoutDuration { get; }

    public LockoutPolicy(int maxFailedAttempts, TimeSpan lockoutDuration)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxFailedAttempts, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(lockoutDuration, TimeSpan.Zero);

        this.MaxFailedAttempts = maxFailedAttempts;
        this.LockoutDuration = lockoutDuration;
    }
}
