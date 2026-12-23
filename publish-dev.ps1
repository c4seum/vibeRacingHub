# Builds the DEV Hub into .\publish, with the working copies of the overlays and dashboards next to this repository
# (see Directory.Build.props). Its settings are in %APPDATA%\vibeRacingHub-dev.
$ErrorActionPreference = 'Stop'
$tools = @('..\vibeRacingOverlays\app\tools', 'external\vibeRacingOverlays\tools') | ForEach-Object { Join-Path $PSScriptRoot $_ } | Where-Object { Test-Path (Join-Path $_ 'publish-app-dev.ps1') } | Select-Object -First 1
& (Join-Path $tools 'publish-app-dev.ps1') -Name vibeRacingHub -Root $PSScriptRoot -Project (Join-Path $PSScriptRoot 'src\vibeRacingHub')
