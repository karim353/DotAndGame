$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
dotnet build "$root/DotAndGame.sln" -c Release
if($LASTEXITCODE){throw "Ошибка сборки ($LASTEXITCODE)"}
