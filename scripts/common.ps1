$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$exe=Join-Path $root 'DotAndGame.App/bin/Release/net10.0-windows10.0.19041.0/win-x64/DotAndGame.App.exe'
if(!(Test-Path -LiteralPath $exe)){ & "$PSScriptRoot/build.ps1" }
function Start-ClubWindow([string]$options){
    $params=@{FilePath=$exe;WorkingDirectory=(Split-Path -Parent $exe);PassThru=$true}
    if($options -match "--verify"){$params.WindowStyle="Hidden"}
    if($options){$params.ArgumentList=$options}
    $process=Start-Process @params
    if($process.WaitForExit(800)){throw "Игра завершилась при запуске ($($process.ExitCode))"}
    return $process
}
