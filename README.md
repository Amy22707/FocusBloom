# 一刻专注 · FocusBloom

一刻专注是一款适用于 Windows 和 macOS 的专注与学习管理软件。把一个项目拆成待办，排进日历，从任务直接开始计时。开启严格模式后，可以按自己设置的名单限制其他软件的使用。结束后可以回看投入了多久、完成了什么，以及下次从哪里继续。

[下载 1.0.3](https://github.com/Amy22707/FocusBloom/releases/latest) · Windows x64 与 macOS 14+ · 离线使用 · 无需注册

![「阅读」全屏专注计时，背景为「湖畔暮色」](docs/screenshots/focus.jpg)

## 下载与运行

**Mac** 在「关于本机」查看芯片类型，下载 [Apple 芯片版](https://github.com/Amy22707/FocusBloom/releases/latest/download/FocusBloom-macOS-arm64.dmg) 或 [Intel 版](https://github.com/Amy22707/FocusBloom/releases/latest/download/FocusBloom-macOS-x64.dmg)。打开 DMG，将 FocusBloom 拖进「应用程序」后启动。[macOS 安装与迁移](docs/macos.md)

**Windows**

1. 下载 [Windows 安装包](https://github.com/Amy22707/FocusBloom/releases/latest/download/FocusBloom-Windows-x64.msi)。也可下载 [便携版](https://github.com/Amy22707/FocusBloom/releases/latest/download/FocusBloom-Windows-x64-Offline.zip)，完整解压后打开 `FocusBloom.exe`。
2. 双击 MSI，按向导选择安装位置和是否创建桌面快捷方式。安装后可从开始菜单打开 FocusBloom，也可在完成页选择启动。
3. 在「待办事项」创建一条任务，打开详情并选择「开始专注」。结束后，到「专注记录」查看投入、补记成果和下一步。

安装包内含 .NET 桌面运行时。安装包尚未签名，Windows 可能显示发布者提示。

内置学习浏览器需要 Microsoft Edge WebView2 Runtime。Windows 11 随系统预装，绝大多数 Windows 10 设备也已安装，通常可直接使用。访问网页需要网络。

如果内置浏览器提示缺少运行时，可前往[微软官方下载页](https://developer.microsoft.com/en-us/microsoft-edge/webview2/#download-section)手动补装 Evergreen WebView2 Runtime。

## 1.0.3 更新提醒

下次有正式版发布时，一刻专注会在你结束专注或休息后提醒你。弹窗里可以查看新功能、立即更新、稍后再看，或跳过这次更新。下载完成并通过校验后，软件会自动备份本机资料。

使用 1.0.2 或更早版本的用户，请先手动升级到 1.0.3。之后可在「偏好设置 → 关于」管理更新提醒。

## 任务与日程

- **重复待办** · 每周都要交的作业只需填写一次。选好首次截止日期和总次数，或自己指定几个日期。每次都能独立勾选、改期或删除，日历会显示对应的完成状态。
- **分区查看** · 待办分为「未完成」和「已完成」。日期事项优先显示今天和未来的安排，已过去的放在下方。
- **首次使用引导** · 按页面上的编号找到操作按钮。需要再看时，打开「偏好设置 → 使用指南」。
- **窗口唤回** · 再次点击软件图标即可回到已打开的窗口。Windows 版同时缩小了卡片上的三点菜单。

![每一期待办按截止日期单独显示，勾选后移到已完成区](docs/screenshots/tasks.png)

## 功能

- **专注计时** · 正计时、倒计时和番茄循环，支持暂停、中断恢复、全屏、置顶浮窗，以及自定义背景、文字和声音。
- **自定义软件使用限制** · 在「偏好设置 → 严格模式规则」添加应用。黑名单只限制名单中的应用，白名单只允许名单中的应用，系统必要应用会自动放行。开始严格专注后生效，暂停期间继续限制，休息或结束时解除。也可为内置学习浏览器单独设置网站规则。
- **项目与待办** · 用项目预设生成可编辑的待办，给任务拆子任务、定截止日期或安排时间块。用四象限查看优先级，在项目里看累计投入和剩余预估。
- **电子计划本** · 独立的「计划本」页面保存日、周、月规划。周计划可分到每天，月计划可分到每周，完成后勾选划掉。用日期导航和月历翻看之前的计划。
- **日历与课表** · 在周历或月历查看任务、项目截止和实际投入。支持 CSV 课程导入、多学期切换、日期倒数、系统提醒和 ICS 导出。
- **习惯与心情** · 在日视图一键打卡不同项目。用心情月历回看每天的状态，给复盘加文字和照片。
- **记录与桌面组件** · 按日期和项目回看专注投入、成果与下一步。把计时、日历、习惯等组件放在桌面上。

| 日期事项                                       | 日历安排                                        |
| ------------------------------------------ | ------------------------------------------- |
| ![按分组查看即将到来的日期与已过去的事项](docs/screenshots/dates.png) | ![周日历中的开会、导师讨论和考试安排](docs/screenshots/calendar.png) |
| **习惯打卡**                                   | **心情月历**                                    |
| ![习惯日视图和当天进度](docs/screenshots/habits.png) | ![心情月历和图文复盘](docs/screenshots/mood.png)     |

<details>
<summary>查看专注统计</summary>

![专注时长趋势和项目投入占比](docs/screenshots/statistics.png)

</details>

## 浏览器扩展

独立扩展支持 Chrome、Microsoft Edge 和 Firefox，提供正计时、倒计时和网站黑白名单。规则、记录和偏好都保存在当前浏览器，无需账号或桌面软件。

- **Chrome**：打开 [Chrome 网上应用店](https://chromewebstore.google.com/detail/bainekabolmfljpcbebdgmpepmjmednn)，点击「添加至 Chrome」。
- **Microsoft Edge**：从 [Releases](https://github.com/Amy22707/FocusBloom/releases/latest) 下载 `FocusBloom-chromium.zip` 并解压。打开 `edge://extensions/`，开启开发者模式，再加载包含 `manifest.json` 的文件夹。
- **Firefox 140+**：打开 [Firefox 附加组件商店](https://addons.mozilla.org/firefox/addon/%E4%B8%80%E5%88%BB%E4%B8%93%E6%B3%A8-focusbloom/)，点击「添加到 Firefox」。

升级手动安装的 Edge 扩展时，将新文件解压到原目录，再在扩展管理页点击「重新加载」，即可继续使用原有记录。[功能展示与安装指南](https://amy22707.github.io/amy-studio/focusbloom/#browser-extension)

## 数据、备份与更新

任务、计时记录、习惯和复盘保存在当前用户的本机资料目录。离线版的核心功能无需联网。

- **备份与迁移** · 在「偏好设置 → 数据备份与恢复」导出 `.fbbak` 文件。手动和自动备份均包含自定义背景、声音、句子和复盘照片。换电脑时，在新电脑的同一页面恢复。
- **退出** · 关闭窗口会将软件缩到系统托盘。要彻底退出，请右键托盘图标，选择「退出」。
- **更新提醒** · 在「偏好设置 → 关于」手动检查更新，或开启每天一次的自动检查。软件通过 GitHub 查询正式版，专注和休息期间不会弹窗。选择「稍后提醒」后，最早次日再提醒。跳过某个版本后，仍可手动检查。
- **安装更新** · 点击「立即更新」后，软件会下载对应的安装包，校验通过后备份本机资料。Windows 安装版跟随向导操作，便携版请退出后完整解压 ZIP。Mac 请把新版拖入「应用程序」并选择替换。GitHub 下载不畅时，可使用弹窗中的百度网盘入口。
- **旧版升级** · 如果当前版本没有自动检查选项，请先导出备份，完全退出软件，再从本页下载新版安装。程序和个人资料分开存放。

## 反馈与致谢

遇到问题可在 [GitHub Issues](https://github.com/Amy22707/FocusBloom/issues) 反馈。请附上操作系统版本、软件版本和复现步骤，截图时记得遮盖私人信息。

软件图标由 [@芋鱼_yu](https://xhslink.cn/o/6cydnJJz1q1) 绘制，在此表示衷心感谢。

构建环境与项目结构见[开发文档](docs/development.md)。
