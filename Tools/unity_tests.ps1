param([string]$Platform = "PlayMode", [int]$TimeoutSec = 1200)
# Runs the Unity tests headless (PlayMode with graphics so screenshots work) and prints a short summary.
# The project is the checkout this script lives in (so it works from any worktree); logs go to $env:BU_LOGS when set, else E:\Unity\logs.
# The runner itself is Tools\unity_run.ps1 (shared with ui_shots.ps1).
. "$PSScriptRoot\unity_run.ps1"
$logs = Get-UnityLogsDir
Invoke-UnityRun -Name $Platform -UnityArgs @('-runTests', '-testPlatform', $Platform) -ResultsXml "$logs\$Platform.xml" -TimeoutSec $TimeoutSec -NoGraphics:($Platform -eq "EditMode")
