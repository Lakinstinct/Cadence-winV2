using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;

namespace Cadence.Security;

/// <summary>
/// The Windows equivalent of the macOS app's 0700 folder and 0600 files: one access rule, for the signed-in user, with
/// inheritance switched off so a rule inherited from the parent cannot widen it. Every check reads the rule back instead
/// of trusting that it was set, because the whole point is that the store is the user's alone.
///
/// The public entry points answer on any platform: off Windows they report
/// <see cref="AclResult.UnsupportedPlatform"/> rather than pretending a rule exists, and the Windows-only work sits in
/// methods the platform analyzer knows are Windows-only.
/// </summary>
public static class OwnerOnlyAcl
{
    private const string NoWindowsAcl = "Windows access control lists are not available on this platform.";

    public static AclOutcome ApplyToDirectory(string path, string? accountName = null)
    {
        if (!OperatingSystem.IsWindows()) return new AclOutcome(AclResult.UnsupportedPlatform, NoWindowsAcl);
        return ApplyDirectoryCore(path, accountName);
    }

    public static AclOutcome CheckDirectory(string path, string? accountName = null)
    {
        if (!OperatingSystem.IsWindows()) return new AclOutcome(AclResult.UnsupportedPlatform, NoWindowsAcl);
        return CheckDirectoryCore(path, accountName);
    }

    public static AclOutcome ApplyToFile(string path, string? accountName = null)
    {
        if (!OperatingSystem.IsWindows()) return new AclOutcome(AclResult.UnsupportedPlatform, NoWindowsAcl);
        return ApplyFileCore(path, accountName);
    }

    public static AclOutcome CheckFile(string path, string? accountName = null)
    {
        if (!OperatingSystem.IsWindows()) return new AclOutcome(AclResult.UnsupportedPlatform, NoWindowsAcl);
        return CheckFileCore(path, accountName);
    }

    [SupportedOSPlatform("windows")]
    private static AclOutcome ApplyDirectoryCore(string path, string? accountName)
    {
        try
        {
            var identity = Resolve(accountName);
            var info = new DirectoryInfo(path);
            if (!info.Exists) return new AclOutcome(AclResult.Failed, $"no folder at {path}");
            var security = info.GetAccessControl();
            security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
            foreach (FileSystemAccessRule rule in security.GetAccessRules(true, false, typeof(SecurityIdentifier)))
                security.RemoveAccessRule(rule);
            security.AddAccessRule(new FileSystemAccessRule(identity, FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            info.SetAccessControl(security);
            var check = CheckDirectoryCore(path, accountName);
            return check.IsOwnerOnly ? check : new AclOutcome(AclResult.Failed, $"read back after applying: {check.Detail}");
        }
        catch (Exception failure) when (failure is UnauthorizedAccessException or IOException or InvalidOperationException or SystemException)
        {
            return new AclOutcome(AclResult.Failed, failure.GetType().Name + ": " + failure.Message);
        }
    }

    [SupportedOSPlatform("windows")]
    private static AclOutcome CheckDirectoryCore(string path, string? accountName)
    {
        try
        {
            var info = new DirectoryInfo(path);
            if (!info.Exists) return new AclOutcome(AclResult.Failed, $"no folder at {path}");
            var security = info.GetAccessControl(AccessControlSections.Access);
            return Judge(security, Resolve(accountName));
        }
        catch (Exception failure) when (failure is UnauthorizedAccessException or IOException or InvalidOperationException or SystemException)
        {
            return new AclOutcome(AclResult.Failed, failure.GetType().Name + ": " + failure.Message);
        }
    }

    [SupportedOSPlatform("windows")]
    private static AclOutcome ApplyFileCore(string path, string? accountName)
    {
        try
        {
            var identity = Resolve(accountName);
            var info = new FileInfo(path);
            if (!info.Exists) return new AclOutcome(AclResult.Failed, $"no file at {path}");
            var security = info.GetAccessControl();
            security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
            foreach (FileSystemAccessRule rule in security.GetAccessRules(true, false, typeof(SecurityIdentifier)))
                security.RemoveAccessRule(rule);
            security.AddAccessRule(new FileSystemAccessRule(identity, FileSystemRights.FullControl, AccessControlType.Allow));
            info.SetAccessControl(security);
            var check = CheckFileCore(path, accountName);
            return check.IsOwnerOnly ? check : new AclOutcome(AclResult.Failed, $"read back after applying: {check.Detail}");
        }
        catch (Exception failure) when (failure is UnauthorizedAccessException or IOException or InvalidOperationException or SystemException)
        {
            return new AclOutcome(AclResult.Failed, failure.GetType().Name + ": " + failure.Message);
        }
    }

    [SupportedOSPlatform("windows")]
    private static AclOutcome CheckFileCore(string path, string? accountName)
    {
        try
        {
            var info = new FileInfo(path);
            if (!info.Exists) return new AclOutcome(AclResult.Failed, $"no file at {path}");
            var security = info.GetAccessControl(AccessControlSections.Access);
            return Judge(security, Resolve(accountName));
        }
        catch (Exception failure) when (failure is UnauthorizedAccessException or IOException or InvalidOperationException or SystemException)
        {
            return new AclOutcome(AclResult.Failed, failure.GetType().Name + ": " + failure.Message);
        }
    }

    [SupportedOSPlatform("windows")]
    private static AclOutcome Judge(FileSystemSecurity security, SecurityIdentifier identity)
    {
        var rules = security.GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>().ToList();
        if (!security.AreAccessRulesProtected)
            return new AclOutcome(AclResult.Failed, "inheritance is on, so a rule from the parent folder can widen access");
        var others = rules.Where(rule => !rule.IdentityReference.Equals(identity)).ToList();
        if (others.Count > 0)
            return new AclOutcome(AclResult.Failed, "another account holds a rule: " + string.Join(", ", others.Select(rule => rule.IdentityReference.Value)));
        var mine = rules.FirstOrDefault(rule => rule.IdentityReference.Equals(identity) && rule.AccessControlType == AccessControlType.Allow);
        if (mine is null) return new AclOutcome(AclResult.Failed, "the signed-in user has no allow rule");
        return new AclOutcome(AclResult.AlreadyCorrect, "one allow rule, the signed-in user, inheritance off");
    }

    [SupportedOSPlatform("windows")]
    private static SecurityIdentifier Resolve(string? accountName)
    {
        var identity = accountName is null ? WindowsIdentity.GetCurrent() : new WindowsIdentity(accountName);
        return identity.User ?? throw new InvalidOperationException("the account has no security identifier");
    }
}
