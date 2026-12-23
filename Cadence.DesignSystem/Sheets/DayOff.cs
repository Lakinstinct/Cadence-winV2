using Cadence.Contracts;

namespace Cadence.DesignSystem.Sheets;

/// <summary>
/// The three day-off reasons, and the kind each one declares. One rule, because there were two copies of it: the Today section and
/// the panel each mapped a <see cref="DayState"/> to a <see cref="DayKind"/>, and both ended with a fallthrough that turned any other
/// state into a declared weekend. The sheet offers three reasons (the Mac offers three, PlanSheet.swift:293-295) and the tray's menu
/// offers the same three, so a state that is not one of them is not a day off at all - and saying so is better than declaring a
/// weekend nobody asked for.
/// </summary>
public static class DayOff
{
    /// <summary>The kind a day-off reason declares, or null when the state is not a day-off reason.</summary>
    public static DayKind? KindOf(DayState state) => state switch
    {
        DayState.Leave => DayKind.LeavePlanned,
        DayState.Sick => DayKind.LeaveUnplanned,
        DayState.Holiday => DayKind.Holiday,
        _ => null,
    };
}
