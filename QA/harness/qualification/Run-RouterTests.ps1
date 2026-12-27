#requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$VsixPath,
    [ValidateSet('Performance','Reliability','HandoffClose','Soak')][string]$Mode='Reliability',
    [ValidateRange(1,5)][int]$Instances=5,
    [ValidateRange(1,32)][int]$Readers=6,
    [ValidateRange(1,86400)][int]$DurationSeconds=300,
    [ValidateRange(0,600)][int]$WarmupSeconds=30,
    [ValidateRange(1,120)][int]$RequestTimeoutSeconds=3,
    [ValidateRange(1,1000)][int]$Handoffs=80,
    [ValidateRange(1,100)][int]$Cycles=1,
    [ValidateRange(1,1440)][int]$TimeoutMinutes=30,
    [uri]$Endpoint,
    # Debug qualifies the contributor build in its own VS hive; it does not replace the Release run.
    [ValidateSet('Release','Debug')][string]$Channel='Release',
    [string]$RootSuffix='Exp',
    [switch]$CaptureDumps,
    [switch]$Execute,
    [switch]$ValidateOnly
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$repo=Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))
$quietGate=Join-Path $repo '_live-test/qualification/source-verification.pause'
if (Test-Path -LiteralPath $quietGate) {
    Write-Host 'Waiting for the local source verification quiet window before building or starting another campaign.'
    while (Test-Path -LiteralPath $quietGate) { Start-Sleep -Seconds 1 }
}
$project=Join-Path $repo 'QA/harness/drivers/NetVsMcp.Router.Qa/NetVsMcp.Router.Qa.csproj'
$driver=Join-Path $repo 'QA/harness/drivers/NetVsMcp.Router.Qa/bin/Release/net10.0-windows/NetVsMcp.Router.Qa.dll'
& dotnet build $project -c Release -m:1 /p:UseSharedCompilation=false /nodeReuse:false --verbosity quiet | Write-Host
if ($LASTEXITCODE) { throw 'QA driver build failed.' }
& dotnet $driver --self-test | Write-Host
if ($LASTEXITCODE) { throw 'QA driver self-tests failed.' }
if ($ValidateOnly) { Write-Host 'Validated only; no live calls, VS starts, installs or handoffs.'; return }
$channelArguments=@{VsixPath=$VsixPath;Channel=$Channel;RootSuffix=$RootSuffix}; if ($Endpoint) {$channelArguments.Endpoint=$Endpoint}
$run=& (Join-Path $PSScriptRoot 'Prepare-Run.ps1') @channelArguments
$options=Get-Content (Join-Path $run 'options.json') -Raw | ConvertFrom-Json -AsHashtable
$sourceFiles=@(Get-ChildItem (Split-Path -Parent $project) -File | Where-Object Extension -in '.cs','.csproj')+@(Get-Item (Join-Path $PSScriptRoot 'ProcessJob.cs'),(Join-Path $PSScriptRoot 'Run-RouterTests.ps1'))
$sourceText=($sourceFiles | Sort-Object FullName | ForEach-Object {Get-Content -LiteralPath $_.FullName -Raw}) -join "`n"
$options.DriverSha256=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($sourceText)))
$options.DriverBinarySha256=(Get-FileHash -LiteralPath $driver).Hash
$options.Mode=$Mode; $options.InstanceCount=$Instances; $options.ReaderCount=$Readers
$options.DurationSeconds=$DurationSeconds; $options.WarmupSeconds=$WarmupSeconds; $options.HandoffCount=$Handoffs
$options.RequestTimeoutSeconds=$RequestTimeoutSeconds
$options.CaptureDumps=[bool]$CaptureDumps; $options.RequestDelayMs=$(if ($Mode -eq 'Performance') {0} else {40})
$options | ConvertTo-Json | Set-Content (Join-Path $run 'options.json')
if (-not $Execute) { Write-Host 'Preparation only. Add -Execute to run the campaign.'; return }
if ($Mode -in @('Performance','Soak') -and ($DurationSeconds+$WarmupSeconds+300) -gt ($TimeoutMinutes*60)) { throw 'TimeoutMinutes is too short for the requested measurement and cleanup.' }
if (-not ('NetVsMcp.Regression.ProcessJob' -as [type])) { Add-Type -Path (Join-Path $PSScriptRoot 'ProcessJob.cs') }
for ($cycle=1;$cycle -le $Cycles;$cycle++) {
    $directory=Join-Path $run ('cycle-'+$cycle.ToString('D3')); $null=New-Item -ItemType Directory $directory
    $options.OutputDirectory=$directory
    $config=Join-Path $directory 'options.json'; $options | ConvertTo-Json | Set-Content $config
    $job=$null; $exitCode=$null; $remaining=@()
    try {
        $job=[NetVsMcp.Regression.ProcessJob]::Start((Get-Command dotnet).Source,@($driver,$config),$repo,(Join-Path $directory 'worker.log'))
        $deadline=[DateTime]::UtcNow.AddMinutes($TimeoutMinutes)
        while (-not $job.Wait(500)) { if ([DateTime]::UtcNow -gt $deadline) { throw 'Campaign exceeded its time budget.' } }
        $exitCode=$job.ExitCode
    } finally {
        if ($job) { $remaining=@($job.ActiveProcessIds()); if ($remaining.Count) {$job.Terminate()}; $job.Dispose() }
        @{exitCode=$exitCode;terminatedOwnedDescendants=$remaining} | ConvertTo-Json | Set-Content (Join-Path $directory 'supervisor.json')
    }
    if ($exitCode -ne 0) { throw "QA cycle failed: $directory" }
    $result=Get-Content (Join-Path $directory 'results.json') -Raw | ConvertFrom-Json
    if ($result.failure -or -not $result.cleanupComplete -or $result.unexpectedErrors -or $result.mismatches) { throw "QA cycle did not pass: $directory" }
    Write-Host "Passed cycle $cycle of ${Cycles}: $directory"
}
Write-Host "Campaign results: $run"
