using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace VenueManager
{
  internal enum PromptKind { Start, End, Soon }

  internal sealed record ShiftPrompt(int ShiftId, string VenueId, PromptKind Kind, DateTime? StartsAt = null);

  internal sealed record PromptMemory(PromptKind Kind, DateTime At);

  internal sealed record MyShift(
    [property: JsonPropertyName("id")] int Id,
    [property: JsonPropertyName("venue_id")] string VenueId,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("scheduled_start")] DateTime? ScheduledStart,
    [property: JsonPropertyName("scheduled_end")] DateTime? ScheduledEnd,
    [property: JsonPropertyName("actual_start")] DateTime? ActualStart,
    [property: JsonPropertyName("actual_end")] DateTime? ActualEnd,
    [property: JsonPropertyName("membership_id")] int? MembershipId = null,
    [property: JsonPropertyName("event_id")] int? EventId = null,
    [property: JsonPropertyName("position_id")] int? PositionId = null);

  internal static class ShiftPromptPlanner
  {
    private static readonly TimeSpan SoonLead = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan EndRepeat = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan EndGiveUp = TimeSpan.FromHours(12);

    public static List<ShiftPrompt> Due(
      DateTime nowUtc, IEnumerable<MyShift> shifts, IReadOnlyDictionary<int, PromptMemory> memory, ISet<int> muted)
    {
      var all = shifts.ToList();
      var due = new List<ShiftPrompt>();
      foreach (var shift in all)
      {
        if (muted.Contains(shift.Id)) continue;
        memory.TryGetValue(shift.Id, out var last);

        if (shift.Status == "scheduled" && shift.ActualStart is null
            && shift.ScheduledStart is { } startsAt && startsAt > nowUtc && startsAt - nowUtc <= SoonLead
            && last is null && !IsCovered(shift, all))
        {
          due.Add(new ShiftPrompt(shift.Id, shift.VenueId, PromptKind.Soon, startsAt));
        }
        else if (shift.Status == "scheduled" && shift.ActualStart is null
            && shift.ScheduledStart <= nowUtc && (shift.ScheduledEnd is null || nowUtc < shift.ScheduledEnd)
            && (last is null || last.Kind != PromptKind.Start) && !IsCovered(shift, all))
        {
          due.Add(new ShiftPrompt(shift.Id, shift.VenueId, PromptKind.Start));
        }
        else if (shift.Status == "active" && shift.ActualStart is not null && shift.ActualEnd is null
            && ChainEnd(shift, all) is { } end && end <= nowUtc && nowUtc - end <= EndGiveUp
            && (last is null || last.Kind != PromptKind.End || nowUtc - last.At >= EndRepeat))
        {
          due.Add(new ShiftPrompt(shift.Id, shift.VenueId, PromptKind.End));
        }
      }
      return due;
    }

    private static bool SameChain(MyShift a, MyShift b) =>
      a.Id != b.Id && a.EventId is not null && a.PositionId is not null
      && a.EventId == b.EventId && a.PositionId == b.PositionId && a.MembershipId == b.MembershipId
      && b.Status != "cancelled" && b.ScheduledStart is not null && b.ScheduledEnd is not null;

    private static DateTime? ChainEnd(MyShift shift, List<MyShift> all)
    {
      if (shift.ScheduledEnd is not { } end) return null;
      foreach (var next in all.Where(s => SameChain(shift, s) && s.ActualStart is null && s.ScheduledStart > shift.ScheduledStart)
                              .OrderBy(s => s.ScheduledStart))
      {
        if (next.ScheduledStart > end) break;
        if (next.ScheduledEnd > end) end = next.ScheduledEnd!.Value;
      }
      return end;
    }

    private static bool IsCovered(MyShift shift, List<MyShift> all) =>
      shift.ScheduledStart is { } start
      && all.Any(e => SameChain(shift, e) && e.ActualStart is not null && e.ActualEnd is null
                      && e.ScheduledStart < start && ChainEnd(e, all) >= start);
  }
}
