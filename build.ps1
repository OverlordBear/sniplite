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
$cc='tools\llvm-mingw-20261215-ucrt-x86_64\bin\clang++.exe'
$native=@('-std=c++17','-municode','-mwindows','-Os','-static','-s','-Wall','-Wextra','-Werror')
& $cc @native -o "$bin\SnipLite.Agent.exe" src\Native\Agent.cpp -luser32 -ladvapi32
if($LASTEXITCODE){throw 'Shortcut host compilation failed'}
& $cc @native -o dist\SnipLite.Service.exe src\Native\Service.cpp -lwtsapi32 -luserenv -ladvapi32
if($LASTEXITCODE){throw 'Service compilation failed'}
if(Test-Path "$bin\SnipLite.Keys.exe"){Remove-Item -LiteralPath "$bin\SnipLite.Keys.exe"}
$code=@('src\App.cs','src\Interface\*.cs','src\Capture\*.cs','src\Recording\*.cs','src\Shared\*.cs','src\Shell\Alerts.cs','src\Shell\CaptureLink.cs')
if($TestBuild){$code+=@('/define:DIAGNOSTICS','tests\Check.cs','tests\CaptureChecks.cs')}
& "$fw\csc.exe" @common /out:dist\SnipLite\SnipLite.exe @args2 @code

if($LASTEXITCODE -ne 0){throw 'compile failed'}
if($SkipSetup -or $TestBuild){return}
& .\tools\nsis-3.11\makensis.exe /V2 setup.nsi
if($LASTEXITCODE){throw 'Standard installer failed'}
& .\tools\nsis-3.11\makensis.exe /V2 /DSYSTEM_INSTALL setup.nsi
if($LASTEXITCODE){throw 'Service installer failed'}
& .\tools\nsis-3.11\makensis.exe /V2 choose.nsi
if($LASTEXITCODE){throw 'Installer mode selector failed'}






