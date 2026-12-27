namespace FocusBloom.Core.Todos;

public enum TodoRepeat { Once, Daily, Weekly, Fortnightly, Monthly, Custom }

public static class TodoSchedule
{
    public const int MaxCount = 365;

    public static IReadOnlyList<DateOnly> Dates(DateOnly first, TodoRepeat repeat, int count, IEnumerable<DateOnly> extraDates)
    {
        if (repeat == TodoRepeat.Once) return [first];
        if (repeat == TodoRepeat.Custom)
        {
            var dates = extraDates.Append(first).Distinct().Order().ToArray();
            if (dates.Length is < 2 or > MaxCount) throw new ArgumentOutOfRangeException(nameof(extraDates));
            return dates;
        }
        if (count is < 2 or > MaxCount) throw new ArgumentOutOfRangeException(nameof(count));
        return Enumerable.Range(0, count).Select(index => repeat switch
        {
            TodoRepeat.Daily => first.AddDays(index),
            TodoRepeat.Weekly => first.AddDays(7 * index),
            TodoRepeat.Fortnightly => first.AddDays(14 * index),
            TodoRepeat.Monthly => first.AddMonths(index),
            _ => throw new ArgumentOutOfRangeException(nameof(repeat))
        }).ToArray();
    }

    public static IReadOnlyList<TodoItem> Expand(TodoItem original, IReadOnlyList<DateOnly> dates)
    {
        if (dates.Count <= 1) return [original];
        return dates.Select(date => date == original.DueDate ? original : original with
        {
            Id = Guid.NewGuid(), DueDate = date, Status = TodoStatus.Pending, CompletedAt = null,
            ResumeNote = "", Steps = original.Steps?.Select(step => step with { Completed = false }).ToArray()
        }).ToArray();
    }

    public static bool Conflicts(TodoItem item, TodoItem other) =>
        item.Id != other.Id && item.FolderId == other.FolderId &&
        string.Equals(item.Title.Trim(), other.Title.Trim(), StringComparison.OrdinalIgnoreCase) &&
        (item.DueDate is null || other.DueDate is null ||
            (item.DueDate == other.DueDate && item.DueTime == other.DueTime));
}
