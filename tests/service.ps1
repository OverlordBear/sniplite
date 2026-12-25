# Read-only smoke test after installing the system edition and enabling shortcuts.
$ErrorActionPreference='Stop'
$svc=Get-CimInstance Win32_Service -Filter "Name='SnipLite'"
if(!$svc -or $svc.State -ne 'Running' -or $svc.StartMode -ne 'Auto'){
    throw 'SnipLite is not running as an automatic service.'
}
if($svc.DisplayName -ne 'SnipLite 轻截'){throw 'Service display name was not updated'}
$dir=Join-Path $env:ProgramFiles 'SnipLite'
if($svc.PathName -ne ('"'+$dir+'\SnipLite.Service.exe"')){throw 'Unexpected service path'}
$sid=(Get-Process -Id $PID).SessionId
$agent=Get-CimInstance Win32_Process -Filter "Name='SnipLite.Agent.exe' AND SessionId=$sid"
if(@($agent).Count -ne 1 -or $agent.ParentProcessId -ne $svc.ProcessId){
    throw 'Expected one service-managed shortcut agent in this session.'
}
if((Get-Process -Id $svc.ProcessId).SessionId -ne 0){throw 'Unexpected service session'}
$key=Get-Item 'Registry::HKEY_CLASSES_ROOT\sniplite-6f04454b\shell\open\command'
if($key.GetValue('') -ne ('"'+$dir+'\SnipLite.exe" --reveal "%1"')){throw 'Notification protocol is not registered.'}
if(!(Test-Path -LiteralPath (Join-Path $dir 'Uninstall.exe'))){throw 'Missing uninstaller'}
Get-Process -Id $svc.ProcessId,$agent.ProcessId | Select-Object Name,SessionId,Id,WorkingSet64,PrivateMemorySize64
'PASS'
