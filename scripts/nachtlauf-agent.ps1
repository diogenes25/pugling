<#
.SYNOPSIS
  Nightly run of the KI-Creator for each child: day summary, then the weakness exercise (B-1433, B-739).
.DESCRIPTION
  Meant for the Windows Task Scheduler (see docs/backlog/B-1433). Runs from the repo root, needs the API and Ollama running and the
  father's PIN in the agent's user secrets (or the environment variable Pugling__Pin). Exit code 3 of a verb means "nothing to do"
  and is not an error; only 1 and 2 are reported. Writes one log line per verb to scripts/nachtlauf-agent.log (do not commit it).
  The script never registers itself and never touches the database directly - the agent talks to the API.
.PARAMETER Children
  Child ids to serve, e.g. 1,2. Check them against the real database before scheduling.
.PARAMETER DryRun
  Passes --dry-run to every verb: nothing is written.
#>
param(
    [Parameter(Mandatory)] [int[]] $Children,
    [switch] $DryRun
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root
$log = Join-Path $PSScriptRoot 'nachtlauf-agent.log'
$failed = $false

foreach ($child in $Children) {
    foreach ($verb in @(@('summary'), @('create', '--mode', 'weakness'))) {
        $runArgs = @('run', '--project', 'backend/Pugling.Agent.Creator', '--') + $verb + @('--child', $child)
        if ($DryRun) { $runArgs += '--dry-run' }
        & dotnet @runArgs
        $code = $LASTEXITCODE
        $state = switch ($code) { 0 { 'ok' } 3 { 'nichts zu tun' } default { 'FEHLER' } }
        Add-Content -Path $log -Value ('{0:s} child={1} {2} exit={3} {4}' -f (Get-Date), $child, ($verb -join ' '), $code, $state)
        if ($code -notin 0, 3) { $failed = $true }
    }
}
if ($failed) { exit 1 }
