using System.IO.Pipes;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;

namespace Cadence.Security;

/// <summary>
/// The local pipe the interface talks to the core over. It is the one listening surface in the product, so it is
/// restricted to the signed-in user: one allow rule for that user, an explicit deny for the network, and remote clients
/// refused outright. A second local account cannot open it even if it learns the name.
/// </summary>
public static class PipeAcl
{
    /// <summary>Builds the security for a server pipe, or null when this platform has no Windows access control.</summary>
    public static PipeSecurity? CreateForCurrentUser(string? accountName = null)
    {
        if (!OperatingSystem.IsWindows()) return null;
        return CreateCore(accountName);
    }

    [SupportedOSPlatform("windows")]
    private static PipeSecurity CreateCore(string? accountName)
    {
        var identity = accountName is null ? WindowsIdentity.GetCurrent() : new WindowsIdentity(accountName);
        var sid = identity.User ?? throw new InvalidOperationException("the account has no security identifier");
        var security = new PipeSecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new PipeAccessRule(sid, PipeAccessRights.FullControl, AccessControlType.Allow));
        security.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid, null), PipeAccessRights.FullControl, AccessControlType.Deny));
        return security;
    }

    /// <summary>
    /// The pipe name for this user and this app instance. It carries the tail of the user's security identifier so two
    /// accounts on one machine can never collide, and it never carries the account name, which would leak it to anyone
    /// listing pipes.
    /// </summary>
    public static string PipeName(string instanceSuffix, string? userSid = null)
    {
        var sid = userSid ?? CurrentUserSid() ?? "unknown";
        var shortSid = sid.Length > 12 ? sid[^12..] : sid;
        return $"cadence-{shortSid}-{instanceSuffix}";
    }

    private static string? CurrentUserSid()
    {
        if (!OperatingSystem.IsWindows()) return null;
        return CurrentUserSidCore();
    }

    [SupportedOSPlatform("windows")]
    private static string? CurrentUserSidCore() => WindowsIdentity.GetCurrent().User?.Value;
}
