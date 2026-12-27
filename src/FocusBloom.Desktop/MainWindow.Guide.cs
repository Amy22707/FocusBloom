using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using FocusBloom.Core.Guides;
using FocusBloom.Desktop.Presentation;
using FocusBloom.Desktop.ViewModels;
using FocusBloom.Desktop.Windows;

namespace FocusBloom.Desktop;

public partial class MainWindow
{
    private sealed record GuideCallout(string Target, GuideText Text);
    private sealed record GuideSlide(GuideText Title, params GuideCallout[] Callouts);
    private static GuideCallout PointAt(string target, string zh, string en) => new(target, new(zh, en));

    private static readonly Dictionary<string, GuideSlide[]> Tours = new()
    {
        ["projects"] =
        [
            new(new("文件夹用来分组", "Folders organize projects"),
                PointAt("AddFolderButton", "点「新建文件夹」，输入「学习」并保存。文件夹像书架，本身不能计时。",
                    "Select New folder, enter Study, and save. A folder holds projects and cannot be timed.")),
            new(new("在文件夹里新建项目", "Create a project inside the folder"),
                PointAt("SelectedFolderCard", "左侧高亮的是当前文件夹。", "The selected folder appears on the left."),
                PointAt("AddProjectButton", "点「现在建项目」，名称可填「阅读」，确认要放入的文件夹后保存。",
                    "Select Create a project now, enter a name such as Reading, confirm its folder, and save.")),
            new(new("选中项目，再去计时", "Select the project, then open the timer"),
                PointAt("ProjectCard", "刚建的项目会自动选中。以后想换项目，可点另一张项目卡片。",
                    "A new project is selected automatically. To switch later, select another project card."),
                PointAt("Nav:focus", "点「去计时页」，在右侧确认这次要专注的项目。",
                    "Select Open Focus Timer and confirm which project to focus on."))
        ],
        ["focus"] =
        [
            new(new("先选本次要做的事", "Choose what to focus on"),
                PointAt("FocusFolderSelector", "选项目所在的文件夹，例如「学习」。", "Select the folder that holds your project, such as Study."),
                PointAt("ProjectSelector", "选一个具体项目，例如「阅读」。", "Select a project, such as Reading.")),
            new(new("再选计时方式", "Choose a timer mode"),
                PointAt("TimerModeSelector", "正计时无需设时长。选倒计时或番茄循环后，会出现分钟数选项。", "Count up needs no duration. Choosing countdown or Pomodoro reveals the duration options."),
                PointAt("RestrictionModeSelector", "想限制应用时，先在偏好设置配置规则，再选严格模式。", "To limit apps, configure strict focus rules in Settings, then select strict mode.")),
            new(new("开始这一段专注", "Start this session"),
                PointAt("StartButton", "点「开始专注」。做完点「结束」，中途可以暂停。", "Select Start focus. Pause if needed, then select End when done."),
                PointAt("Nav:records", "结束后可到「专注记录」回看这次投入。", "Open Focus History afterward to see the saved session."))
        ],
        ["todos"] =
        [
            new(new("把要做的事写下来", "Write down what you need to do"),
                PointAt("NewTodoButton", "点「新建」，填任务名、截止时间和步骤。", "Select New, then enter a title, deadline, and steps."),
                PointAt("TodoViewSelector", "用列表浏览，或切到四象限排优先级。", "Use the list, or switch to the priority matrix.")),
            new(new("从待办开始专注", "Focus on a task"),
                PointAt("OpenListTodoDetailsButton", "点任务的详情按钮，再选「开始专注」。做完后勾选任务。", "Open the task details, select Start focus, and tick the task when done."))
        ],
        ["planner"] =
        [
            new(new("先选计划周期", "Choose a planning period"),
                PointAt("PlannerPeriod", "选择日、周或月清单。", "Choose a daily, weekly, or monthly list."),
                PointAt("PlannerDate", "选择要计划的日期，也能回看旧计划。", "Pick a date to plan or revisit.")),
            new(new("添加并完成一条计划", "Add and finish a plan item"),
                PointAt("PlannerDraft", "输入一件小事，例如「读十页书」。", "Enter a small task, such as Read ten pages."),
                PointAt("PlannerAdd", "点「添加」。新条目前的方框用于勾掉，右侧三角按钮可开始专注。", "Select Add. Tick the box when done, or use the triangle beside the item to start focus."))
        ],
        ["calendar"] =
        [
            new(new("先选日期和视图", "Choose a date and view"),
                PointAt("CalendarDateButton", "点日期标题可跳到指定日期。", "Select the date heading to jump to a date."),
                PointAt("ModeSelector", "切换日、周、月或课表。", "Switch between day, week, month, and classes.")),
            new(new("把一件事排进日历", "Put something on the calendar"),
                PointAt("CalendarMoreButton", "点「···」打开日历操作，添加安排。切到课表后可管理课程。", "Open the three-dot menu to add an event. Switch to Classes to manage courses."))
        ],
        ["dates"] =
        [
            new(new("记录考试、截止日或纪念日", "Track an exam, deadline, or anniversary"),
                PointAt("NewDateEventButton", "点「新建日期事项」，填名称和日期，再选倒数或正数。", "Select New date event, enter a title and date, and choose count down or count up."),
                PointAt("DateGroupScopeSelector", "用显示范围切换分组。", "Use the scope selector to switch groups."))
        ],
        ["records"] =
        [
            new(new("找回做过的事", "Find previous sessions"),
                PointAt("RecordTimelineButton", "在时间轴按日期找专注记录。", "Find individual sessions by date on the timeline."),
                PointAt("RecordStatisticsButton", "用统计查看这段时间的总量和各项目投入。", "Open Statistics to see totals and time by project."),
                PointAt("RecordReviewButton", "到复盘补记成果和下一步。", "Use Review to add outcomes and next steps."))
        ],
        ["goals"] =
        [
            new(new("目标和习惯怎么选", "Goals and habits"),
                PointAt("NewGoalButton", "用目标追踪累计进度，例如每周专注三小时。", "Set a goal to track progress, such as three focus hours per week."),
                PointAt("NewHabitButton", "用习惯记录重复做的小事，完成后在卡片上打卡。", "Add a habit for a recurring activity and check in on its card."))
        ],
        ["reflection"] =
        [
            new(new("给这一天留个记录", "Record how the day went"),
                PointAt("ReflectionDatePicker", "先选择要记录的日期。", "Choose the date to record."),
                PointAt("EditReflectionButton", "点编辑，选心情，再写几句话或加照片。", "Select Edit, choose a mood, then add a note or photo."))
        ],
        ["browser"] =
        [
            new(new("在专注时打开学习资料", "Open study material during a session"),
                PointAt("AddressBox", "输入网址，按回车打开。", "Enter a URL and press Enter."),
                PointAt("BrowserReturnToTimerButton", "用这里返回计时页。严格模式的网站名单在偏好设置里配置。", "Return to the timer here. Configure strict-mode website rules in Settings."))
        ],
        ["settings"] =
        [
            new(new("在设置里找功能", "Find options in Settings"),
                PointAt("SettingsSearchInput", "搜索「严格模式」「备份」等关键词，可直接展开相关设置。", "Search for strict focus or backup to open the relevant settings."),
                PointAt("", "想再看引导时，搜索「使用指南」，选择功能并点「重播引导」。", "To see a tour again, search for User Guide, choose a topic, and select Replay tour."))
        ]
    };

    private FeatureGuide? _currentGuide;
    private int _guideSlide;
    private (int Number, Rect Bounds)[] _guideBounds = [];
    private readonly TranslateTransform _guideOffset = new();

    private static string GuideLabel(string zh, string en) => UiText.IsEnglish ? en : zh;

    private void InitializeGuide()
    {
        GuideSettingsSection.Header = GuideLabel("使用指南", "User Guide");
        ReplayGuideButton.Content = GuideLabel("重播引导", "Replay tour");
        GuidePrevious.Content = GuideLabel("上一步", "Back");
        GuideSkip.Content = GuideLabel("跳过", "Skip");
        GuideTopicSelector.ItemsSource = FeatureGuide.All.Select(guide => guide.Title.In(UiText.IsEnglish)).ToArray();
        System.Windows.Automation.AutomationProperties.SetName(GuideTopicSelector, (string)GuideSettingsSection.Header);
        GuideTopicSelector.SelectedIndex = 0;
        GuideCard.RenderTransform = _guideOffset;
        GuideOverlay.LayoutUpdated += (_, _) => LayoutGuide();
        GuideOverlay.PreviewKeyDown += (_, args) =>
        {
            if (args.Key != Key.Escape) return;
            CloseGuide();
            args.Handled = true;
        };
    }

    private string? CurrentGuideKey() => MainTabs.SelectedItem == BrowserTab ? "browser" : _navigationTabs
        .FirstOrDefault(item => item.Value == MainTabs.SelectedItem).Key;

    private void UpdateFirstUseGuide()
    {
        var guide = FeatureGuide.All.FirstOrDefault(item => item.Key == CurrentGuideKey());
        if (!_fullscreen && guide is not null && guide == _currentGuide) return;
        HideGuide();
        if (!_fullscreen && guide is not null && _store.GetSetting(guide.SeenSetting) != "True") ShowGuide(guide);
    }

    private void ShowGuide(FeatureGuide guide)
    {
        _currentGuide = guide;
        _guideSlide = 0;
        _studyBrowser.SetGuideVisible(guide.Key == "browser");
        GuideOverlay.Visibility = Visibility.Visible;
        RenderGuideSlide();
        GuideNext.Focus();
    }

    private void HideGuide()
    {
        if (_currentGuide?.Key == "browser") _studyBrowser.SetGuideVisible(false);
        _currentGuide = null;
        GuideOverlay.Visibility = Visibility.Collapsed;
        _guideBounds = [];
        GuideMask.ShowTargets(_guideBounds);
    }

    private void RenderGuideSlide()
    {
        if (_currentGuide is not { } guide) return;
        var slides = Tours[guide.Key];
        var slide = slides[_guideSlide];
        GuideProgress.Text = $"{guide.Title.In(UiText.IsEnglish)}   {_guideSlide + 1} / {slides.Length}";
        GuideHeading.Text = slide.Title.In(UiText.IsEnglish);
        GuideInstructions.Children.Clear();
        for (var index = 0; index < slide.Callouts.Length; index++)
        {
            var callout = slide.Callouts[index];
            GuideInstructions.Children.Add(new TextBlock
            {
                Text = $"{index + 1}. {callout.Text.In(UiText.IsEnglish)}",
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 5)
            });
        }
        GuidePrevious.IsEnabled = _guideSlide > 0;
        GuideAction.Visibility = guide.Key == "projects" && _guideSlide < 2 ? Visibility.Visible : Visibility.Collapsed;
        GuideAction.Content = _guideSlide == 0 ? GuideLabel("现在建文件夹", "Create a folder now") : GuideLabel("现在建项目", "Create a project now");
        GuideNext.Content = _guideSlide + 1 < slides.Length ? GuideLabel("下一步", "Next")
            : guide.Key == "projects" ? GuideLabel("去计时页", "Open Focus Timer") : GuideLabel("知道了", "Got it");
        var target = slide.Callouts.Select(item => FindGuideTarget(item.Target)).FirstOrDefault(element => element is not null);
        target?.BringIntoView();
    }

    private void LayoutGuide()
    {
        if (_currentGuide is not { } guide || GuideOverlay.ActualHeight <= 0) return;
        var callouts = Tours[guide.Key][_guideSlide].Callouts;
        var targets = new List<(int Number, Rect Bounds)>();
        var surface = new Rect(GuideOverlay.RenderSize);
        for (var index = 0; index < callouts.Length; index++)
        {
            var target = FindGuideTarget(callouts[index].Target);
            if (target is null || !target.IsVisible || target.RenderSize.Width < 1 || target.RenderSize.Height < 1) continue;
            var bounds = target.TransformToVisual(GuideOverlay).TransformBounds(new Rect(target.RenderSize));
            for (var parent = VisualTreeHelper.GetParent(target); parent is not null && parent != this; parent = VisualTreeHelper.GetParent(parent))
            {
                if (parent is ScrollContentPresenter viewport)
                    bounds.Intersect(viewport.TransformToVisual(GuideOverlay).TransformBounds(new Rect(viewport.RenderSize)));
            }
            bounds.Intersect(surface);
            if (bounds.IsEmpty || bounds.Width < 8 || bounds.Height < 8) continue;
            bounds.Inflate(4, 4);
            bounds.Intersect(surface);
            targets.Add((index + 1, bounds));
        }
        if (!_guideBounds.SequenceEqual(targets))
        {
            _guideBounds = targets.ToArray();
            GuideMask.ShowTargets(_guideBounds);
        }

        var width = GuideCard.ActualWidth;
        var height = GuideCard.ActualHeight;
        var center = (surface.Height - height) / 2;
        var top = new[] { center, Math.Max(14, center - 155), Math.Min(surface.Height - height - 14, center + 155) }
            .OrderBy(y => targets.Sum(target =>
            {
                var box = target.Bounds;
                box.Inflate(12, 33);
                box.Intersect(new Rect((surface.Width - width) / 2, y, width, height));
                return box.IsEmpty ? 0 : box.Width * box.Height;
            })).First();
        _guideOffset.Y = top - center;
    }

    private FrameworkElement? FindGuideTarget(string key)
    {
        if (key.Length == 0) return null;
        if (key == "SelectedFolderCard")
            return FolderList.ItemContainerGenerator.ContainerFromIndex(FolderList.SelectedIndex) as FrameworkElement;
        if (key == "ProjectCard")
            return ProjectList.ItemContainerGenerator.ContainerFromIndex(ProjectList.SelectedIndex) as FrameworkElement
                ?? ProjectList.ItemContainerGenerator.ContainerFromIndex(0) as FrameworkElement;
        if (key == "AddFolderButton" && !AddFolderButton.IsVisible) return ProjectSidebarToggle;
        if (key.StartsWith("Nav:", StringComparison.Ordinal))
            return GuideVisuals(WorkspaceView).OfType<Button>().FirstOrDefault(button => button.DataContext is NavigationOption option && option.Key == key[4..]);
        return GuideVisuals(WorkspaceView).FirstOrDefault(element => element.Name == key && element.IsVisible);
    }

    private static IEnumerable<FrameworkElement> GuideVisuals(DependencyObject parent)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is FrameworkElement element) yield return element;
            foreach (var descendant in GuideVisuals(child)) yield return descendant;
        }
    }

    private void ReplayGuide_Click(object sender, RoutedEventArgs e)
    {
        if (GuideTopicSelector.SelectedIndex < 0) return;
        var guide = FeatureGuide.All[GuideTopicSelector.SelectedIndex];
        if (guide.Key == "browser") OpenStudyBrowser();
        else NavigateToSection(guide.Key);
        ShowGuide(guide);
    }

    private void PreviousGuide_Click(object sender, RoutedEventArgs e)
    {
        if (_guideSlide == 0) return;
        _guideSlide--;
        RenderGuideSlide();
    }

    private void GuideAction_Click(object sender, RoutedEventArgs e)
    {
        if (_currentGuide?.Key != "projects" || _guideSlide >= 2) return;
        var editor = new ProjectEditorWindow(_viewModel, newFolder: _guideSlide == 0) { Owner = this };
        if (editor.ShowDialog() == true)
        {
            _guideSlide++;
            RenderGuideSlide();
        }
        GuideNext.Focus();
    }

    private void NextGuide_Click(object sender, RoutedEventArgs e)
    {
        if (_currentGuide is not { } guide) return;
        if (_guideSlide + 1 < Tours[guide.Key].Length)
        {
            _guideSlide++;
            RenderGuideSlide();
            return;
        }
        CloseGuide();
        if (guide.Key != "projects") return;
        NavigateToSection("focus");
        ShowGuide(FeatureGuide.All.Single(item => item.Key == "focus"));
    }

    private void SkipGuide_Click(object sender, RoutedEventArgs e) => CloseGuide();

    private void CloseGuide()
    {
        if (_currentGuide is not { } guide) return;
        _store.SaveSetting(guide.SeenSetting, "True");
        HideGuide();
    }
}
