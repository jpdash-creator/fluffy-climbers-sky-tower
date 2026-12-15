# The one Unity headless runner of the repo (audit TOOL-10). Dot-source it, then call Invoke-UnityRun.
# Generic piece: no game names inside. Hooks: the editor path ($env:UNITY_EXE), the logs folder ($env:BU_LOGS), the project root (the checkout
# this script lives in, so it works from any worktree) and the extra Unity arguments of the caller (test platform, category, executeMethod ...).
#
#   . "$PSScriptRoot\unity_run.ps1"
#   Invoke-UnityRun -Name PlayMode -UnityArgs @('-runTests','-testPlatform','PlayMode') -ResultsXml "$logs\PlayMode.xml" -TimeoutSec 1200
#
# Prints "exit <code>" (or TIMEOUT after killing the editor), the first compile errors of the log, the test-run line and the failures
# (Tools/unity_failures.py) when a results XML is given.

$script:UnityRoot = Split-Path $PSScriptRoot -Parent

function Get-UnityLogsDir {
    $logs = if ($env:BU_LOGS) { $env:BU_LOGS } else { "E:\Unity\logs" }
    New-Item -ItemType Directory -Force $logs | Out-Null
    return $logs
}

function Get-UnityExe {
    if ($env:UNITY_EXE) { return $env:UNITY_EXE }
    return "E:\Unity\Hub\Editor\6000.3.26f1\Editor\Unity.exe"
}

function Invoke-UnityRun {
    param(
        [Parameter(Mandatory)][string]$Name,          # log file name (<logs>\<Name>.log)
        [Parameter(Mandatory)][string[]]$UnityArgs,   # everything after -batchmode -projectPath <root>
        [string]$ResultsXml = "",                     # when set: -testResults <xml>, summary and failures are printed
        [int]$TimeoutSec = 1200,
        [switch]$NoGraphics
    )
    $logs = Get-UnityLogsDir
    $log = "$logs\$Name.log"
    $args2 = @('-batchmode', '-projectPath', $script:UnityRoot) + $UnityArgs
    if ($ResultsXml) { $args2 += @('-testResults', $ResultsXml) }
    $args2 += @('-logFile', $log)
    if ($NoGraphics) { $args2 += '-nographics' }
    $p = Start-Process -FilePath (Get-UnityExe) -ArgumentList $args2 -PassThru
    if (-not $p.WaitForExit($TimeoutSec * 1000)) { $p.Kill(); "TIMEOUT" } else { "exit " + $p.ExitCode }
    Select-String -Path $log -Pattern 'error CS' | Select-Object -First 10 | ForEach-Object { $_.Line }
    if ($ResultsXml) {
        Select-String -Path $ResultsXml -Pattern '<test-run ' | ForEach-Object { $_.Line.Substring(0, [Math]::Min(190, $_.Line.Length)) }
        python "$script:UnityRoot\Tools\unity_failures.py" $ResultsXml
    }
}
