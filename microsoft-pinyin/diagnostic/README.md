# 微软拼音兼容性测试招募

欢迎使用 **Windows 10 微软拼音** 的朋友帮忙定位候选栏不跟随的问题。Windows 11 用户也可以提交对照结果。尤其需要「能预览猫条，实际输入时没有」的样本。

**PinyinProbe 1.0 是独立诊断工具。微软拼音皮肤正式版仍为 0.12，尚未确认 Win10 兼容。** 不需要安装星眠，不需要修改个性化、切换新旧输入法或重启。Win10 没有对应主题入口时直接跳过背景设置。

[下载诊断 ZIP](https://github.com/yyyyolo7a79-sketch/jiqi-cat-IE-skin/releases/download/microsoft-pinyin-probe-v1.0/jiqi-cat-pinyin-probe-1.0.zip) · [发布页和 SHA-256](https://github.com/yyyyolo7a79-sketch/jiqi-cat-IE-skin/releases/tag/microsoft-pinyin-probe-v1.0)

## 怎么测

1. 完整解压，双击 PinyinProbe.exe。工具未签名，使用普通用户权限。请勿关闭系统安全防护。工具不显示猫条。
2. 切到微软拼音中文模式。知道新旧版就选一下，不知道就保留「版本不确定」。
3. 点「开始检测」，在本窗口输入 jiqi，不选词，保持候选栏 3 秒。按 Esc，再点「生成报告」。15 秒后自动结束。只在测试框聚焦时采样，显示 0 次请重试。
4. 核对报告，点「另存为 TXT」或选中报告复制。关闭窗口即退出，删除解压目录即可移除。没有候选栏或没有检测到变化也欢迎反馈。

## 如何反馈

[新建 GitHub Issue](https://github.com/yyyyolo7a79-sketch/jiqi-cat-IE-skin/issues/new?title=%5BPinyinProbe%5D%20Windows%2010) 或把报告私下发给邀请你的人。GitHub Issue 公开可见，请先检查内容。无需截图，也不要提供账号、路径或真实输入内容。

- 测试时有没有看到微软拼音候选栏？横排还是竖排？
- 若已安装星眠，托盘「预览动画 5 秒」和在记事本里打字分别能看到动画吗？没安装请写「未安装」。
- 如果只在特定应用失效，请写应用名称。若关心自启，请说明重启后是否曾手动打开或退出星眠。
- 附上核对过的报告。若无法启动工具，提供 Windows 版本和错误提示即可。

## 会读取什么

点击开始后，工具在本地对比输入前后附近的桌面窗口。报告包含系统版本和位数、测试框与窗口 DPI、手选模式、组词起止消息是否出现、采样次数、窗口尺寸、扩展样式、可见性或 DWM 筛选结果、与 0.12 规则不符的原因。只输出预设的宿主进程名称或类别，未知进程的普通窗口类名省略。窗口类名属于技术标识，请自行核对。

只读检查当前用户的 JiqiStarCatPinyin 登录登记、参数、常规本地路径的文件存在性及本会话同名进程数量。报告不含路径、窗口标题、进程 ID、绝对坐标、按键、输入文本或候选词。工具不截图、不联网提交、不登记自启、不修改输入法。只在点击另存时写出报告。

## 如何判断

- 「通过」只说明几何、窗口类、外壳进程等条件吻合。邻近浮窗可能无关，窗口也可能被遮挡。结果只作排查线索。
- 「没有变化」可能是子窗口、系统合成界面、窗口超出采样区域或输入时间过短。工具不会强行把其他浮窗识别为输入法。每次扫描最多遍历 4096 个句柄，报告最多保留 24 种特征。
- 「已登记」仅表示存在启动命令。请在 Windows 设置的「应用 → 启动」或任务管理器的启动应用中检查是否禁用。Windows 可能延迟启动。退出星眠会保留自启设置。
- 0.12 的开关只匹配当前 EXE 路径和 --login 参数。换目录前先取消勾选，退出后移动，再重新开启。已换目录可在新位置重新勾选，检查路径。启动命令连同引号和参数请控制在 260 字符以内。
- 0.12 在 Windows 11 25H2 横排环境测试过。Win10 1703 之前缺少其直接调用的 DPI 接口。诊断程序使用 DPI 清单，早于 1607 时跳过窗口 DPI 查询并按 96 估算。尚未实测 Windows 10。

## 开发与核对

在源码目录用 Windows PowerShell 运行 .\build.ps1，使用 .NET Framework 4.x 自带编译器。需要上级 src 里的 Host.cs 和 cat.ico。构建会对照 0.12 的 Host.Fit 测试尺寸、缩放、样式、隐藏标志，并检查报告和界面。窗口类名、外壳 PID、阴影扣减和长宽比是项目观测规则，微软没有在以下接口中承诺这些值能唯一标识拼音候选栏。

- [微软关于 Windows 11 文本输入主题的说明](https://blogs.windows.com/windows-insider/2021/11/17/announcing-windows-11-insider-preview-build-22504/)
- [窗口枚举范围](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-findwindowexw) · [窗口归属](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-getwindowthreadprocessid) · [窗口类名](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-getclassnamew)
- [可见性](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-iswindowvisible) · [窗口边界与 DPI 虚拟化](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-getwindowrect) · [DWM 属性](https://learn.microsoft.com/windows/win32/api/dwmapi/ne-dwmapi-dwmwindowattribute) · [扩展样式](https://learn.microsoft.com/windows/win32/winmsg/extended-window-styles)
- [应用清单](https://learn.microsoft.com/windows/win32/sbscs/application-manifests) · [窗口 DPI](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-getdpiforwindow) · [进程 DPI](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-setprocessdpiawarenesscontext)
- [组词消息](https://learn.microsoft.com/windows/win32/intl/wm-ime-startcomposition) · [登录启动项](https://learn.microsoft.com/windows/win32/setupapi/run-and-runonce-registry-keys)
