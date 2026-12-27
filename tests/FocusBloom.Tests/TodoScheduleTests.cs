using System.IO;
using FocusBloom.Core.Calendar;
using FocusBloom.Core.Todos;
using FocusBloom.Desktop.ViewModels;
using FocusBloom.Infrastructure.Storage;
using Microsoft.Data.Sqlite;
using Xunit;

namespace FocusBloom.Tests;

public sealed class TodoScheduleTests
{
    [Fact]
    public void MonthlyDeadlinesReturnToTheOriginalDayAndCustomDatesAreDistinct()
    {
        var first = new DateOnly(2028, 1, 31);
        DateOnly[] monthly = [first, new(2028, 2, 29), new(2028, 3, 31), new(2028, 4, 30)];
        Assert.Equal(monthly, TodoSchedule.Dates(first, TodoRepeat.Monthly, 4, []));
        Assert.Equal(monthly, TodoSchedule.Dates(first, TodoRepeat.Custom, 0, [monthly[3], monthly[2], first, monthly[1], monthly[2]]));
        Assert.Throws<ArgumentOutOfRangeException>(() => TodoSchedule.Dates(first, TodoRepeat.Weekly, 1, []));
        Assert.Throws<ArgumentOutOfRangeException>(() => TodoSchedule.Dates(first, TodoRepeat.Custom, 0, [first]));
    }

    [Fact]
    public void EachDeadlineHasIndependentProgressRemindersAndCalendarStatus()
    {
        var directory = Directory.CreateTempSubdirectory("FocusBloomSchedule");
        try
        {
            var path = Path.Combine(directory.FullName, "test.db");
            var store = new SqliteFocusStore(path);
            var library = new TodoLibraryViewModel(store, _ => { }, _ => true);
            var folder = library.SaveFolder(null, "作业", "未分类")!;
            var first = new DateOnly(2026, 12, 3);
            var original = new TodoItem(Guid.NewGuid(), folder.Id, "提交习题", TodoStatus.InProgress, DueDate: first,
                DueTime: new(20, 0), ResumeNote: "从第 3 题继续", Steps: [new("写题", true), new("检查")]);
            Assert.True(library.SaveItem(original));
            var batch = TodoSchedule.Expand(original, TodoSchedule.Dates(first, TodoRepeat.Weekly, 4, []));
            var reminder = new ReminderOptions(true, 45);
            Assert.True(library.SaveItems(batch, reminder));
            Assert.Equal(original.Id, batch[0].Id);
            Assert.All(batch.Skip(1), copy =>
            {
                Assert.Equal(TodoStatus.Pending, copy.Status);
                Assert.Empty(copy.ResumeNote);
                Assert.All(copy.Steps!, step => Assert.False(step.Completed));
            });
            library.ToggleCompleted(library.Items.Single(row => row.Id == batch[1].Id));
            var reopened = new SqliteFocusStore(path);
            var calendar = new CalendarViewModel(reopened);
            var deadlines = calendar.Entries(first, first.AddDays(21)).OrderBy(entry => entry.Date).ToArray();
            Assert.Equal(4, deadlines.Length);
            Assert.Equal(first.AddDays(7), Assert.Single(deadlines, entry => entry.Completed).Date);
            Assert.All(deadlines, entry => Assert.Equal(reminder, reopened.GetReminderOptions("待办", entry.Id)));
            Assert.False(library.SaveItems(TodoSchedule.Expand(original, TodoSchedule.Dates(first, TodoRepeat.Weekly, 5, [])), reminder));
            Assert.Equal(4, reopened.GetTodos().Count);
            library.ToggleCompleted(library.Items.Single(row => row.Id == batch[1].Id));
            Assert.DoesNotContain(calendar.Entries(first, first.AddDays(21)), entry => entry.Completed);
            Assert.True(library.DeleteItem(batch[2].Id));
            Assert.Equal(3, calendar.Entries(first, first.AddDays(21)).Count);
        }
        finally { SqliteConnection.ClearAllPools(); directory.Delete(true); }
    }

    [Fact]
    public void DatesKeepTodayAndActiveRepeatsAbovePastAndExpiredEvenWhenPinned()
    {
        var today = new DateOnly(2026, 12, 3);
        var past = new DateEvent(Guid.NewGuid(), "期中考试", today.AddDays(-7), Pinned: true);
        var expired = past with { Repeat = DateRepeat.Daily, RepeatUntil = today.AddDays(-1), Pinned = false };
        var active = past with { Repeat = DateRepeat.Monthly, Pinned = false };
        var current = past with { Date = today, Pinned = false };
        Assert.Equal(new[] { current, active, past, expired }, CalendarRules.OrderDateEvents([past, expired, active, current], today));
    }
}
