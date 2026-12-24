Unicode true
!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "x64.nsh"
!include "WordFunc.nsh"
Var OldVersion
Var RestartKeys
!define LINKKEY "Software\Classes\sniplite-6f04454b"
!define PRODUCT "轻截 SnipLite"
!define KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\SnipLite.6F04454B"
Name "${PRODUCT}"
OutFile "dist\SnipLite-Setup-1.2.1-x64.exe"
InstallDir "$LOCALAPPDATA\Programs\SnipLite"
RequestExecutionLevel user
SetCompressor /SOLID lzma
BrandingText "SnipLite  1.2.1   /   Windows x64"
VIProductVersion "1.2.1.0"
VIAddVersionKey "ProductName" "SnipLite"
VIAddVersionKey "FileDescription" "轻截 SnipLite 安装程序"
VIAddVersionKey "FileVersion" "1.2.1"
VIAddVersionKey "LegalCopyright" "SnipLite"
!define MUI_ABORTWARNING
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN "$INSTDIR\SnipLite.exe"
!define MUI_FINISHPAGE_RUN_TEXT "启动轻截"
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
  ReadRegStr $OldVersion HKCU "${KEY}" "DisplayVersion"
  ReadRegStr $1 HKCU "${KEY}" "InstallLocation"
  ${If} $OldVersion != ""
    ${If} ${FileExists} "$1\SnipLite.exe"
      ${VersionCompare} "$OldVersion" "1.2.1" $2
      ${If} $2 == 1
        MessageBox MB_ICONSTOP "当前版本 $OldVersion 更新，请使用对应版本的安装程序。" /SD IDOK
        Abort
      ${EndIf}
      StrCpy $INSTDIR "$1"
      IfSilent +3
      MessageBox MB_OKCANCEL "检测到轻截 $OldVersion，将在原目录更新到 1.2.1。设置、截图和录屏会保留。" IDOK +2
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
Section "轻截主程序（当前用户）" Main
  SectionIn RO
  FindWindow $RestartKeys "" "SnipLite.Keys.6F04454B"
  !insertmacro CheckRunning
  IfFileExists "$INSTDIR\SnipLite.Keys.exe" 0 +3
  ExecWait '"$INSTDIR\SnipLite.Keys.exe" --stop'
  Sleep 250
  SetOutPath "$INSTDIR"
  File "dist\SnipLite\SnipLite.exe"
  File "dist\SnipLite\SnipLite.Keys.exe"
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
  WriteRegStr HKCU "Software\Classes\AppUserModelId\SnipLite.Desktop.Capture" "DisplayName" "轻截 SnipLite"
  WriteRegStr HKCU "${LINKKEY}" "" "URL:SnipLite Capture"
  WriteRegStr HKCU "${LINKKEY}" "URL Protocol" ""
  WriteRegStr HKCU "${LINKKEY}\DefaultIcon" "" '"$INSTDIR\SnipLite.exe",0'
  WriteRegStr HKCU "${LINKKEY}\shell\open\command" "" '"$INSTDIR\SnipLite.exe" --reveal "%1"'
  ExecWait '"$INSTDIR\SnipLite.exe" --register-notifications' $0
  DetailPrint "Windows 通知注册状态 $0"
  WriteRegStr HKCU "${KEY}" "DisplayName" "${PRODUCT}"
  WriteRegStr HKCU "${KEY}" "DisplayVersion" "1.2.1"
  WriteRegStr HKCU "${KEY}" "DisplayIcon" "$INSTDIR\SnipLite.exe"
  WriteRegStr HKCU "${KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "${KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${KEY}" "NoRepair" 1
  StrCmp $RestartKeys 0 +2
  ExecWait '"$INSTDIR\SnipLite.exe" --background'
SectionEnd
Section "桌面快捷方式" Desktop
  CreateShortcut "$DESKTOP\轻截 SnipLite.lnk" "$INSTDIR\SnipLite.exe"
SectionEnd
Section "Uninstall"
  SetRegView 64
  !insertmacro CheckRunning
  IfFileExists "$INSTDIR\SnipLite.Keys.exe" 0 +3
  ExecWait '"$INSTDIR\SnipLite.Keys.exe" --stop'
  Sleep 250
  ExecWait '"$INSTDIR\SnipLite.exe" --remove-notifications'
  ReadRegStr $0 HKCU "${LINKKEY}\shell\open\command" ""
  ${If} $0 == '"$INSTDIR\SnipLite.exe" --reveal "%1"'
    DeleteRegKey HKCU "${LINKKEY}"
  ${EndIf}
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "SnipLite.Keys"
  DeleteRegKey HKCU "Software\Classes\AppUserModelId\SnipLite.Desktop.Capture"
  Delete "$SMPROGRAMS\轻截 SnipLite\区域截图.lnk"
  Delete "$SMPROGRAMS\轻截 SnipLite\开始录屏.lnk"
  Delete "$SMPROGRAMS\轻截 SnipLite\轻截设置.lnk"
  Delete "$INSTDIR\SnipLite.Keys.exe"
  Delete "$INSTDIR\SnipLite.exe"
  Delete "$INSTDIR\ScreenRecorderLib.dll"
  Delete "$INSTDIR\ScreenRecorderLib-LICENSE.txt"
  Delete "$INSTDIR\使用说明.txt"
  Delete "$INSTDIR\Uninstall.exe"
  Delete "$DESKTOP\轻截 SnipLite.lnk"
  Delete "$SMPROGRAMS\轻截 SnipLite\轻截 SnipLite.lnk"
  Delete "$SMPROGRAMS\轻截 SnipLite\卸载轻截.lnk"
  RMDir "$SMPROGRAMS\轻截 SnipLite"
  DeleteRegKey HKCU "${KEY}"
  RMDir "$INSTDIR"
SectionEnd


