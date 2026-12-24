param([switch]$TestBuild,[switch]$SkipSetup)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
& .\restore.ps1 -NoInstaller:($TestBuild -or $SkipSetup)
$fw="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$bin='dist\SnipLite'
New-Item -ItemType Directory -Force -Path $bin | Out-Null
Copy-Item 使用说明.txt $bin
Copy-Item tools\build\x64\ScreenRecorderLib.dll $bin
Copy-Item tools\LICENSE "$bin\ScreenRecorderLib-LICENSE.txt"
$refs=@('System.Drawing.dll','System.Security.dll','System.Windows.Forms.dll','System.Web.Extensions.dll','System.Xaml.dll',"$fw\WPF\PresentationFramework.dll","$fw\WPF\PresentationCore.dll","$fw\WPF\WindowsBase.dll","$fw\WPF\WindowsFormsIntegration.dll")
foreach($lib in 'System.Runtime.WindowsRuntime','System.Runtime','System.Runtime.InteropServices.WindowsRuntime'){
 $refs+=(Get-ChildItem "$env:windir\Microsoft.NET\assembly\GAC_MSIL\$lib" -Recurse -Filter "$lib.dll" | Select-Object -First 1).FullName
}
foreach($lib in 'Foundation','Storage','Graphics','Media','Globalization','System','UI','Data'){
 $refs+="$env:windir\System32\WinMetadata\Windows.$lib.winmd"
}
$refs+="$bin\ScreenRecorderLib.dll"
$args2=$refs|ForEach-Object {"/r:$_"}
$common=@('/nologo','/utf8output','/target:winexe','/platform:x64','/optimize+','/win32manifest:src\app.manifest','/win32icon:src\SnipLite.ico')
& "$fw\csc.exe" @common "/r:$fw\WPF\WindowsBase.dll" /out:dist\SnipLite\SnipLite.Keys.exe src\Shared\Bridge.cs src\Shell\KeyHost.cs src\Shell\SnipShortcut.cs
if($LASTEXITCODE -ne 0){throw 'Shortcut host compilation failed'}
$code=@('src\App.cs','src\Interface\*.cs','src\Capture\*.cs','src\Recording\*.cs','src\Shared\*.cs','src\Shell\Alerts.cs','src\Shell\CaptureLink.cs')
if($TestBuild){$code+=@('/define:DIAGNOSTICS','tests\Check.cs')}
& "$fw\csc.exe" @common /out:dist\SnipLite\SnipLite.exe @args2 @code

if($LASTEXITCODE -ne 0){throw 'compile failed'}
if($SkipSetup -or $TestBuild){return}
if(Test-Path setup.nsi){& .\tools\nsis-3.11\makensis.exe /V2 setup.nsi; if($LASTEXITCODE -ne 0){throw 'package failed'}}






