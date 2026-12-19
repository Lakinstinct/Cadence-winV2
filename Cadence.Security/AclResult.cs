namespace Cadence.Security;

/// <summary>
/// What happened when an access rule was applied or checked. A caller never has to guess whether a rule holds:
/// <see cref="Applied"/> means the folder or file now has exactly one access rule, the current user's.
/// </summary>
public enum AclResult
{
    /// <summary>The rule is in place and was read back to confirm it.</summary>
    Applied,
    /// <summary>The rule was already exactly right; nothing was changed.</summary>
    AlreadyCorrect,
    /// <summary>This platform has no Windows access control lists, so no rule was applied or checked.</summary>
    UnsupportedPlatform,
    /// <summary>The rule could not be applied. <c>detail</c> says why.</summary>
    Failed,
}

/// <summary>An <see cref="AclResult"/> with the reason, and what the check actually saw.</summary>
public sealed record AclOutcome(AclResult Result, string Detail)
{
    public bool IsOwnerOnly => Result is AclResult.Applied or AclResult.AlreadyCorrect;
}
