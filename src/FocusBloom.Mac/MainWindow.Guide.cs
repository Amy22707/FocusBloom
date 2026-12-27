using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using FocusBloom.Core.Guides;

namespace FocusBloom.Mac;

internal sealed partial class MainWindow
{
    private static readonly string[] GuideKeys =
        ["focus", "projects", "todos", "planner", "calendar", "goals", "reflection", "records", "settings", "browser"];

    private static FeatureGuide MacGuide(FeatureGuide guide) => guide.Key switch
    {
        "focus" => guide with { Steps =
        [
            new("点「开始专注」，在弹出的窗口中选择项目、计时方式和时长，再点「开始」。", "Select Start focus, choose a project, timer mode, and duration in the dialog, then select Start."),
            new("中途可以暂停，做完点「结束」，再到「专注记录」查看。", "Pause if needed, then end the session and find it in Focus History."),
            guide.Steps[2]
        ] },
        "projects" => guide with { Steps =
        [
            new("点「新建项目」，名称填「阅读」，分组填「个人」。分组像文件夹，只用来归类。", "Select New project. Enter Reading as the name and Personal as the group. A group is a folder for projects."),
            new("保存后，找到「阅读」卡片，点卡片上的「专注」。", "Save, find the Reading card, and select Focus on that card."),
            new("在弹窗中确认项目，选计时方式并点「开始」。记录会归到这个项目。", "Confirm the project and timer mode in the dialog, then select Start. The session is filed under this project.")
        ] },
        "todos" => guide with { Steps =
        [
            new("新建一条要完成的事，可以指定文件夹和截止日期。", "Add a task and choose its folder and deadline."),
            new("在任务卡片上点「专注」即可开始关联计时。做完后，勾选任务旁的方框。", "Select Focus on the task card to time it. Tick the box next to the task when it's done.")
        ] },
        "dates" => guide with { Steps =
        [
            new("在「日历与课表」的视图菜单里选「日期事项」，再点「新建日期事项」，填写名称和日期。", "Choose Date events in the Calendar & Classes view menu, then select New date event and enter a name and date."),
            guide.Steps[1]
        ] },
        "records" => guide with { Steps =
        [
            new("选开始和结束日期，查看这段时间的专注总量、各项目投入和每次记录。", "Choose a date range to see your total focus time, time by project, and individual sessions."),
            guide.Steps[1]
        ] },
        "browser" => guide with { Steps =
        [
            new("在地址栏输入学习资料的网址，然后点「前往」。", "Enter the address of your study material, then select Go."),
            guide.Steps[1]
        ] },
        _ => guide
    };

    private readonly Grid _guideOverlay = new() { Background = Brushes.Transparent, IsVisible = false };
    private readonly MacGuideMask _guideMask = new() { IsHitTestVisible = false };
    private FeatureGuide? _activeGuide;
    private Border? _guideCard;
    private int _guideIndex;
    private bool _replayGuide;

    private void InitializeGuide(Grid shell)
    {
        Grid.SetColumnSpan(_guideOverlay, 3);
        _guideOverlay.Children.Add(_guideMask);
        _guideOverlay.LayoutUpdated += (_, _) => PositionGuide();
        _guideOverlay.KeyDown += (_, args) =>
        {
            if (args.Key != Key.Escape) return;
            CloseGuide();
            args.Handled = true;
        };
        shell.Children.Add(_guideOverlay);
    }

    private string CurrentGuideKey => _section == 4 && _calendarView == 2 ? "dates" : GuideKeys[_section];

    private void UpdateGuide()
    {
        var guide = FeatureGuide.All.Single(item => item.Key == CurrentGuideKey);
        if (_fullscreen)
        {
            HideGuide();
            return;
        }
        if (_activeGuide?.Key == guide.Key) return;
        HideGuide();
        if (_replayGuide || _store.GetSetting(guide.SeenSetting) != "True")
            ShowGuide(guide);
    }

    private void ShowGuide(FeatureGuide guide)
    {
        _activeGuide = MacGuide(guide);
        _guideIndex = 0;
        if (guide.Key == "browser") _browser.IsVisible = false;
        _guideOverlay.IsVisible = true;
        RenderGuide();
    }

    private void HideGuide()
    {
        if (_activeGuide?.Key == "browser") _browser.IsVisible = true;
        _activeGuide = null;
        _guideOverlay.IsVisible = false;
        _guideMask.ShowTargets([]);
    }

    private void CloseGuide()
    {
        if (_activeGuide is not { } guide) return;
        _store.SaveSetting(guide.SeenSetting, "True");
        HideGuide();
    }

    // A project walkthrough separates creation, selecting the card, and starting its timer.
    private int GuidePageSize(FeatureGuide guide) => guide.Key is "projects" or "focus" ? 1 : 2;

    private void RenderGuide()
    {
        if (_activeGuide is not { } guide) return;
        var pageSize = GuidePageSize(guide);
        var pages = (guide.Steps.Length + pageSize - 1) / pageSize;
        var progress = Label($"{guide.Title.In(_english)}   {_guideIndex + 1} / {pages}", 13);
        var heading = Label(T("快速上手", "Quick start"), 19, true);
        var steps = guide.Steps.Skip(_guideIndex * pageSize).Take(pageSize)
            .Select((step, index) => Label($"{index + 1}. {step.In(_english)}")).ToArray();
        var back = Button(T("上一步", "Back"), () => { _guideIndex--; RenderGuide(); });
        back.IsEnabled = _guideIndex > 0;
        var next = Button(_guideIndex + 1 == pages ? T("知道了", "Got it") : T("下一步", "Next"), () =>
        {
            if (_guideIndex + 1 == pages) CloseGuide();
            else { _guideIndex++; RenderGuide(); }
        }, true);
        var actions = Row(Button(T("跳过", "Skip"), CloseGuide), back, next);
        if (_guideCard is not null) _guideOverlay.Children.Remove(_guideCard);
        _guideCard = Card([progress, heading, .. steps, actions]);
        _guideCard.MaxWidth = 430;
        _guideCard.HorizontalAlignment = HorizontalAlignment.Center;
        _guideCard.VerticalAlignment = VerticalAlignment.Center;
        _guideOverlay.Children.Add(_guideCard);
        next.Focus();
    }

    private Control? FindGuideTarget(string key, int index)
    {
        Control? Match(string label) => _page.GetVisualDescendants().OfType<Button>().FirstOrDefault(button => Equals(button.Content, label));
        Control? ChoiceAt(int position) => _page.GetVisualDescendants().OfType<ComboBox>().ElementAtOrDefault(position);
        Control? DateAt(int position) => _page.GetVisualDescendants().OfType<DatePicker>().ElementAtOrDefault(position);
        Control? Nav(int section) => _nav.Children.ElementAtOrDefault(section);
        return (key, index) switch
        {
            ("focus", 0) => Match(T("开始专注", "Start focus")),
            ("focus", 1) => Match(T("结束", "End")) ?? Nav(7),
            ("focus", 2) => Nav(8),
            ("projects", 0) => Match(T("新建项目", "New project")),
            ("projects", 1) => Match(T("专注", "Focus")),
            ("todos", 0) => Match(T("新建待办", "New task")),
            ("todos", 1) => Match(T("专注", "Focus")),
            ("planner", 0) => ChoiceAt(0),
            ("planner", 1) => Match(T("添加计划", "Add plan")),
            ("calendar", 0) => Match(T("安排时间", "Schedule time")),
            ("calendar", 1) => ChoiceAt(0),
            ("dates", 0) => Match(T("新建日期事项", "New date event")),
            ("dates", 1) => ChoiceAt(0),
            ("records", 0) => DateAt(0),
            ("records", 1) => Match(T("编辑成果", "Edit outcome")),
            ("goals", 0) => Match(T("新建目标", "New goal")),
            ("goals", 1) => Match(T("新建习惯", "New habit")),
            ("reflection", 0) => DateAt(0) ?? ChoiceAt(0),
            ("reflection", 1) => Match(T("编辑记录", "Edit entry")),
            ("settings", 1) => _page.GetVisualDescendants().OfType<Expander>().FirstOrDefault(),
            ("browser", 0) => _page.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(),
            ("browser", 1) => Nav(8),
            _ => null
        };
    }

    private void PositionGuide()
    {
        if (_activeGuide is not { } guide || _guideCard is null) return;
        var surface = new Rect(_guideOverlay.Bounds.Size);
        var targets = new List<(int Number, Rect Area)>();
        var pageSize = GuidePageSize(guide);
        for (var index = 0; index < pageSize; index++)
        {
            var target = FindGuideTarget(guide.Key, _guideIndex * pageSize + index);
            if (target is null || !target.IsVisible || target.TranslatePoint(default, _guideOverlay) is not { } position) continue;
            var area = new Rect(position, target.Bounds.Size).Inflate(4).Intersect(surface);
            if (target.GetVisualAncestors().Contains(_scroll) && _scroll.TranslatePoint(default, _guideOverlay) is { } viewport)
                area = area.Intersect(new Rect(viewport, _scroll.Bounds.Size));
            if (area.Width > 8 && area.Height > 8) targets.Add((index + 1, area));
        }
        _guideMask.ShowTargets(targets);
        var card = _guideCard.Bounds;
        var offset = new[] { 0d, -140d, 140d }.FirstOrDefault(y =>
            card.Y + y >= 10 && card.Bottom + y <= surface.Bottom - 10 &&
            !targets.Any(target => target.Area.Inflate(24).Intersects(card.Translate(new Vector(0, y)))));
        if (_guideCard.RenderTransform is not TranslateTransform transform || transform.Y != offset)
            _guideCard.RenderTransform = new TranslateTransform(0, offset);
    }

    private Control GuideSettingsCard()
    {
        var title = T("使用指南", "User Guide");
        var topics = Choice(FeatureGuide.All.Select(guide => guide.Title.In(_english)));
        Avalonia.Automation.AutomationProperties.SetName(topics, title);
        var replay = Button(T("重播引导", "Replay tour"), () =>
        {
            if (topics.SelectedIndex < 0) return;
            var key = FeatureGuide.All[topics.SelectedIndex].Key;
            var section = key == "dates" ? 4 : Array.IndexOf(GuideKeys, key);
            if (section == 4) _calendarView = key == "dates" ? 2 : 0;
            HideGuide();
            _replayGuide = true;
            try { Navigate(section); }
            finally { _replayGuide = false; }
        }, true);
        return Card(new Expander { Header = title, Content = Row(topics, replay) });
    }
}

internal sealed class MacGuideMask : Control
{
    private static readonly Brush Shade = new SolidColorBrush(Color.FromArgb(146, 18, 28, 38));
    private static readonly Brush Marker = new SolidColorBrush(Color.FromRgb(41, 108, 89));
    private static readonly Pen Outline = new(Brushes.White, 2);
    private (int Number, Rect Area)[] _targets = [];

    internal void ShowTargets(IReadOnlyList<(int Number, Rect Area)> targets)
    {
        if (_targets.SequenceEqual(targets)) return;
        _targets = targets.ToArray();
        InvalidateVisual();
    }

    public override void Render(DrawingContext drawing)
    {
        Geometry mask = new RectangleGeometry(new Rect(Bounds.Size));
        foreach (var (_, area) in _targets)
            mask = new CombinedGeometry(GeometryCombineMode.Exclude, mask, new RectangleGeometry(area, 7, 7));
        drawing.DrawGeometry(Shade, null, mask);
        foreach (var (number, area) in _targets)
        {
            drawing.DrawRectangle(null, Outline, area, 7, 7);
            var x = Math.Clamp(area.Left + 14, 15, Math.Max(15, Bounds.Width - 15));
            var above = area.Top >= 38;
            var edge = above ? area.Top : area.Bottom;
            var center = new Point(x, edge + (above ? -19 : 19));
            var arrow = new StreamGeometry();
            using (var path = arrow.Open())
            {
                path.BeginFigure(new Point(x, edge), true);
                path.LineTo(new Point(x - 6, edge + (above ? -10 : 10)));
                path.LineTo(new Point(x + 6, edge + (above ? -10 : 10)));
                path.EndFigure(true);
            }
            drawing.DrawGeometry(Marker, null, arrow);
            drawing.DrawEllipse(Marker, Outline, center, 13, 13);
            var label = new FormattedText(number.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, Typeface.Default, 14, Brushes.White);
            drawing.DrawText(label, new Point(x - label.Width / 2, center.Y - label.Height / 2));
        }
    }
}
