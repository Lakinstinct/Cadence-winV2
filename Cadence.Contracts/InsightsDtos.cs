namespace Cadence.Contracts;

/// <summary>A range a summary, a recap or a page covers.</summary>
public sealed record RangeDto(RangeKind Kind, DateOnly From, DateOnly To, string Label);

/// <summary>One finding, already worded by the core's templates. It never invents a trend from two points.</summary>
public sealed record FindingDto(string Id, string Text, string? Comparison = null, bool IsCaution = false);

/// <summary>A summary of a range: the numbers the recap frames and the stand-up read.</summary>
public sealed record SummaryDto(
    RangeDto Range,
    int Planned,
    int Done,
    int ItemsLogged,
    int PrsMerged,
    int Reviews,
    int MeetingsLed,
    int DecisionsChallenged,
    int Mentored,
    int Incidents,
    int SlipsReprioritised,
    int SlipsBlocked,
    int SlipsTooBig,
    int Dropped,
    int GenAiSessions,
    int WorkdaysCounted);

/// <summary>One chapter of Insights: a label, a number, a claim, a comparison, a picture and its table twin.</summary>
public sealed record InsightsChapterDto(
    InsightsChapter Id,
    string Label,
    string Number,
    string? Unit,
    string Claim,
    string Comparison,
    ChartKind? Chart,
    ChartFiguresDto? Figures,
    IReadOnlyList<IReadOnlyList<string>> TableRows,
    string? Trend = null,
    bool TrendUp = false,
    string? Note = null);

/// <summary>
/// The figures a chart draws, plus the sentence it reads as. Every number in the picture is here: the marks in the order
/// the core computed them, the value that fills the plot, and the axis the day shape spans.
/// </summary>
public sealed record ChartFiguresDto(
    string Summary,
    IReadOnlyList<ChartMarkDto> Marks,
    double Scale = 0,
    int? Current = null,
    int? Paused = null,
    IReadOnlyList<string>? Ticks = null,
    IReadOnlyList<string>? Heads = null);

/// <summary>
/// One mark of a chart: the bar, cell, layer, tile or row the core drew. <see cref="State"/> is the chart's own word for
/// a mark that carries one, such as a calendar day's "sealed" or a streak stop's "passed"; a mark with no state is drawn
/// the ordinary way.
/// </summary>
public sealed record ChartMarkDto(
    string Label,
    string? Text = null,
    double? Value = null,
    string? Detail = null,
    bool Partial = false,
    Family? Family = null,
    string? State = null);

/// <summary>The Insights page: the range, the nine chapters in order, and whether there is enough data yet.</summary>
public sealed record InsightsDto(
    RangeDto Range,
    IReadOnlyList<InsightsChapterDto> Chapters,
    bool Forming,
    string? FormingNote = null,
    int FormingWorkdays = 0,
    int FormingOf = 0);

/// <summary>
/// One frame of a recap: a caption, a headline and a paragraph, a Tempo pose, the ground it sits on and the tiles it
/// draws. <see cref="Text"/> is the headline and paragraph joined, which is what a hub card reads; the story sets them
/// separately at 58 and 18 points, so it reads the two fields rather than splitting the join.
/// </summary>
public sealed record RecapFrameDto(
    int Index,
    string Caption,
    string Text,
    string Pose,
    double? Level = null,
    IReadOnlyList<RecapTileDto>? Tiles = null,
    string? Headline = null,
    string? Paragraph = null,
    RecapDeepDto? Deep = null,
    IReadOnlyList<RecapDeliveredDto>? Delivered = null);

/// <summary>A frame's ground and the ink that reads on it. The same in both themes.</summary>
public sealed record RecapDeepDto(string Name, string Background, string Ink);

/// <summary>A delivered title, and whether it was started before it was planned.</summary>
public sealed record RecapDeliveredDto(string Title, bool SelfStarted = false);

/// <summary>
/// One tile of a recap frame: a count and what it counts. <see cref="Style"/> is what the grid draws with - "solid" for
/// the thing the frame is about, "outlined" for a second thing beside it, "faint" for the rest.
/// </summary>
public sealed record RecapTileDto(
    string Label, int Count, Family? Family = null, bool Outlined = false, string? Style = null);

/// <summary>
/// A recap, ready to page through. The words after the frames are the ones the hub cards read: the recap's own name and
/// title, the days in short, the plan-done share, the plan finding's first sentence, and the line that fits its card.
/// </summary>
public sealed record RecapDto(
    RecapKind Kind,
    RangeDto Range,
    IReadOnlyList<RecapFrameDto> Frames,
    string? Name = null,
    string? Title = null,
    string? Span = null,
    int? PlanPercent = null,
    string? PlanLine = null,
    string? Note = null,
    string? PlainText = null,
    string? Markdown = null);

/// <summary>The recap hub: the four cards, the date the 1:1 card counts from, the earlier recaps, and the line under them.</summary>
public sealed record RecapHubDto(
    DateOnly Today,
    RecapDto Weekly,
    RecapDto Monthly,
    RecapDto? Cycle,
    RecapDto OneOnOne,
    DateOnly OneOnOneDate,
    IReadOnlyList<RecapRefDto> Earlier,
    string Note);

/// <summary>A recap that exists, for the hub's list.</summary>
public sealed record RecapRefDto(string Id, RecapKind Kind, string Title, DateOnly From, DateOnly To);
