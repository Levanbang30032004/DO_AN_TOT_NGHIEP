namespace DoAnTotNghiep.Features.Internship.Services;

// The same inclusive calendar is used by the timeline and diary validation.
// A week is a reporting period, not an independently configured deadline.
public sealed record InternshipWeek(int Number, DateOnly Start, DateOnly End)
{
    public bool Contains(DateOnly date) => date >= Start && date <= End;
}

public static class InternshipCalendar
{
    public static DateOnly Today(TimeProvider clock) => DateOnly.FromDateTime(clock.GetUtcNow().ToOffset(TimeSpan.FromHours(7)).DateTime);
    public static IReadOnlyList<InternshipWeek> Weeks(DateOnly start, DateOnly end)
    {
        if (end < start) return [];
        return Enumerable.Range(1, (end.DayNumber - start.DayNumber) / 7 + 1)
            .Select(number => new InternshipWeek(number, start.AddDays((number - 1) * 7),
                DateOnly.FromDayNumber(Math.Min(start.DayNumber + number * 7 - 1, end.DayNumber)))).ToArray();
    }
    public static bool Accepted(string status, string? source, string? decision) =>
        status is "Active" or "Completed" && (source != "School" || decision == "Accepted");
}
