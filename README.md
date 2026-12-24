# 轻截 SnipLite

面向 Windows 10 22H2 x64 的本地截图与录屏工具。按 **Win + Shift + S** 打开顶部工具栏，默认截图。切换到“录屏”可拖选区域、从列表选择窗口，或选择鼠标所在屏幕的全屏。确认声音设置后点击“开始录制”。**Win + Shift + R** 直接打开录屏工具栏。已框选截图时，也可在下方工具栏点“录屏”沿用选区。

![截图工具栏](docs/shot-mode.png)
![录屏工具栏](docs/record-mode.png)

![浅色截图界面](docs/home.png)
![深色录屏界面](docs/dark.png)

## 使用

运行 SnipLite-Setup-1.3.1-x64.exe 选择安装方式。开始菜单提供区域截图、开始录屏和轻截设置。请先完成录制并关闭窗口与贴图。同模式可覆盖升级，切换模式前请先卸载原版。卸载保留设置与个人文件。

| 模式 | 安装位置 | 快捷键 |
| --- | --- | --- |
| 标准安装 | 当前用户的 LocalAppData\Programs\SnipLite | 无需管理员权限，可选登录自启 |
| 系统集成 | Program Files\SnipLite | 管理员安装，Windows 服务默认为安装账户启用登录快捷键，其他账户可在设置中开启 |

在 services.msc 中可以查看“轻截 SnipLite”。服务名为 SnipLite，以 LocalSystem 运行，负责在交互用户的会话中启动普通权限代理并检查异常退出。服务自身不采集画面或按键。代理仅处理快捷键，按需启动主程序。选择“完全退出”会释放当前会话的快捷键，服务仍在运行。要在下次登录时保持关闭，请先关闭设置中的登录选项。

- 截图可标注、复制、保存、贴图置顶或使用本机 OCR。选区外的压暗程度可调，保存的像素使用原始图像。
- 支持区域、整屏和窗口录制，输出 H.264 MP4。可设置系统声音、麦克风、鼠标指针和硬件编码偏好。
- 在设置中分别指定图片和视频的默认目录，或开启逐次另存。录屏另存取消后，原视频留在默认目录。仅复制截图不会生成 PNG。
- 安装版保存后可发送 Windows 通知。点击通知正文或“打开文件位置”，资源管理器会选中这条通知对应的文件。文件已移动时会尝试打开原目录。便携版可使用应用内的定位功能。
- 关闭界面并关闭所有贴图后，空闲主程序退出。快捷键代理无托盘图标。
- 快捷键接管模式在系统占用 Win + Shift + S 时使用低级键盘钩子识别该组合，不保存按键内容。共存模式、停用或完全退出会释放接管。程序不替换系统组件。

更多操作请看 [使用说明](使用说明.txt)。

### 与 Windows 10 自带截图一起使用

保留“接管截图”时，轻截响应 **Win + Shift + S**。如需另一个入口，可在 Windows 10 的“设置 → 轻松使用 → 键盘”里开启使用 **PrtSc** 打开屏幕截图。选择“与系统共存”或完全退出轻截，即可把 **Win + Shift + S** 交还给系统。快捷键进程只在当前用户会话运行，无需安装 Windows 服务。

安装程序按所选安装范围注册专用通知协议。每条通知用 Windows 数据保护 API 封装文件路径，主程序退出后仍可定位。卸载时会清理当前用户通知和协议注册，保留个人文件。

## 源码结构

| 文件或目录 | 用途 |
| --- | --- |
| src/App.cs | 单实例与窗口生命周期 |
| src/Capture | 冻结画面、局部重绘、截图标注与 OCR |
| src/Recording | 捕获源、编码参数、录制控制和完成回调 |
| src/Interface | WPF 窗口、组件、主题和设置 |
| src/Shell | 系统通知与文件定位 |
| src/Native | C++ Windows 服务与独立快捷键代理 |
| src/Shared | 配置、文件保存和进程通信 |
| tests | 仅用于测试构建的合成图、OCR、保存和录制验证 |
| restore.ps1 和 build.ps1 | 校验依赖、编译与打包 |
| choose.nsi、setup.nsi | 模式选择、两种安装包、升级与卸载 |

## 构建

在具备 .NET Framework 4.8、VC++ x64 运行库、Media Foundation、Windows PowerShell 5.1 或 PowerShell 7 的 Windows 10 22H2 x64 电脑上运行。首次构建通过 curl.exe 获取依赖并校验摘要。后续构建可以使用本地缓存。

```powershell
.\build.ps1
```

程序生成在 dist\SnipLite，安装包位于 dist。仅编译程序可用 `-SkipSetup`。主程序使用 WPF 和 Windows Forms，由系统自带的 .NET Framework C# 编译器构建。原生组件使用 [LLVM-MinGW](https://github.com/mstorsjo/llvm-mingw/releases/tag/20261215)，首次构建自动下载约 191 MB 的工具链并校验 SHA-256。Standard、Service 两个独立安装包也可分别使用。

## 本地验证

```powershell
.\tests\run.ps1
.\tests\run.ps1 -Recording
```

默认检查使用合成图验证界面、像素亮度、PNG 保存和中文 OCR，需要安装简体中文识别组件。可选录制测试会显示合成画面，录制测试窗口，不启用麦克风和系统声音。重绘测试包含 8 次预热和 90 次采样，不包含硬件输入和显示延迟。发布前请重新运行常规构建。

安装服务版并启用登录快捷键后，运行 `.\tests\service.ps1` 可只读检查自动启动、代理所属会话、通知协议和卸载程序。

## 第三方组件

[ScreenRecorderLib 7.0.1](https://www.nuget.org/packages/ScreenRecorderLib/7.0.1) 使用 MIT 许可。安装包随附对应许可证。使用 [NSIS 3.11](https://sourceforge.net/projects/nsis/files/NSIS%203/3.11/) 制作安装程序。源码库不包含第三方二进制、用户设置或个人录制文件。

