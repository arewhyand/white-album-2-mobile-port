# SPDX-License-Identifier: Apache-2.0
param([switch]$Restart, [string]$Logs, [string]$Workspace, [string]$Checklist, [int]$Port = 8768)

$ErrorActionPreference = 'Stop'
$checkout = Split-Path -Parent $PSScriptRoot
$output = if ($Workspace) { [IO.Path]::GetFullPath($Workspace) } else { Join-Path (Split-Path -Parent $checkout) 'Android QA' }
$statusPid = Join-Path $output 'dashboard.pid'
$dashboardUrl = "http://127.0.0.1:$Port/"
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
$launchArgs = @('tools/android_dashboard.py', '--workspace', ('"' + $output + '"'))
if ($Logs) { $launchArgs += @('--logs', ('"' + (Resolve-Path -LiteralPath $Logs).Path + '"')) }
if ($Checklist) { $launchArgs += @('--checklist', ('"' + (Resolve-Path -LiteralPath $Checklist).Path + '"')) }
$launchArgs += @('serve', '--port', $Port)
Start-Process -FilePath $dashboardPython -ArgumentList $launchArgs -WorkingDirectory $checkout -WindowStyle Hidden `
    -RedirectStandardOutput (Join-Path $output 'dashboard.log') -RedirectStandardError (Join-Path $output 'dashboard-errors.log')
Write-Output $dashboardUrl
