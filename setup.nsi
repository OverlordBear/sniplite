Unicode true
!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "x64.nsh"
!include "WordFunc.nsh"
Var OldVersion
Var RestartKeys
!define LINKKEY "Software\Classes\sniplite-6f04454b"
!ifdef SYSTEM_INSTALL
!define PRODUCT "轻截 SnipLite · 服务版"
!define MAIN_TITLE "系统集成（Windows 服务与快捷键代理）"
!else
!define PRODUCT "轻截 SnipLite"
!define MAIN_TITLE "标准安装（当前用户）"
!endif
!define KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\SnipLite.6F04454B"
Name "${PRODUCT}"
!ifdef SYSTEM_INSTALL
OutFile "dist\SnipLite-Service-1.5.0-x64.exe"
InstallDir "$PROGRAMFILES64\SnipLite"
RequestExecutionLevel admin
!else
OutFile "dist\SnipLite-Standard-1.5.0-x64.exe"
InstallDir "$LOCALAPPDATA\Programs\SnipLite"
RequestExecutionLevel user
!endif
SetCompressor /SOLID lzma
BrandingText "SnipLite  1.5.0   /   Windows x64"
VIProductVersion "1.5.0.0"
VIAddVersionKey "ProductName" "SnipLite"
VIAddVersionKey "FileDescription" "轻截 SnipLite 安装程序"
VIAddVersionKey "FileVersion" "1.5.0"
VIAddVersionKey "LegalCopyright" "SnipLite"
!define MUI_ABORTWARNING
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_INSTFILES
!ifndef SYSTEM_INSTALL
!define MUI_FINISHPAGE_RUN "$INSTDIR\SnipLite.exe"
!define MUI_FINISHPAGE_RUN_TEXT "启动轻截"
!endif
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "SimpChinese"

Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_ICONSTOP "需要 64 位 Windows。"
    Abort
  ${EndIf}
  ReadRegDWORD $0 HKLM "SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" "Release"
  ${If} $0 < 528040
    MessageBox MB_ICONSTOP "请先安装 .NET Framework 4.8 或更高版本。"
    Abort
  ${EndIf}
  SetRegView 64
!ifdef SYSTEM_INSTALL
  SetShellVarContext all
  StrCpy $INSTDIR "$PROGRAMFILES64\SnipLite"
  ReadRegStr $0 HKCU "${KEY}" "InstallLocation"
!else
  SetShellVarContext current
  ReadRegStr $0 HKLM "${KEY}" "InstallLocation"
!endif
  ${If} $0 != ""
  ${AndIf} ${FileExists} "$0\SnipLite.exe"
    MessageBox MB_ICONSTOP "请先卸载另一种安装模式的轻截，设置及图片、视频会保留。" /SD IDOK
    Abort
  ${EndIf}
  ReadRegStr $OldVersion SHCTX "${KEY}" "DisplayVersion"
  ReadRegStr $1 SHCTX "${KEY}" "InstallLocation"
  ${If} $OldVersion != ""
    ${If} ${FileExists} "$1\SnipLite.exe"
      ${VersionCompare} "$OldVersion" "1.5.0" $2
      ${If} $2 == 1
        MessageBox MB_ICONSTOP "当前版本 $OldVersion 更新，请使用对应版本的安装程序。" /SD IDOK
        Abort
      ${EndIf}
!ifndef SYSTEM_INSTALL
      StrCpy $INSTDIR "$1"
!endif
      IfSilent +3
      MessageBox MB_OKCANCEL "检测到轻截 $OldVersion，将在原目录更新到 1.5.0。设置、截图和录屏会保留。" IDOK +2
      Abort
    ${EndIf}
  ${EndIf}
  ReadRegDWORD $0 HKLM "SOFTWARE\Microsoft\VisualStudio\14.0\VC\Runtimes\x64" "Installed"
  ${If} $0 != 1
    MessageBox MB_ICONSTOP "请安装 Microsoft Visual C++ 2015–2022 x64 运行库后重试。$\r$\nhttps://aka.ms/vs/17/release/vc_redist.x64.exe"
    Abort
  ${EndIf}
FunctionEnd
!macro CheckRunning
  System::Call 'kernel32::OpenMutexW(i 0x100000, i 0, w "Local\SnipLite.6F04454B")p.r0'
  ${If} $0 != 0
    System::Call 'kernel32::CloseHandle(p r0)'
    MessageBox MB_ICONEXCLAMATION "轻截正在运行，请保存录制、关闭窗口和贴图后重试。1.1 及更早版本请从托盘退出。" /SD IDOK
    Abort
  ${EndIf}
!macroend
!macro StopAgent
  IfFileExists "$INSTDIR\SnipLite.Agent.exe" 0 +3
  ExecWait '"$INSTDIR\SnipLite.Agent.exe" --stop'
  Sleep 300
!macroend
!macro ManageService Action
  ClearErrors
  StrCpy $0 -1
  ExecWait '"$INSTDIR\SnipLite.Service.exe" --${Action}' $0
  ${If} ${Errors}
  ${OrIf} $0 != 0
    MessageBox MB_ICONSTOP "Windows 服务操作失败（${Action}，错误 $0）。请检查管理员权限。" /SD IDOK
    SetErrorLevel 2
    Abort
  ${EndIf}
!macroend
Section "${MAIN_TITLE}" Main
  SectionIn RO
  FindWindow $RestartKeys "" "SnipLite.Keys.6F04454B"
  !insertmacro CheckRunning
!ifdef SYSTEM_INSTALL
  ${If} ${FileExists} "$INSTDIR\SnipLite.Service.exe"
    !insertmacro ManageService stop
  ${EndIf}
!else
  IfFileExists "$INSTDIR\SnipLite.Keys.exe" 0 +3
  ExecWait '"$INSTDIR\SnipLite.Keys.exe" --stop'
  Sleep 250
  Delete "$INSTDIR\SnipLite.Keys.exe"
!endif
  !insertmacro StopAgent
  SetOutPath "$INSTDIR"
  File "dist\SnipLite\SnipLite.exe"
  File "dist\SnipLite\SnipLite.Agent.exe"
!ifdef SYSTEM_INSTALL
  File "dist\SnipLite.Service.exe"
!endif
  File "dist\SnipLite\ScreenRecorderLib.dll"
  File "dist\SnipLite\ScreenRecorderLib-LICENSE.txt"
  File "dist\SnipLite\使用说明.txt"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateDirectory "$SMPROGRAMS\轻截 SnipLite"
  CreateShortcut "$SMPROGRAMS\轻截 SnipLite\轻截 SnipLite.lnk" "$INSTDIR\SnipLite.exe"
  CreateShortcut "$SMPROGRAMS\轻截 SnipLite\卸载轻截.lnk" "$INSTDIR\Uninstall.exe"
  CreateShortcut "$SMPROGRAMS\轻截 SnipLite\区域截图.lnk" "$INSTDIR\SnipLite.exe" "--shot"
  CreateShortcut "$SMPROGRAMS\轻截 SnipLite\开始录屏.lnk" "$INSTDIR\SnipLite.exe" "--record"
  CreateShortcut "$SMPROGRAMS\轻截 SnipLite\轻截设置.lnk" "$INSTDIR\SnipLite.exe" "--settings"
  WriteRegStr SHCTX "Software\Classes\AppUserModelId\SnipLite.Desktop.Capture" "DisplayName" "轻截 SnipLite"
  WriteRegStr SHCTX "${LINKKEY}" "" "URL:SnipLite Capture"
  WriteRegStr SHCTX "${LINKKEY}" "URL Protocol" ""
  WriteRegStr SHCTX "${LINKKEY}\DefaultIcon" "" '"$INSTDIR\SnipLite.exe",0'
  WriteRegStr SHCTX "${LINKKEY}\shell\open\command" "" '"$INSTDIR\SnipLite.exe" --reveal "%1"'
  ExecWait '"$INSTDIR\SnipLite.exe" --register-notifications' $0
  DetailPrint "Windows 通知注册状态 $0"
  WriteRegStr SHCTX "${KEY}" "DisplayName" "${PRODUCT}"
  WriteRegStr SHCTX "${KEY}" "DisplayVersion" "1.5.0"
  WriteRegStr SHCTX "${KEY}" "DisplayIcon" "$INSTDIR\SnipLite.exe"
  WriteRegStr SHCTX "${KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr SHCTX "${KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD SHCTX "${KEY}" "NoModify" 1
  WriteRegDWORD SHCTX "${KEY}" "NoRepair" 1
!ifdef SYSTEM_INSTALL
  ClearErrors
  ReadRegDWORD $0 HKCU "Software\SnipLite" "ServiceSignIn"
  ${If} ${Errors}
    WriteRegDWORD HKCU "Software\SnipLite" "ServiceSignIn" 1
  ${EndIf}
  !insertmacro ManageService install
!else
  ReadRegStr $0 HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "SnipLite.Keys"
  ${If} $0 != ""
    WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "SnipLite.Keys" '"$INSTDIR\SnipLite.exe" --background'
  ${EndIf}
  StrCmp $RestartKeys 0 +2
  ExecWait '"$INSTDIR\SnipLite.exe" --background'
!endif
SectionEnd
Section "桌面快捷方式" Desktop
  CreateShortcut "$DESKTOP\轻截 SnipLite.lnk" "$INSTDIR\SnipLite.exe"
SectionEnd
Section "Uninstall"
  SetRegView 64
!ifdef SYSTEM_INSTALL
  SetShellVarContext all
  StrCpy $INSTDIR "$PROGRAMFILES64\SnipLite"
!endif
  !insertmacro CheckRunning
!ifdef SYSTEM_INSTALL
  !insertmacro ManageService remove
  Delete "$INSTDIR\SnipLite.Service.exe"
  DeleteRegValue HKCU "Software\SnipLite" "ServiceSignIn"
!endif
  !insertmacro StopAgent
  ExecWait '"$INSTDIR\SnipLite.exe" --remove-notifications'
  ReadRegStr $0 SHCTX "${LINKKEY}\shell\open\command" ""
  ${If} $0 == '"$INSTDIR\SnipLite.exe" --reveal "%1"'
    DeleteRegKey SHCTX "${LINKKEY}"
  ${EndIf}
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "SnipLite.Keys"
  DeleteRegKey SHCTX "Software\Classes\AppUserModelId\SnipLite.Desktop.Capture"
  Delete "$SMPROGRAMS\轻截 SnipLite\区域截图.lnk"
  Delete "$SMPROGRAMS\轻截 SnipLite\开始录屏.lnk"
  Delete "$SMPROGRAMS\轻截 SnipLite\轻截设置.lnk"
  Delete "$INSTDIR\SnipLite.Agent.exe"
  Delete "$INSTDIR\SnipLite.exe"
  Delete "$INSTDIR\ScreenRecorderLib.dll"
  Delete "$INSTDIR\ScreenRecorderLib-LICENSE.txt"
  Delete "$INSTDIR\使用说明.txt"
  Delete "$INSTDIR\Uninstall.exe"
  Delete "$DESKTOP\轻截 SnipLite.lnk"
  Delete "$SMPROGRAMS\轻截 SnipLite\轻截 SnipLite.lnk"
  Delete "$SMPROGRAMS\轻截 SnipLite\卸载轻截.lnk"
  RMDir "$SMPROGRAMS\轻截 SnipLite"
  DeleteRegKey SHCTX "${KEY}"
  RMDir "$INSTDIR"
SectionEnd


