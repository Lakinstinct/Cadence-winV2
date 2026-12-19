namespace Cadence.Contracts;

/// <summary>The eight ways the store can refuse, mirroring <c>StoreFailure.Kind</c> in the macOS app.</summary>
public enum CadenceErrorKind
{
    /// <summary>There is no store yet: a first run, not a problem.</summary>
    Missing,
    /// <summary>Busy past the timeout, or a write that could not get the store.</summary>
    Busy,
    /// <summary>Written by a newer Cadence. Nothing is read or changed until the app is updated.</summary>
    NewerSchema,
    /// <summary>The folder is not readable or not writable.</summary>
    Denied,
    /// <summary>Out of space. The text is kept.</summary>
    DiskFull,
    /// <summary>The integrity check failed. Writing stopped; nothing is overwritten.</summary>
    Corrupt,
    /// <summary>The ledger refused what was asked: a rule, or a task or entry that does not exist.</summary>
    Invalid,
    /// <summary>Anything else, with the detail saying what.</summary>
    Other,
}

/// <summary>
/// One failure. <paramref name="Message"/> is short and user-facing and is what a failure card shows;
/// <paramref name="Detail"/> is diagnostic, may be logged, and is never shown by default.
/// </summary>
public sealed record CadenceError(CadenceErrorKind Kind, string Message, string? Detail = null)
{
    public static CadenceError Missing(string message, string? detail = null) => new(CadenceErrorKind.Missing, message, detail);
    public static CadenceError Busy(string message, string? detail = null) => new(CadenceErrorKind.Busy, message, detail);
    public static CadenceError Invalid(string message, string? detail = null) => new(CadenceErrorKind.Invalid, message, detail);
    public static CadenceError Other(string message, string? detail = null) => new(CadenceErrorKind.Other, message, detail);

    /// <summary>The timeout every call reports, so no surface invents its own wording.</summary>
    public static CadenceError Timeout(string request) => new(CadenceErrorKind.Busy, "That took too long.", $"timeout: {request}");
}

/// <summary>
/// What every call returns. A failure is always this type and never an exception and never a null payload, so a view
/// model has one branch to write and cannot forget the other.
/// </summary>
public readonly struct CadenceResult<T>
{
    private CadenceResult(T? value, CadenceError? error)
    {
        Value = value;
        Error = error;
    }

    public T? Value { get; }
    public CadenceError? Error { get; }
    public bool IsOk => Error is null;

    public static CadenceResult<T> Ok(T value) => new(value, null);
    public static CadenceResult<T> Fail(CadenceError error) => new(default, error);

    public T ValueOrThrow() => IsOk
        ? Value!
        : throw new InvalidOperationException($"The call failed: {Error!.Kind} {Error.Message}");

    public CadenceResult<TOther> Map<TOther>(Func<T, TOther> map) =>
        IsOk ? CadenceResult<TOther>.Ok(map(Value!)) : CadenceResult<TOther>.Fail(Error!);

    public override string ToString() => IsOk ? "ok" : $"failed: {Error!.Kind} {Error.Message}";
}

/// <summary>A call that returns nothing.</summary>
public readonly record struct Unit
{
    public static Unit Value => default;
}
