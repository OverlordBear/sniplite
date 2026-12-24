Unicode true
!include "MUI2.nsh"
!include "nsDialogs.nsh"
!include "LogicLib.nsh"
Name "轻截 SnipLite"
OutFile "dist\SnipLite-Setup-1.3.0-x64.exe"
RequestExecutionLevel user
BrandingText "SnipLite  1.3.0   /   Windows x64"
VIProductVersion "1.3.0.0"
VIAddVersionKey "ProductName" "SnipLite"
VIAddVersionKey "FileDescription" "轻截 SnipLite 安装模式"
VIAddVersionKey "FileVersion" "1.3.0"
VIAddVersionKey "LegalCopyright" "SnipLite"
Var Standard
Var Integrated
Var Mode
Page custom Modes Choose
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_LANGUAGE "SimpChinese"
Function Modes
  !insertmacro MUI_HEADER_TEXT "选择安装模式" "两种模式都支持截图、录屏、标注和通知定位。"
  nsDialogs::Create 1018
  Pop $0
  ${NSD_CreateRadioButton} 4u 8u 97% 16u "标准安装"
  Pop $Standard
  ${NSD_CreateLabel} 16u 27u 91% 24u "只为当前用户安装。无需管理员权限，可在设置中选择登录时启用快捷键。"
  Pop $0
  ${NSD_CreateRadioButton} 4u 57u 97% 16u "系统集成"
  Pop $Integrated
  ${NSD_CreateLabel} 16u 76u 91% 27u "安装 Windows 服务，需要管理员权限。登录后由服务管理快捷键代理，其他用户可在设置中开启。"
  Pop $0
  ${NSD_CreateLabel} 4u 114u 97% 20u "切换模式前请先卸载旧版。设置与已保存的文件会保留。"
  Pop $0
  SetRegView 64
  ReadRegStr $0 HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\SnipLite.6F04454B" "InstallLocation"
  ${If} $0 != ""
    ${NSD_Check} $Integrated
  ${Else}
    ${NSD_Check} $Standard
  ${EndIf}
  nsDialogs::Show
FunctionEnd
Function Choose
  ${NSD_GetState} $Integrated $Mode
FunctionEnd
Section
  InitPluginsDir
  SetOutPath "$PLUGINSDIR"
  StrCpy $0 -1
  StrCpy $1 ""
  IfSilent 0 +2
  StrCpy $1 "/S"
  ${If} $Mode == ${BST_CHECKED}
    File "dist\SnipLite-Service-1.3.0-x64.exe"
    ExecShellWait "runas" "$PLUGINSDIR\SnipLite-Service-1.3.0-x64.exe" "$1" SW_SHOWNORMAL $0
  ${Else}
    File "dist\SnipLite-Standard-1.3.0-x64.exe"
    ExecWait '"$PLUGINSDIR\SnipLite-Standard-1.3.0-x64.exe" $1' $0
  ${EndIf}
  SetErrorLevel $0
  SetAutoClose true
SectionEnd
