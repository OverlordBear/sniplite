# Build dependencies are downloaded only when absent. Verify before loading.
param([switch]$NoInstaller)
$ErrorActionPreference='Stop'
$root=Join-Path $PSScriptRoot 'tools'
New-Item -ItemType Directory -Force -Path $root | Out-Null
function Get-SnipArchive([string]$url,[string]$file){
    if(!(Test-Path -LiteralPath $file)){
        & curl.exe -fLsS --retry 3 --connect-timeout 20 --max-time 1200 -o "$file.part" $url
        if($LASTEXITCODE){throw "Download failed for $url"}
        Move-Item -LiteralPath "$file.part" -Destination $file
    }
}
$dll=Join-Path $root 'build\x64\ScreenRecorderLib.dll'
if(!(Test-Path -LiteralPath $dll) -or !(Test-Path -LiteralPath (Join-Path $root 'LICENSE'))){
    $pkg=Join-Path $root 'ScreenRecorderLib.7.0.1.zip'
    Get-SnipArchive 'https://api.nuget.org/v3-flatcontainer/screenrecorderlib/7.0.1/screenrecorderlib.7.0.1.nupkg' $pkg
    $sha=[System.Security.Cryptography.SHA512]::Create()
    try{$actual=[Convert]::ToBase64String($sha.ComputeHash([IO.File]::ReadAllBytes($pkg)))}finally{$sha.Dispose()}
    if($actual -cne 'AitMcbf+JdIIt9Z8j+yLKwnJB1TxbPoLTSxSe4NgUjmyWFzRtl4K4GajVpL4qFbFC22m9364pjal+x0HEy0pGA=='){throw 'Package SHA512 mismatch'}
    & tar.exe -xf $pkg -C $root build/x64/ScreenRecorderLib.dll LICENSE
    if($LASTEXITCODE){throw 'Could not extract ScreenRecorderLib'}
}
if((Get-FileHash $dll).Hash -ne '6DFA784166A1DAD4E83E74D278E7CFEB92E3CC514170A5508E7209A0769BCFD2'){throw 'Unexpected ScreenRecorderLib binary'}
if(!$NoInstaller){
    $archive=Join-Path $root 'nsis.zip'
    Get-SnipArchive 'https://downloads.sourceforge.net/project/nsis/NSIS%203/3.11/nsis-3.11.zip' $archive
    if((Get-FileHash $archive).Hash -ne 'C7D27F780DDB6CFFB4730138CD1591E841F4B7EDB155856901CDF5F214394FA1'){throw 'NSIS SHA256 mismatch'}
    if(!(Test-Path -LiteralPath (Join-Path $root 'nsis-3.11\makensis.exe'))){
        Expand-Archive -LiteralPath $archive -DestinationPath $root -Force
    }
}
$tc='llvm-mingw-20261215-ucrt-x86_64'
$compiler=Join-Path $root "$tc\bin\clang++.exe"
if(!(Test-Path -LiteralPath $compiler)){
    $pkg=Join-Path $root "$tc.zip"
    Get-SnipArchive "https://github.com/mstorsjo/llvm-mingw/releases/download/20261215/$tc.zip" $pkg
    if((Get-FileHash $pkg).Hash -ne '3a8a99a53ba23f48e8f9c41214e3170a97aeb1b0b7d9dd2eb4e2c514669a2797'){throw 'LLVM-MinGW SHA256 mismatch'}
    & tar.exe -xf $pkg -C $root
    if($LASTEXITCODE){throw 'Could not extract LLVM-MinGW'}
}
