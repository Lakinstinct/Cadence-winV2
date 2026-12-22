using Cadence.Contracts;
using Cadence.DesignSystem.Sheets;
using TaskStatus = Cadence.Contracts.TaskStatus;

namespace Cadence.UI.Screens.Sheets;

/// <summary>
/// The wrap-up's writes, through the core (the Mac's <c>WrapUpWriting</c>, over <c>AppState</c>). Each method answers whether
/// it landed, because the flow stays where it is when a write fails rather than moving on and losing the answer.
/// </summary>
public sealed class BridgeWrapUpWriter : IWrapUpWriter
{
    private readonly ICadenceBridge _bridge;
    private readonly Action? _onSealed;

    /// <summary>
    /// <paramref name="onSealed"/> runs once, after the core has sealed the day - the moment the Mac's ring closes and its own
    /// sound plays. It is called on success only: a seal that failed did not close anything, and a sound for it would say the
    /// opposite of what happened.
    /// </summary>
    public BridgeWrapUpWriter(ICadenceBridge bridge, Action? onSealed = null)
    {
        _bridge = bridge ?? throw new ArgumentNullException(nameof(bridge));
        _onSealed = onSealed;
    }

    /// <summary>Why the last write failed, while it stands.</summary>
    public string? Issue { get; private set; }

    public async Task<bool> ResolveAsync(string taskId, TaskStatus status, string? reason)
    {
        var resolution = status switch
        {
            TaskStatus.Done => TaskResolution.Done,
            TaskStatus.Dropped => TaskResolution.Dropped,
            TaskStatus.Slipped => TaskResolution.Slipped,
            _ => TaskResolution.Moved,
        };

        var parsed = reason is not null && Enum.TryParse<SlipReason>(reason, out var slip) ? slip : (SlipReason?)null;
        var result = await _bridge.ResolvePlanTaskAsync(
            new ResolvePlanTaskRequest(Guid.NewGuid().ToString("N"), taskId, resolution, parsed));

        if (result is { IsOk: true }) return true;
        Issue = result.Error?.Message ?? "The answer was not saved.";
        return false;
    }

    /// <summary>
    /// Move to tomorrow: slipped here with its reason, so the core carries it to the next workday. It is one call, not a slip
    /// and then a carry, because the two must not be able to happen apart.
    /// </summary>
    public async Task<bool> MoveAsync(string taskId, SlipReason reason)
    {
        var result = await _bridge.ResolvePlanTaskAsync(
            new ResolvePlanTaskRequest(Guid.NewGuid().ToString("N"), taskId, TaskResolution.Slipped, reason));

        if (result is { IsOk: true }) return true;
        Issue = result.Error?.Message ?? "The move was not saved.";
        return false;
    }

    public async Task<bool> LogAsync(WrapUpLogRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var result = await _bridge.LogEntryAsync(
            new CaptureRequestDto(Guid.NewGuid().ToString("N"), request.Note is { } note ? $"{request.Text}: {note}" : request.Text, request.Kind, request.Date));

        if (result is { IsOk: true }) return true;
        Issue = result.Error?.Message ?? "The line was not saved.";
        return false;
    }

    public async Task<WrapUpSealResult?> SealAsync(DateOnly day, bool standup)
    {
        var result = await _bridge.SealDayAsync(new SealDayRequest(Guid.NewGuid().ToString("N"), day, standup));
        if (result is { IsOk: true, Value: { } landed })
        {
            // The Mac's seal returns a witness code and, when it asked for one, the stand-up as it will read. The core sends
            // both; the stand-up carries the code in its last line, which is why the copy is of the whole thing.
            _onSealed?.Invoke();
            return new WrapUpSealResult(Sealed: true, Standup: standup ? landed.Standup : null);
        }

        Issue = result.Error?.Message ?? "The day was not sealed.";
        return null;
    }
}
