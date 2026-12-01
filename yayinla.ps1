$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
dotnet publish src/Dukkan -c Release -o yayin
