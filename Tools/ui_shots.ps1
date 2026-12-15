# Visual validation pass: runs the CriticalUX PlayMode tests with screenshots of every screen saved to <logs>\shots
# (9x16 and 9x21). Review the PNGs, then fix; the layout audit in the same run fails on overlaps, clipping, small targets.
# The project is the checkout this script lives in; logs go to $env:BU_LOGS when set, else E:\Unity\logs. Runner: Tools\unity_run.ps1.
. "$PSScriptRoot\unity_run.ps1"
$logs = Get-UnityLogsDir
$env:BU_SHOTS = "$logs\shots"
New-Item -ItemType Directory -Force $env:BU_SHOTS | Out-Null
Remove-Item "$logs\shots\*" -ErrorAction SilentlyContinue
Remove-Item "$logs\Shots.xml" -ErrorAction SilentlyContinue
Invoke-UnityRun -Name "Shots" -UnityArgs @('-runTests', '-testPlatform', 'PlayMode', '-testCategory', 'CriticalUX') -ResultsXml "$logs\Shots.xml" -TimeoutSec 1500
(Get-ChildItem "$logs\shots" -ErrorAction SilentlyContinue | Measure-Object).Count.ToString() + " screenshots"
