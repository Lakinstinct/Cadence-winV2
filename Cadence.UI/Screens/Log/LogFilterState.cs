using Cadence.Contracts;

namespace Cadence.UI.Screens.Log;

/// <summary>
/// What the Log is narrowed to (the Mac's <c>CadenceUI/Log/LogFilter.swift</c>): free text over titles, tickets and notes,
/// one work kind and one origin. Each chip row picks one value or none, and the three compose with AND.
///
/// The matching itself is not here: the filter becomes a query and the core answers it, so the Log and the CLI can never
/// disagree about what matches.
/// </summary>
public sealed record LogFilterState(string Search = "", Family? Family = null, Origin? Origin = null)
{
    // The constructor's own parameters are called Family and Origin, and a primary-constructor parameter shadows the type of
    // the same name inside the record body, so the enum is named by its namespace here. Renaming the properties would have
    // moved the trap to whoever reads the record next.
    /// <summary>The work kinds offered as chips, in the ring's own order. Presence is reached through All.</summary>
    public static readonly IReadOnlyList<Family> Families =
    [
        Contracts.Family.Delivery, Contracts.Family.Review, Contracts.Family.Initiative,
        Contracts.Family.Ownership, Contracts.Family.Leadership, Contracts.Family.Ai,
    ];

    /// <summary>The origins offered as chips (docs/SPEC.md section 2).</summary>
    public static readonly IReadOnlyList<Origin> Origins =
        [Contracts.Origin.Observed, Contracts.Origin.Collected, Contracts.Origin.Agent, Contracts.Origin.SelfReported];

    /// <summary>The searched text as the query takes it: trimmed, and null when blank.</summary>
    public string? SearchText => string.IsNullOrWhiteSpace(Search) ? null : Search.Trim();

    /// <summary>Nothing narrows the Log.</summary>
    public bool IsClear => SearchText is null && Family is null && Origin is null;

    public LogFilterState WithFamily(Family? family) => this with { Family = family };

    public LogFilterState WithOrigin(Origin? origin) => this with { Origin = origin };

    public LogFilterState WithSearch(string search) => this with { Search = search };
}
