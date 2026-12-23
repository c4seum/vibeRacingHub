# Builds the installer and the portable zip in .\dist. The overlays and dashboards in it are always a release.
# Usage:  .\build-release.ps1 -Version 2026.52.1
param([Parameter(Mandatory = $true)][string]$Version)

$ErrorActionPreference = 'Stop'
$tools = Join-Path $PSScriptRoot 'external\vibeRacingOverlays\tools'
$overlays = & (Join-Path $tools 'release-of.ps1') (Join-Path $PSScriptRoot 'external\vibeRacingOverlays')
$dashboards = & (Join-Path $tools 'release-of.ps1') (Join-Path $PSScriptRoot 'external\vibeRacingDashboards')
Write-Host "vibeRacingHub $Version with overlays $overlays and dashboards $dashboards"
& (Join-Path $tools 'build-app.ps1') -Name vibeRacingHub -Version $Version -Root $PSScriptRoot `
    -Project (Join-Path $PSScriptRoot 'src\vibeRacingHub') -Icon (Join-Path $PSScriptRoot 'src\vibeRacingHub\Pictures\hub.ico') `
    -Readme (Join-Path $PSScriptRoot 'dist-readme.txt') -About 'Overlays and dashboards for iRacing' -Keeps 'Hub settings' `
    -Properties "HubVersion=$Version", "OverlaysVersion=$overlays", "DashboardsVersion=$dashboards"
