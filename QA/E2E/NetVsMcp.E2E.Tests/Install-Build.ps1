<#
.SYNOPSIS
Builds the extension and installs it in the test profile of Visual Studio, in place of the build that is there.
.EXAMPLE
.\Install-Build.ps1 Release
#>
param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Debug",

    # The profile, never the normal one. vs_launch_instance opens "Exp".
    [ValidatePattern("^Exp$|Qa")]
    [string]$RootSuffix = "NetVsMcpFaultsQa"
)

$ErrorActionPreference = "Stop"
$repository = Split-Path (Split-Path (Split-Path $PSScriptRoot))
$project = "$repository\src\NetVsMcp.Vsix\NetVsMcp.Vsix.csproj"
$output = "$repository\src\NetVsMcp.Vsix\bin\$Configuration\net472"
$vsix = "$repository\_live-test\builds\$Configuration\NetVsMcp.Vsix.vsix"

# The same lock a live run holds. Windows releases it when this script ends.
try {
    $lock = [IO.File]::Open("$([IO.Path]::GetTempPath())NetVsMcp.E2E.lock", "OpenOrCreate", "ReadWrite", "Read")
}
catch [IO.IOException] {
    throw "A live run is active. Install the build when it has ended."
}

try {
    dotnet build $project -c $Configuration -v q -nologo -p:DeployExtension=false

    if ($LASTEXITCODE -ne 0) {
        throw "The extension did not build."
    }

    # Only a Visual Studio of this profile keeps the old build in use. Its user decides, except for the kept test one.
    $open = Get-CimInstance Win32_Process -Filter "Name='devenv.exe'" |
        Where-Object { $_.CommandLine -match "(?i)/RootSuffix\s+`"?$RootSuffix(`"|\s|$)" }
    $record = "$repository\_live-test\e2e\kept-visual-studio.json"
    $kept = if (Test-Path $record) { Get-Content $record -Raw | ConvertFrom-Json }

    foreach ($instance in $open) {
        if ($instance.ProcessId -ne $kept.id) {
            throw "Visual Studio $($instance.ProcessId) uses the profile $RootSuffix. Close it and try again."
        }

        $process = Get-Process -Id $instance.ProcessId
        [void]$process.CloseMainWindow()

        if (-not $process.WaitForExit(60000)) {
            throw "The test Visual Studio $($instance.ProcessId) did not close."
        }
    }

    New-Item -ItemType Directory -Force (Split-Path $vsix) | Out-Null
    Copy-Item "$output\NetVsMcp.Vsix.vsix" $vsix

    $vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
    $studio = & $vswhere -latest -prerelease -format json | ConvertFrom-Json | Select-Object -First 1
    $ide = Split-Path $studio.productPath

    foreach ($action in "/u:NetVsMcp.Vsix", "`"$vsix`"") {
        $arguments = "/quiet /rootSuffix:$RootSuffix /instanceIds:$($studio.instanceId) $action"
        Start-Process "$ide\VSIXInstaller.exe" $arguments -Wait

        # It can return before it has finished.
        while (Get-Process VSIXInstaller -ErrorAction SilentlyContinue) {
            Start-Sleep 1
        }
    }

    Start-Process $studio.productPath "/RootSuffix $RootSuffix /updateConfiguration" -Wait

    $profiles = "$env:LOCALAPPDATA\Microsoft\VisualStudio\*_$($studio.instanceId)$RootSuffix\Extensions"
    $installed = @(Get-ChildItem $profiles -Recurse -Filter NetVsMcp.Vsix.dll)

    # The core DLL too: most tools are in it, and the tests compare only the first.
    foreach ($file in "NetVsMcp.Vsix.dll", "NetVsMcp.Broker.Core.dll") {
        if ($installed.Count -ne 1 -or
            (Get-FileHash "$($installed[0].DirectoryName)\$file").Hash -ne (Get-FileHash "$output\$file").Hash) {
            throw "The installed $file is not the one just built."
        }
    }

    "$Configuration $($installed[0].VersionInfo.ProductVersion) is installed in $RootSuffix."
}
finally {
    $lock.Dispose()
}
