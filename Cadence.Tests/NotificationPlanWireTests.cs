using System.Text.Json;
using Cadence.Contracts;
using Xunit;

namespace Cadence.Tests;

/// <summary>
/// The plan the core answers, read as the app reads it. The two fields this pins are the ones the app cannot work without:
/// an identifier, so a notification can be told apart and removed, and the day, so a tap opens the right day's sheet.
/// </summary>
public sealed class NotificationPlanWireTests
{
    private static readonly JsonSerializerOptions Wire = Cadence.Bridge.Wire.Options;

    private const string Json = """
    {
      "scheduled": [
        {
          "id": "wrap.2026-12-22.17:30",
          "category": "wrap",
          "day": "2026-12-22",
          "at": "2026-12-22T17:30:00Z",
          "title": "Wrap up Tuesday, 17:30",
          "body": "2 tasks open, and 7 items logged",
          "actions": ["wrap_up", "wrap_later"]
        },
        {
          "id": "source.github",
          "category": "source",
          "day": null,
          "at": "2026-12-22T09:00:00Z",
          "title": "GitHub has not synced for 3 hours",
          "body": "Everything else keeps working.",
          "actions": ["open_sources"]
        }
      ]
    }
    """;

    [Fact]
    public void ThePlanCarriesAnIdentifierAndADayForEachNotification()
    {
        var plan = JsonSerializer.Deserialize<NotificationPlanDto>(Json, Wire)!;

        Assert.Equal(2, plan.Scheduled.Count);
        Assert.Equal("wrap.2026-12-22.17:30", plan.Scheduled[0].Id);
        Assert.Equal(new DateOnly(2026, 12, 22), plan.Scheduled[0].Day);
        Assert.Equal(NotificationCategory.Wrap, plan.Scheduled[0].Category);
        Assert.Equal([NotificationAction.WrapUp, NotificationAction.WrapLater], plan.Scheduled[0].Actions);
    }

    [Fact]
    public void ANoticeAboutASourceIsAboutNoDay()
    {
        var plan = JsonSerializer.Deserialize<NotificationPlanDto>(Json, Wire)!;
        Assert.Null(plan.Scheduled[1].Day);
        Assert.Equal(NotificationCategory.Source, plan.Scheduled[1].Category);
    }
}
