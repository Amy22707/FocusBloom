using Avalonia.Controls;
using Avalonia.Media;
using System.Globalization;
using FocusBloom.Core.Projects;
using FocusBloom.Core.Statistics;
using FocusBloom.Core.Todos;
using FocusBloom.Infrastructure.Storage;

namespace FocusBloom.Mac;

internal sealed partial class MainWindow
{
    private readonly string[] _colors = ["#487A8B", "#4C668D", "#718578", "#668B7E", "#467467", "#AD8566", "#896329", "#8C604E", "#AE748D", "#925A60", "#927DAF", "#775883"];
    private Guid? _taskFolder;
    private ChecklistPeriod _period;
    private bool _subdivide;
    private Guid? _historyPlanner;

    private void ProjectsPage()
    {
        _page.Children.Add(AsyncButton(T("新建项目", "New project"), () => EditProject(null), true));
        foreach (var group in _store.GetProjects().GroupBy(item => item.Category))
        {
            _page.Children.Add(GroupHeader(group.Key, "Project", id =>
            {
                var item = _store.GetProjects().Single(project => project.Id == id);
                _store.SaveProject(item with { Category = group.Key });
            }));
            foreach (var project in group)
            {
                var time = _store.GetRecords().Where(record => record.ProjectId == project.Id).Sum(record => record.FocusDuration.TotalMinutes);
                var detail = project.Plan?.Deadline is { } deadline ? $"{deadline:yyyy-MM-dd} · " : "";
                _page.Children.Add(Card(Row(DragHandle("Project", project.Id), Label(project.Name, 17, true)), Label(detail + T($"{time:0} 分钟", $"{time:0} min")),
                    Row(AsyncButton(T("专注", "Focus"), () => StartFocus(project: project)), AsyncButton(T("编辑", "Edit"), () => EditProject(project)),
                        project.Id == SqliteFocusStore.DefaultProjectId ? new TextBlock() : AsyncButton(T("删除", "Delete"), () => Delete(project.Name, () => _store.DeleteProject(project.Id))))));
            }
        }
    }

    private async Task EditProject(FocusProject? existing)
    {
        var name = Input(existing?.Name ?? ""); var group = Input(existing?.Category ?? T("个人", "Personal"));
        var goal = Input(existing?.Plan?.Goal ?? "", true); var deadline = DateInput(existing?.Plan?.Deadline);
        var milestones = Input(string.Join("\n", existing?.Plan?.Milestones.Select(m => (m.Completed ? "[x] " : "[ ] ") + m.Title) ?? []), true);
        if (await Form(T("项目", "Project"), [Field(T("名称", "Name"), name), Field(T("分组", "Group"), group),
            Field(T("目标", "Goal"), goal), Field(T("截止日期", "Due date"), deadline), Field(T("里程碑（每行一项）", "Milestones, one per line"), milestones)], () =>
        {
            var title = Required(name); var category = Required(group);
            var items = Text(milestones).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(line => new ProjectMilestone(line.StartsWith("[x] ") || line.StartsWith("[ ] ") ? line[4..] : line, line.StartsWith("[x] "))).ToArray();
            var plan = new ProjectPlan(Text(goal), DateValue(deadline), items);
            _store.SaveFolder(category);
            _store.SaveProject(new(existing?.Id ?? Guid.NewGuid(), title, category, existing?.Color ?? _colors[0], plan));
        })) Refresh();
    }

    private void TasksPage()
    {
        var folders = _store.GetTodoFolders();
        var selected = _taskFolder is { } id ? folders.ToList().FindIndex(f => f.Id == id) + 1 : 0;
        var filter = Choice(new[] { T("全部文件夹", "All folders") }.Concat(folders.Select(f => f.Name)), selected);
        filter.SelectionChanged += (_, _) => { _taskFolder = filter.SelectedIndex > 0 ? folders[filter.SelectedIndex - 1].Id : null; Refresh(); };
        _page.Children.Add(Row(filter, AsyncButton(T("新建待办", "New task"), () => EditTask(null), true),
            AsyncButton(T("新建文件夹", "New folder"), NewTaskFolder)));
        var tasks = _store.GetTodos().Where(todo => _taskFolder is null || todo.FolderId == _taskFolder).ToArray();
        if (tasks.Length == 0) Empty();
        foreach (var currentFolder in folders.Where(folder => _taskFolder is null || folder.Id == _taskFolder))
        {
            _page.Children.Add(GroupHeader(currentFolder.Name, "Todo", id =>
            {
                var item = _store.GetTodos().Single(todo => todo.Id == id);
                _store.SaveTodo(item with { FolderId = currentFolder.Id });
            }));
            var rows = tasks.Where(todo => todo.FolderId == currentFolder.Id)
                .OrderBy(todo => todo.Status == TodoStatus.Completed).ThenBy(todo => todo.DueDate ?? DateOnly.MaxValue).ThenBy(todo => todo.DueTime);
            bool? lastDone = null;
            foreach (var todo in rows)
            {
                var done = todo.Status == TodoStatus.Completed;
                if (done != lastDone)
                {
                    _page.Children.Add(Label(done ? T("已完成", "Completed") : T("未完成", "Open"), 14, true));
                    lastDone = done;
                }
                var check = new CheckBox { IsChecked = done, Content = new TextBlock { Text = todo.Title, TextDecorations = done ? TextDecorations.Strikethrough : null } };
                check.IsCheckedChanged += (_, _) =>
                {
                    _store.SaveTodo(todo with { Status = check.IsChecked == true ? TodoStatus.Completed : TodoStatus.Pending,
                        CompletedAt = check.IsChecked == true ? DateTimeOffset.Now : null }); Refresh();
                };
                _page.Children.Add(Card(Row(DragHandle("Todo", todo.Id), check), Label(string.Join(" · ", new[] { todo.DueDate?.ToString("yyyy-MM-dd"), todo.DueTime?.ToString("HH:mm"), todo.Notes }.Where(t => !string.IsNullOrWhiteSpace(t)))),
                    Row(AsyncButton(T("专注", "Focus"), () => StartFocus(todo: todo)), AsyncButton(T("编辑", "Edit"), () => EditTask(todo)),
                        AsyncButton(T("删除", "Delete"), () => Delete(todo.Title, () => _store.DeleteTodo(todo.Id))))));
            }
        }
    }

    private async Task NewTaskFolder()
    {
        var name = Input(); var category = Input(T("个人", "Personal"));
        if (await Form(T("新建文件夹", "New folder"), [Field(T("名称", "Name"), name), Field(T("分类", "Category"), category)], () =>
        {
            var group = Required(category); var title = Required(name);
            var id = Guid.NewGuid(); _store.SaveTodoCategory(group); _store.SaveTodoFolder(new(id, title, group)); _taskFolder = id;
        })) Refresh();
    }

    private async Task EditTask(TodoItem? existing)
    {
        var folders = _store.GetTodoFolders();
        if (folders.Count == 0) { await NewTaskFolder(); folders = _store.GetTodoFolders(); }
        if (folders.Count == 0) return;
        var name = Input(existing?.Title ?? ""); var notes = Input(existing?.Notes ?? "", true); var date = DateInput(existing?.DueDate);
        var time = Input(existing?.DueTime?.ToString("HH:mm", CultureInfo.InvariantCulture) ?? "");
        var repeat = Choice([T("不重复", "Never"), T("每日", "Daily"), T("每周", "Weekly"), T("每两周", "Every two weeks"),
            T("每月", "Monthly"), T("自选日期", "Custom dates")]);
        var count = Input("4");
        var countField = Field(T("总次数（含首次）", "Total occurrences"), count);
        var extra = new SortedSet<DateOnly>();
        var extraDate = DateInput(null);
        var chips = Row();
        var custom = new StackPanel { Spacing = 6 };
        custom.Children.Add(Row(extraDate, Button(T("添加日期", "Add date"), () =>
        {
            if (DateValue(extraDate) is not { } selected || selected == DateValue(date) || !extra.Add(selected)) return;
            Button? chip = null;
            chip = Button($"{selected:yyyy-MM-dd}  ×", () => { extra.Remove(selected); chips.Children.Remove(chip!); });
            chips.Children.Add(chip);
            extraDate.SelectedDate = null;
        })));
        custom.Children.Add(chips);
        var hint = Label(T("每个日期生成一条待办，可分别勾选、编辑或删除。", "Each date creates a separate task you can complete, edit, or delete."), 12);
        void UpdateRepeat()
        {
            var mode = (TodoRepeat)repeat.SelectedIndex;
            countField.IsVisible = mode is not (TodoRepeat.Once or TodoRepeat.Custom);
            custom.IsVisible = mode == TodoRepeat.Custom;
            hint.IsVisible = mode != TodoRepeat.Once;
        }
        repeat.SelectionChanged += (_, _) => UpdateRepeat();
        UpdateRepeat();
        var folder = Choice(folders.Select(f => f.Name), Math.Max(0, folders.ToList().FindIndex(f => f.Id == (existing?.FolderId ?? _taskFolder))));
        var estimated = Input(existing?.EstimatedMinutes?.ToString() ?? "");
        var steps = Input(string.Join("\n", existing?.Steps?.Select(step => (step.Completed ? "[x] " : "[ ] ") + step.Title) ?? []), true);
        var resume = Input(existing?.ResumeNote ?? "", true);
        var projects = _store.GetProjects();
        var project = Choice(new[] { T("不关联项目", "No linked project") }.Concat(projects.Select(item => item.Name)),
            Math.Max(0, projects.ToList().FindIndex(item => item.Id == existing?.PreferredProjectId) + 1));
        var important = new CheckBox { Content = T("重要", "Important"), IsChecked = existing?.Important ?? false };
        var urgent = new CheckBox { Content = T("紧急", "Urgent"), IsChecked = existing?.Urgent ?? false };
        if (await Form(T("待办事项", "Task"), [Field(T("名称", "Name"), name), Field(T("文件夹", "Folder"), folder),
            Field(T("截止日期", "Due date"), date), Field(T("截止时间（可选，HH:mm）", "Time (optional, HH:mm)"), time),
            Row(Field(T("重复", "Repeat"), repeat), countField), custom, hint,
            Field(T("备注", "Notes"), notes), Row(important, urgent), Field(T("预计分钟数", "Estimated minutes"), estimated),
            Field(T("子任务（每行一项）", "Subtasks, one per line"), steps), Field(T("下次从哪里继续", "Where to resume"), resume), Field(T("关联项目", "Linked project"), project)], () =>
        {
            var title = Required(name); var folderId = folders[folder.SelectedIndex].Id;
            var task = existing ?? new TodoItem(Guid.NewGuid(), folderId, title);
            var first = DateValue(date);
            TimeOnly? dueTime = null;
            if (Text(time).Length != 0)
            {
                if (first is null || !TimeOnly.TryParseExact(Text(time), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
                    throw new FormatException(T("请设置截止日期，并按 HH:mm 填写时间。", "Choose a due date and enter the time as HH:mm."));
                dueTime = parsed;
            }
            var mode = (TodoRepeat)repeat.SelectedIndex;
            IReadOnlyList<DateOnly> dates = [];
            if (mode != TodoRepeat.Once)
            {
                if (first is null) throw new FormatException(T("请先选择截止日期。", "Choose a due date first."));
                var total = mode == TodoRepeat.Custom ? 0 : Number(count, 2, TodoSchedule.MaxCount);
                try { dates = TodoSchedule.Dates(first.Value, mode, total, extra); }
                catch (ArgumentOutOfRangeException)
                { throw new FormatException(T("请选择 2 至 365 个不同的有效日期。", "Choose 2 to 365 distinct valid dates.")); }
            }
            task = task with { Title = title, FolderId = folderId, Notes = Text(notes), DueDate = first, DueTime = dueTime,
                Important = important.IsChecked == true, Urgent = urgent.IsChecked == true, ResumeNote = Text(resume),
                PreferredProjectId = project.SelectedIndex <= 0 ? null : projects[project.SelectedIndex - 1].Id,
                EstimatedMinutes = Text(estimated).Length == 0 ? null : Number(estimated, 1, 100000),
                Steps = Text(steps).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(line => new TodoStep(line.StartsWith("[x] ") || line.StartsWith("[ ] ") ? line[4..] : line, line.StartsWith("[x] "))).ToArray() };
            var batch = TodoSchedule.Expand(task, dates);
            var others = _store.GetTodos();
            if (batch.Count > 1 && batch.Any(item => others.Any(other => TodoSchedule.Conflicts(item, other))))
                throw new FormatException(T("已有同名待办，请选择不同的截止日期或时间。", "Choose a different due date or time for tasks with the same name."));
            _store.SaveTodos(batch, existing is null ? null : _store.GetReminderOptions("待办", existing.Id));
        })) Refresh();
    }

    private void PlannerPage()
    {
        var period = Choice([T("日计划", "Daily"), T("周计划", "Weekly"), T("月计划", "Monthly")], (int)_period);
        period.SelectionChanged += (_, _) => { _period = (ChecklistPeriod)period.SelectedIndex; Refresh(); };
        var split = new CheckBox { Content = _period == ChecklistPeriod.Month ? T("按周", "By week") : T("按天", "By day"),
            IsChecked = _subdivide, IsVisible = _period != ChecklistPeriod.Day };
        split.IsCheckedChanged += (_, _) => { _subdivide = split.IsChecked == true; Refresh(); };
        var scope = ChecklistScope.For(_period, _day, _subdivide);
        var store = new PeriodicChecklist(_store); var entries = store.Read(scope);
        _page.Children.Add(DayNavigation());
        _page.Children.Add(Row(period, split, AsyncButton(T("添加计划", "Add plan"), () => EditPlan(null), true)));
        if (entries.Count == 0) Empty();
        foreach (var entry in entries)
        {
            var check = new CheckBox { IsChecked = entry.Done, Content = new TextBlock { Text = entry.Text,
                TextDecorations = entry.Done ? TextDecorations.Strikethrough : null, TextWrapping = TextWrapping.Wrap } };
            check.IsCheckedChanged += (_, _) => { store.Save(scope, store.Read(scope).Select(item => item.Id == entry.Id ? item with { Done = check.IsChecked == true } : item)); Refresh(); };
            var actions = Row(AsyncButton(T("专注", "Focus"), () => StartFocus(plan: entry)), AsyncButton(T("编辑", "Edit"), () => EditPlan(entry)),
                Button(T("记录", "History"), () => { _historyPlanner = entry.Id; Navigate(7); }),
                AsyncButton(T("删除", "Delete"), () => Delete(entry.Text, () => store.Save(scope, store.Read(scope).Where(item => item.Id != entry.Id)))));
            _page.Children.Add(Card(check, actions));
        }
        async Task EditPlan(ChecklistEntry? existing)
        {
            var text = Input(existing?.Text ?? "");
            if (await Form(T("计划事项", "Plan item"), [Field(T("内容", "Description"), text)], () =>
            {
                var title = Required(text); var list = store.Read(scope);
                store.Save(scope, existing is null ? list.Append(new(Guid.NewGuid(), title, false))
                    : list.Select(item => item.Id == existing.Id ? item with { Text = title } : item));
            })) Refresh();
        }
    }

    private void HistoryPage()
    {
        var from = DateInput(_day.AddDays(-6)); var until = DateInput(_day);
        var summary = new StackPanel { Spacing = 8 };
        void Load()
        {
            summary.Children.Clear();
            var filter = new StatisticsFilter(DateValue(from) ?? Today.AddDays(-6), DateValue(until) ?? Today);
            var snapshot = FocusStatistics.Build(_store.GetRecords().Where(record => _historyPlanner is null || record.PlannerItemId == _historyPlanner), filter);
            summary.Children.Add(Card(Label(Clock(snapshot.Duration), 24, true), Label(T($"{snapshot.Count} 次专注 · {snapshot.ActiveDays} 天", $"{snapshot.Count} sessions · {snapshot.ActiveDays} active days"))));
            foreach (var item in snapshot.Projects)
                summary.Children.Add(Card(Label(ProjectName(item.ProjectId), 15, true), Label(Clock(item.Duration))));
            foreach (var item in snapshot.Sessions)
            {
                var record = item.Record;
                var name = record.PlannerTitle ?? (record.TodoId is { } todo ? _store.GetTodos(true).FirstOrDefault(item => item.Id == todo)?.Title : null) ?? ProjectName(record.ProjectId);
                var outcome = _store.GetOutcome(record.Id);
                summary.Children.Add(Card(Label(name, 17, true), Label($"{record.StartedAt.LocalDateTime:yyyy-MM-dd HH:mm} · {Clock(item.IncludedDuration)}"),
                    Label(outcome?.Summary ?? ""), AsyncButton(T("编辑成果", "Edit outcome"), async () =>
                    {
                        var result = Input(outcome?.Summary ?? "", true); var next = Input(outcome?.NextStep ?? "", true);
                        if (await Form(T("专注成果", "Session outcome"), [Field(T("成果", "Outcome"), result), Field(T("下一步", "Next step"), next)],
                            () => _store.SaveOutcome(new(record.Id, Text(result), outcome?.Quantity, outcome?.Unit ?? "", Text(next))))) Load();
                    })));
            }
        }
        _page.Children.Add(Row(Field(T("从", "From"), from), Field(T("到", "To"), until)));
        from.SelectedDateChanged += (_, _) => Load(); until.SelectedDateChanged += (_, _) => Load();
        _page.Children.Add(Row(Button(T("全部记录", "All records"), () => { _historyPlanner = null; Load(); }),
            AsyncButton(T("导出 CSV", "Export CSV"), () => ExportHistory(from, until, false)),
            AsyncButton(T("导出 Markdown", "Export Markdown"), () => ExportHistory(from, until, true))));
        _page.Children.Add(summary); Load();
    }
    private async Task ExportHistory(DatePicker from, DatePicker to, bool markdown)
    {
        var filter = new StatisticsFilter(DateValue(from) ?? Today.AddDays(-6), DateValue(to) ?? Today);
        var snapshot = FocusStatistics.Build(_store.GetRecords().Where(record => _historyPlanner is null || record.PlannerItemId == _historyPlanner), filter);
        var extension = markdown ? "md" : "csv";
        var path = await SaveFile(T("导出专注记录", "Export focus records"), "FocusBloom-records", extension);
        if (path is null) return;
        static string Csv(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
        var lines = markdown ? new List<string> { "# FocusBloom", $"{filter.From:yyyy-MM-dd} – {filter.To:yyyy-MM-dd}", "", Clock(snapshot.Duration), "" }
            : new List<string> { "Project,Started,Ended,Minutes,Plan" };
        foreach (var session in snapshot.Sessions)
        {
            var record = session.Record;
            lines.Add(markdown ? $"- {record.StartedAt.LocalDateTime:yyyy-MM-dd HH:mm} · {record.PlannerTitle ?? ProjectName(record.ProjectId)} · {Clock(session.IncludedDuration)}"
                : string.Join(',', new[] { ProjectName(record.ProjectId), record.StartedAt.ToString("O"), record.EndedAt.ToString("O"), session.IncludedDuration.TotalMinutes.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture), record.PlannerTitle ?? "" }.Select(Csv)));
        }
        await File.WriteAllLinesAsync(path, lines); Report(path);
    }

}
