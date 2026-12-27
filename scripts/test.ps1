$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
dotnet test "$root/DotAndGame.Tests" -c Release --logger "trx;LogFileName=results.trx"
if($LASTEXITCODE){throw "Ошибка тестов ($LASTEXITCODE)"}
