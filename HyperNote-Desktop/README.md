# HyperNote 2.1.0 桌面版

在 64 位 Windows 10/11 上双击 HyperNote.exe。程序使用系统的 .NET Framework 4.8 和 Microsoft Edge WebView2 运行时，无需启动浏览器或本地服务器。打开后可右键点击任务栏中的紫色笔记图标，选择「固定到任务栏」。

详见[桌面版更新日志](CHANGELOG.md)。新记录默认低优先级，已删除笔记保留在回收站，直到手动还原。保留原项目、日期和状态。

## 从 HTML 版迁移

1. 在 HTML 版点击「导出备份」，保存 JSON 文件。
2. 在桌面版点击「导入」，选择刚才的文件，核对笔记和项目。
3. 如需自动写入文件，点击「开启自动保存」，选择一个新的独立目录。确认顶部显示「已保存至 HyperNote.data.json」。

桌面版默认将笔记保存在当前 Windows 用户的 `%LOCALAPPDATA%\HyperNote\Profile` 中，与浏览器分开。新版可读取旧备份。新写入的 JSON 为格式 3，包含优先级和回收站，HTML 版及旧桌面版无法读取。请使用独立目录并保留旧备份。删除本地配置或更换电脑前，请先导出备份。

## 重新构建

在本目录用 PowerShell 运行 `.\build.ps1`。首次构建从 NuGet 下载指定版本的 WebView2 SDK，校验 SHA-256 后编译。界面来自本目录的 desktop.html。已安装 Playwright 和 Edge 时，可用 node test.cjs 运行界面测试。发布时请随附 WebView2 许可和声明文件。

运行 `.\build.ps1 -Test` 后，连续启动两次 `build\test.exe`。测试窗口会自动关闭，结果写入 `build\result.txt`。使用全新的测试配置时，首项应从 false 变为 true，第二项应保持为 1。测试只使用 build 下的 TestProfile。

