# SPDX-License-Identifier: Apache-2.0
param([switch]$Restart, [string]$Logs)

$ErrorActionPreference = 'Stop'
$checkout = Split-Path -Parent $PSScriptRoot
$output = Join-Path (Split-Path -Parent $checkout) 'Android QA'
$statusPid = Join-Path $output 'dashboard.pid'
$dashboardUrl = 'http://127.0.0.1:8768/'
New-Item -ItemType Directory -Force -Path $output | Out-Null

if (Test-Path -LiteralPath $statusPid) {
    $serverId = [int](Get-Content -LiteralPath $statusPid -TotalCount 1)
    $server = Get-CimInstance Win32_Process -Filter "ProcessId=$serverId" -ErrorAction SilentlyContinue
    if ($server -and $server.CommandLine -match 'tools[\\/]android_dashboard\.py.*\bserve\b') {
        if (!$Restart) { Write-Output $dashboardUrl; exit }
        Stop-Process -Id $serverId
        Wait-Process -Id $serverId -Timeout 10 -ErrorAction SilentlyContinue
    }
}

$dashboardPython = (Get-Command python).Source
$launchArgs = @('tools/android_dashboard.py')
if ($Logs) { $launchArgs += @('--logs', ('"' + (Resolve-Path -LiteralPath $Logs).Path + '"')) }
$launchArgs += 'serve'
Start-Process -FilePath $dashboardPython -ArgumentList $launchArgs -WorkingDirectory $checkout -WindowStyle Hidden `
    -RedirectStandardOutput (Join-Path $output 'dashboard.log') -RedirectStandardError (Join-Path $output 'dashboard-errors.log')
Write-Output $dashboardUrl
