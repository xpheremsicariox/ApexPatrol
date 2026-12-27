[CmdletBinding()]
param(
    [string]$Gta5Dir = $env:GTA5_DIR,
    [string]$CommonPath = $env:CommonPath
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    $zip = Join-Path $root 'ApexPatrol-0.1.0-dev.zip'
    $hashFile = "$zip.sha256"
    # Never leave a stale ZIP that could be mistaken for the current successful build.
    foreach ($old in @($zip, $hashFile)) {
        if (Test-Path -LiteralPath $old) { Remove-Item -LiteralPath $old -Force }
    }
    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
        throw 'Install the .NET SDK and the .NET Framework 4.8 Developer Pack on Windows.'
    }
    if ([string]::IsNullOrWhiteSpace($CommonPath)) {
        $localCommon = Join-Path $root 'libs\ApexCommon.dll'
        if (Test-Path -LiteralPath $localCommon) { $CommonPath = $localCommon }
        elseif ($Gta5Dir) { $CommonPath = Join-Path $Gta5Dir 'ApexCommon.dll' }
    }
    function Resolve-Reference([string]$path, [string]$name) {
        if ([string]::IsNullOrWhiteSpace($path) -or -not (Test-Path -LiteralPath $path -PathType Leaf)) {
            throw "Missing $name.dll. Use an installed, authorized reference outside the repository."
        }
        $full = (Resolve-Path -LiteralPath $path).Path
        $identity = [Reflection.AssemblyName]::GetAssemblyName($full)
        if ($identity.Name -ne $name) { throw "Unexpected assembly identity: $($identity.FullName)" }
        Write-Host "$name assembly version: $($identity.Version)"
        Write-Host "$name file version: $([Diagnostics.FileVersionInfo]::GetVersionInfo($full).FileVersion)"
        return $full
    }
    $CommonPath = Resolve-Reference $CommonPath 'ApexCommon'
    $commonVersionText = [Diagnostics.FileVersionInfo]::GetVersionInfo($CommonPath).FileVersion
    $commonVersion = $null
    if (-not [Version]::TryParse($commonVersionText, [ref]$commonVersion) -or $commonVersion -lt [Version]'1.6.0.0') {
        throw 'ApexCommon file version 1.6.0.0 or newer (e.g. 1.6.1.0) is required (assembly identity remains 1.3.0.0).'
    }
    $requiredConfig = @(
        'Config/ApexPatrol.ini',
        'Config/Peds/Civilian.json', 'Config/Peds/Police.json',
        'Config/Vehicles/Civilian.json', 'Config/Vehicles/Police.json',
        'Config/Vehicles/Plates.json', 'INSTALLME.md', 'assets/MenuBanner.png', 'LICENSE'
    )
    foreach ($file in $requiredConfig) {
        if (-not (Test-Path -LiteralPath $file -PathType Leaf)) { throw "Missing package input: $file" }
        if ($file -like '*.json') {
            $rows = @(Get-Content -LiteralPath $file -Raw | ConvertFrom-Json)
            if ($rows.Count -eq 0) { throw "Empty JSON catalog: $file" }
        }
    }

    & dotnet build ApexPatrol.csproj -c Release --no-incremental
    if ($LASTEXITCODE -ne 0) { throw "Compilation failed (exit $LASTEXITCODE). No ZIP generated." }

    $dll = Join-Path $root 'bin\Release\net48\ApexPatrol.dll'
    if (-not (Test-Path -LiteralPath $dll -PathType Leaf)) { throw 'Missing compiled ApexPatrol.dll' }
    if ([Reflection.AssemblyName]::GetAssemblyName($dll).Name -ne 'ApexPatrol') { throw 'Unexpected output assembly' }

    $stage = Join-Path $root 'package'
    if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
    $dest = Join-Path $stage 'Grand Theft Auto V\Plugins\LSPDFR'
    $config = Join-Path $dest 'ApexPatrol'
    New-Item -ItemType Directory -Force -Path $config | Out-Null
    Copy-Item -LiteralPath $dll -Destination (Join-Path $dest 'ApexPatrol.dll')
    Copy-Item -LiteralPath 'Config/ApexPatrol.ini' -Destination $config
    foreach ($folder in @('Peds','Vehicles')) {
        New-Item -ItemType Directory -Force -Path (Join-Path $config $folder) | Out-Null
    }
    foreach ($file in ($requiredConfig | Where-Object { $_ -like 'Config/*.json' })) {
        Copy-Item -LiteralPath $file -Destination (Join-Path $config $file.Substring(7))
    }
    New-Item -ItemType Directory -Force -Path (Join-Path $config 'Assets') | Out-Null
    Copy-Item -LiteralPath 'assets/MenuBanner.png' -Destination (Join-Path $config 'Assets')
    Copy-Item -LiteralPath 'INSTALLME.md' -Destination $stage
    Copy-Item -LiteralPath 'LICENSE' -Destination $stage

    $binaries = @(Get-ChildItem -LiteralPath $stage -Recurse -File | Where-Object { $_.Extension -in '.dll','.asi','.exe' })
    if ($binaries.Count -ne 1 -or $binaries[0].Name -ne 'ApexPatrol.dll') {
        throw 'Package must contain exactly one binary: ApexPatrol.dll.'
    }
    Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -Force
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [IO.Compression.ZipFile]::OpenRead($zip)
    try {
        $entries = @($archive.Entries | ForEach-Object { $_.FullName.Replace('\','/') })
        $prefix = 'Grand Theft Auto V/Plugins/LSPDFR/'
        $expected = @('INSTALLME.md', 'LICENSE', ($prefix + 'ApexPatrol.dll'), ($prefix + 'ApexPatrol/Assets/MenuBanner.png'))
        $expected += @($requiredConfig | Where-Object { $_ -like 'Config/*' } |
            ForEach-Object { $prefix + 'ApexPatrol/' + $_.Substring(7) })
        foreach ($entry in $expected) {
            if ($entries -notcontains $entry) { throw "ZIP missing $entry" }
        }
    } finally { $archive.Dispose() }
    $hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  ApexPatrol-0.1.0-dev.zip" | Set-Content -LiteralPath $hashFile -Encoding Ascii
    Write-Host "Tester package: $zip"
} catch {
    foreach ($old in @($zip, $hashFile)) {
        if (Test-Path -LiteralPath $old) { Remove-Item -LiteralPath $old -Force }
    }
    throw
} finally { Pop-Location }
