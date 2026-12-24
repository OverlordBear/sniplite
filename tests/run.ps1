param([switch]$Recording)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
Push-Location $root
try {
    & .\build.ps1 -TestBuild
    $dir=Join-Path $root ('artifacts\check-'+[guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $dir | Out-Null
    if($Recording){New-Item -ItemType File -Path (Join-Path $dir 'run-flow.test') | Out-Null}
    & .\dist\SnipLite\SnipLite.exe --check $dir | Out-Null
    $log=Get-Content -LiteralPath (Join-Path $dir 'check.txt') -Encoding UTF8
    $log
    if($log[-1] -ne 'PASS'){throw "Test failed in $dir"}
    if($Recording){Get-Content (Join-Path $dir 'drag.txt')}
}finally{Pop-Location}
