param(
    [Parameter(Mandatory = $true)]
    [string]$VsixPath,

    [string]$ExpectedInformationalVersion
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [System.IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $VsixPath).Path)
try {
    $entries = @{}
    foreach ($entry in $archive.Entries) {
        $entries[$entry.FullName.Replace('\', '/')] = $entry
    }

    $required = @(
        'NetVsMcp.Vsix.dll',
        'NetVsMcp.Vsix.pkgdef',
        'NetVsMcp.Contracts.dll',
        'NetVsMcp.Broker.Core.dll',
        'NetVsMcp.Broker.Services.dll',
        'NetVsMcp.Broker.Analytics.dll',
        'EmbedIO.dll',
        'ModelContextProtocol.dll',
        'ModelContextProtocol.Core.dll',
        'System.Net.ServerSentEvents.dll',
        'System.Text.Json.dll',
        'System.Text.Encodings.Web.dll',
        'System.IO.Pipelines.dll',
        'Microsoft.Bcl.AsyncInterfaces.dll',
        'System.Memory.dll',
        'System.Buffers.dll',
        'System.Threading.Tasks.Extensions.dll',
        'System.Runtime.CompilerServices.Unsafe.dll',
        'System.Numerics.Vectors.dll',
        'MessagePack.dll',
        'MessagePack.Annotations.dll',

        'Microsoft.Data.Sqlite.dll',
        'e_sqlite3.dll',
        'BestPractices/manage-visual-studio.md'
    )
    # UI translations for every Visual Studio display language.
    foreach ($culture in 'cs', 'de', 'es', 'fr', 'it', 'ja', 'ko', 'pl', 'pt-BR', 'ru', 'tr', 'zh-Hans', 'zh-Hant') {
        $required += "$culture/NetVsMcp.Vsix.resources.dll"
    }
    foreach ($culture in 'cs-CZ', 'de-DE', 'es-ES', 'fr-FR', 'it-IT', 'ja-JP', 'ko-KR', 'pl-PL', 'pt-BR', 'ru-RU', 'tr-TR', 'zh-CN', 'zh-TW') {
        $required += "$culture/Extension.vsixlangpack"
    }
    foreach ($path in $required) {
        if (-not $entries.ContainsKey($path) -or $entries[$path].Length -eq 0) {
            throw "VSIX is missing required extension-hosted runtime asset: $path"
        }
    }

    foreach ($path in $entries.Keys) {
        if ($path -like 'Broker/*' -or $path -match '(^|/)(NetVsMcp\.Broker\.(exe|dll|deps\.json|runtimeconfig\.json)|\.netvsmcp-vsix-bundled-broker)$') {
            throw "VSIX contains a retired standalone broker payload: $path"
        }
    }

    if ($ExpectedInformationalVersion) {
        # Inspect the shipped extension binary, not a separate build output or legacy broker.
        $temporary = Join-Path ([IO.Path]::GetTempPath()) ('NetVsMcp-Package-' + [guid]::NewGuid().ToString('N') + '.dll')
        try {
            [System.IO.Compression.ZipFileExtensions]::ExtractToFile($entries['NetVsMcp.Vsix.dll'], $temporary)
            $actual = [Diagnostics.FileVersionInfo]::GetVersionInfo($temporary).ProductVersion
            if ($actual -ne $ExpectedInformationalVersion -and -not $actual.StartsWith($ExpectedInformationalVersion + '+', [StringComparison]::Ordinal)) {
                throw "Shipped extension version '$actual' does not match '$ExpectedInformationalVersion'."
            }
            Write-Host "Verified shipped extension version: $actual"
        }
        finally {
            if (Test-Path -LiteralPath $temporary) { Remove-Item -LiteralPath $temporary }
        }
    }
    Write-Host "Verified extension-only VSIX package: $VsixPath"
}
finally { $archive.Dispose() }
