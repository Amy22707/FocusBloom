namespace FocusBloom.Core.Guides;

public sealed record GuideText(string Chinese, string English)
{
    public string In(bool english) => english ? English : Chinese;
}

public sealed record FeatureGuide(string Key, GuideText Title, params GuideText[] Steps)
{
    public string SeenSetting => "ui.guide.tour." + Key;

    public static IReadOnlyList<FeatureGuide> All { get; } =
    [
        new("focus", new("专注计时", "Focus Timer"),
            new("选一个项目，例如「阅读」。选择正计时、倒计时或番茄循环，需要时设定时长。", "Choose a project, such as Reading. Select count up, countdown, or Pomodoro, and set a duration if needed."),
            new("点「开始专注」。中途可以暂停，做完点「结束」，再到「专注记录」查看。", "Select Start focus. Pause if you need to, then end the session and find it in Focus History."),
            new("想限制分心的应用？先在「偏好设置」配置严格模式规则，再用严格模式开始。", "To limit distracting apps, set up strict focus rules in Settings, then start a session in strict mode.")),
        new("projects", new("项目库", "Projects"),
            new("项目是你想长期记录的活动，例如「阅读」或「高数复习」。可先建文件夹，再新建项目。", "A project tracks an activity over time, such as Reading or Math Review. Create a folder, then add a project."),
            new("保存后，点选项目卡片，再到「专注计时」点「开始专注」。也可以在计时页右侧切换项目。", "After saving, select the project card, then open Focus Timer and select Start focus. You can also change projects on the right side of the timer page.")),
        new("todos", new("待办事项", "Tasks"),
            new("新建一条要完成的事，例如「交高数作业」。可以设截止日期、拆成小步骤，或用四象限分清轻重缓急。", "Add a task, such as Submit math homework. Set a deadline, add steps, or use the priority matrix to sort by importance and urgency."),
            new("打开任务，选择「开始专注」。计时结束后可查看关联记录，做完再把任务标为完成。", "Open a task and start a focus session from it. You can check the linked session afterward and mark the task done when it is complete.")),
        new("planner", new("计划本", "Planner"),
            new("选日、周或月清单，再选日期。比如在今天的清单里写下「读十页书」。", "Choose a daily, weekly, or monthly list and pick a date. Try adding Read ten pages to today's list."),
            new("做完勾选前面的方框。也可以从某一条直接开始专注，或用日期切换回看之前的计划。", "Tick the box when you're done. You can also start a focus session from an item or change the date to revisit earlier plans.")),
        new("calendar", new("日历与课表", "Calendar & Classes"),
            new("用周历或月历查看安排，给要做的事留出一段时间，例如周三下午两点复习。", "Use the week or month view to see your schedule and set aside time for a task, such as reviewing on Wednesday at 2 p.m."),
            new("有固定课程时，切换到课表，填写课程名称、星期和节次。", "For recurring classes, switch to Classes and enter the course name, weekday, and periods.")),
        new("dates", new("日期事项", "Date Events"),
            new("添加考试、报名截止或纪念日，填上名称和日期。", "Add an exam, registration deadline, or anniversary with a name and a date."),
            new("选择倒数看还剩几天，或选正数看已经过去多久。", "Count down to see how many days remain, or count up to see how much time has passed.")),
        new("records", new("专注记录", "Focus History"),
            new("结束一次专注后，到这里按日期查看记录。想知道一周学了多久，可以切到统计。", "After a session, find it here by date. Switch to statistics to see how much time you focused this week."),
            new("可补记完成了什么和下次要做什么，方便下次接着做。", "Add what you got done and what to do next so you can pick up where you left off.")),
        new("goals", new("目标与习惯", "Goals & Habits"),
            new("给自己设一个目标，例如每周专注三小时。专注记录会计入相应进度。", "Set a goal, such as focusing for three hours a week. Your sessions count toward your progress."),
            new("想记录每天做的小事，可以新增习惯，例如「读十页书」，完成后打卡。", "For something you do regularly, add a habit such as Read ten pages and check it off when you finish.")),
        new("reflection", new("心情与复盘", "Mood & Reflection"),
            new("在月历中选一天，记录当天的心情，也可以写几句话或加照片。", "Choose a date on the calendar to record your mood. You can add a few lines or a photo."),
            new("想复盘时，可以记下今天做了什么、哪里卡住了，以及明天准备从哪一步开始。", "For a reflection, jot down what you did, where you got stuck, and what you'd like to start with tomorrow.")),
        new("browser", new("学习浏览器", "Study Browser"),
            new("在地址栏输入学习资料的网址，按回车打开。", "Enter the address of your study material and press Enter."),
            new("想在严格专注时限制访问的网站，可以到「偏好设置」编辑网站规则。", "To restrict websites during strict focus, edit the website rules in Settings.")),
        new("settings", new("偏好设置", "Settings"),
            new("可以调整语言、外观、专注素材和严格模式规则，也可以设置桌面组件。", "Change the language, appearance, focus media, strict focus rules, and desktop widgets."),
            new("换电脑前，可在「数据备份与恢复」导出资料。想重新看某个功能的用法，打开这里的「使用指南」。", "Before moving to another computer, export your data under Backup & Restore. Open User Guide here to revisit instructions for any feature."))
    ];
}
