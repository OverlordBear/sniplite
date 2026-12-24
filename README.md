# 轻截 SnipLite

面向 Windows 10 22H2 x64 的本地截图与录屏工具。按 **Win + Shift + S** 框选，在下方工具栏点“录屏”即可继续使用选区。按 **Win + Shift + R** 直接进入录制流程。

![浅色截图界面](docs/home.png)
![深色录屏界面](docs/dark.png)

## 使用

安装后，开始菜单提供区域截图、开始录屏和轻截设置。升级会读取当前用户的安装位置和版本，保留设置与个人文件。升级 1.1 或更早的版本前，请先退出旧版托盘进程。升级 1.2 时请先完成录制并关闭窗口与贴图。

- 截图可标注、复制、保存、贴图置顶或使用本机 OCR。选区外的压暗程度可调，保存的像素使用原始图像。
- 支持区域、整屏和窗口录制，输出 H.264 MP4。可设置系统声音、麦克风、鼠标指针和硬件编码偏好。
- 在设置中分别指定图片和视频的默认目录，或开启逐次另存。录屏另存取消后，原视频留在默认目录。仅复制截图不会生成 PNG。
- 文件保存后可启用 Windows 通知。便携版未注册开始菜单快捷方式时，原生通知可能不可用。
- 关闭界面后默认只保留用户会话中的快捷键进程，无托盘图标。可关闭此功能，或从设置中完全退出。登录启动为可选项。
- 快捷键接管模式在系统占用 Win + Shift + S 时用专用线程识别该组合，不收集按键内容。共存模式、停用或完全退出会释放接管。程序不替换系统组件。

更多操作请看 [使用说明](使用说明.txt)。

## 源码结构

| 文件或目录 | 用途 |
| --- | --- |
| src/App.cs | 单实例与窗口生命周期 |
| src/Capture | 冻结画面、局部重绘、截图标注与 OCR |
| src/Recording | 捕获源、编码参数、录制控制和完成回调 |
| src/Interface | WPF 窗口、组件、主题和设置 |
| src/Shell | 独立快捷键进程、系统通知与快捷键接管 |
| src/Shared | 配置、文件保存和进程通信 |
| tests | 仅用于测试构建的合成图、OCR、保存和录制验证 |
| restore.ps1 和 build.ps1 | 校验依赖、编译与打包 |
| setup.nsi | 当前用户安装、升级与卸载 |

## 构建

在具备 .NET Framework 4.8、VC++ x64 运行库、Media Foundation、Windows PowerShell 5.1 或 PowerShell 7 的 Windows 10 22H2 x64 电脑上运行。首次构建通过 curl.exe 获取依赖并校验摘要。后续构建可以使用本地缓存。

```powershell
.\build.ps1
```

程序生成在 dist\SnipLite，安装包位于 dist。仅编译程序可用 `-SkipSetup`。主程序使用 WPF 和 Windows Forms，快捷键进程独立编译。Windows 自带的 .NET Framework C# 编译器可完成构建。

## 本地验证

```powershell
.\tests\run.ps1
.\tests\run.ps1 -Recording
```

默认检查使用合成图验证界面、像素亮度、PNG 保存和中文 OCR，需要安装简体中文识别组件。可选录制测试会显示合成画面，录制测试窗口，不启用麦克风和系统声音。重绘测试包含 8 次预热和 90 次采样，不包含硬件输入和显示延迟。发布前请重新运行常规构建。

## 第三方组件

[ScreenRecorderLib 7.0.1](https://www.nuget.org/packages/ScreenRecorderLib/7.0.1) 使用 MIT 许可。安装包随附对应许可证。使用 [NSIS 3.11](https://sourceforge.net/projects/nsis/files/NSIS%203/3.11/) 制作安装程序。源码库不包含第三方二进制、用户设置或个人录制文件。

