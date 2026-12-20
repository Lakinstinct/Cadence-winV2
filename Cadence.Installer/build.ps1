# Builds the Cadence for Windows installer.
#
#   pwsh -File Cadence.Installer/build.ps1 -Version 1.0.0 -CoreExe core/.build/release/cadence.exe
#
# What it does, in order: publishes the shell self-contained (so the machine needs no .NET or Windows App SDK of its own),
# writes the bill of materials for both halves of the product, asks NSIS to build the installer, and writes the checksum
# beside it. It does not sign anything: signing takes a certificate this repository never holds, and the build says plainly
# whether the output is signed rather than implying it is.
param(
    [string]$Version = "1.0.0",
    [string]$CoreExe = "core/.build/release/cadence.exe",
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    [string]$CertificatePath = "",
    [string]$CertificatePassword = "",
    # Reuses the shell already published in build/installer/app, so a second version's installer can be built for the
    # upgrade exercise without publishing the whole self-contained app again.
    [switch]$SkipPublish
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$work = Join-Path $root "build/installer"
$app = Join-Path $work "app"
$output = Join-Path $work "Cadence-Setup-$Version.exe"

if ($SkipPublish) {
    Write-Host "== reusing the shell already published in $app"
    if (-not (Test-Path $app)) { throw "there is nothing published at $app, so -SkipPublish has nothing to reuse" }
} else {
    Write-Host "== publishing the shell ($Configuration, $Runtime)"
    if (Test-Path $app) { Remove-Item -Recurse -Force $app }
    New-Item -ItemType Directory -Force -Path $app | Out-Null
    # Platform is x64 explicitly: the shell is a WinUI project with a Platforms/x64 configuration, and publishing it without
    # that flag asks for a platform it does not have. The shell's own CI job passes the same two properties.
    dotnet publish (Join-Path $root "Cadence.App/Cadence.App.csproj") `
        -c $Configuration -p:Platform=x64 -r $Runtime --self-contained true -o $app
    if ($LASTEXITCODE -ne 0) { throw "the shell did not publish" }
}

# The core's binary is checked before anything else is done with the app folder: it is the one input this script cannot
# make for itself, and finding out late is what turned a wrong path into a confusing error about the core.
$core = Resolve-Path -Path (Join-Path $root $CoreExe) -ErrorAction SilentlyContinue
if (-not $core) { throw "the core is not built at $CoreExe; build it on Windows before the installer" }


# What a self-contained, unpackaged WinUI app needs beside its exe that dotnet publish does not always bring. The installed
# shell failed with STATUS_DLL_NOT_FOUND (0xC0000135) with every managed DLL, the Windows App SDK runtime and the XAML runtime
# present, and these five were the ones missing from the publish: the Visual C++ runtime the CLR links against, the Windows
# App SDK's internal framework DLL, and the D3D12 core the renderer asks for. Each is copied from a documented place, and the
# log says which place.
$nativeNeeds = @(
    @{ Name = "vcruntime140.dll"; Source = "vc"; Required = $true },
    @{ Name = "vcruntime140_1.dll"; Source = "vc"; Required = $true },
    @{ Name = "msvcp140.dll"; Source = "vc"; Required = $true },
    # Not required: the Windows App SDK package in the NuGet cache does not carry it, and nothing has shown that this app
    # loads it. Copied if it turns up; the run that proves the app starts is what decides whether it matters.
    @{ Name = "Microsoft.InternalFrameworkUdk.dll"; Source = "winappsdk"; Required = $false },
    @{ Name = "D3D12Core.dll"; Source = "winappsdk"; Required = $false }
)
$vcRedist = $null
$vswhere = Join-Path ${env:ProgramFiles(x86)} "Microsoft Visual Studio\Installer\vswhere.exe"
if (Test-Path $vswhere) {
    $vs = & $vswhere -latest -products * -property installationPath
    if ($vs) { $vcRedist = Join-Path $vs "VC\Redist\MSVC" }
}
$winAppSDK = Join-Path $env:USERPROFILE ".nuget\packages\microsoft.windowsappsdk"
$unresolved = @()
$nativeNotes = @()
Write-Host "== the native runtime beside the app"
foreach ($need in $nativeNeeds) {
    $target = Join-Path $app $need.Name
    if (Test-Path $target) {
        Write-Host "   $($need.Name): already in the publish"
        $nativeNotes += "$($need.Name): from the publish"
        continue
    }
    # The search roots and the loop variable are named apart from $root on purpose: $root is this repository, and a loop
    # that reassigns it leaves every path built after the loop pointing at a NuGet package. That is exactly what happened.
    $searchRoots = if ($need.Source -eq "vc") { @($vcRedist) } else { @($winAppSDK) }
    $candidate = $null
    foreach ($searchRoot in $searchRoots) {
        if (-not $searchRoot -or -not (Test-Path $searchRoot)) { continue }
        $candidate = Get-ChildItem -Path $searchRoot -Recurse -Filter $need.Name -ErrorAction SilentlyContinue |
            Where-Object { $_.FullName -match "x64" } | Select-Object -First 1
        if ($candidate) { break }
    }
    if ($candidate) {
        Copy-Item $candidate.FullName $target -Force
        Write-Host "   $($need.Name): copied from $($candidate.FullName)"
        $nativeNotes += "$($need.Name): copied from $($candidate.FullName)"
    } elseif ($need.Required) {
        Write-Host "   $($need.Name): not found under $($searchRoots -join ', ')"
        $unresolved += $need.Name
    } else {
        Write-Host "   $($need.Name): not found, and not required"
    }
}
if ($unresolved.Count -gt 0) {
    throw "the publish is missing $($unresolved -join ', ') and no source on this machine has them"
}

Write-Host "== the licence and the attribution travel with the product"
foreach ($name in @("LICENSE", "NOTICE")) {
    $from = Join-Path $root $name
    if (Test-Path $from) { Copy-Item $from (Join-Path $app $name) -Force }
}

Write-Host "== the bill of materials"
# Both halves: the shell's NuGet graph and the core's Swift packages, each from its own lock file, plus the toolchain
# versions that built them. Plain text, generated rather than written, so it cannot drift from what shipped.
$bom = Join-Path $work "bill-of-materials.txt"
"# Cadence $Version, built $(Get-Date -Format o)" | Out-File -FilePath $bom -Encoding utf8
"" | Out-File -FilePath $bom -Encoding utf8 -Append
"## The shell's packages" | Out-File -FilePath $bom -Encoding utf8 -Append
dotnet list (Join-Path $root "Cadence.App/Cadence.App.csproj") package --include-transitive |
    Out-File -FilePath $bom -Encoding utf8 -Append
"" | Out-File -FilePath $bom -Encoding utf8 -Append
"## The core's Swift packages" | Out-File -FilePath $bom -Encoding utf8 -Append
$resolved = Join-Path $root "core/Package.resolved"
if (Test-Path $resolved) { Get-Content $resolved | Out-File -FilePath $bom -Encoding utf8 -Append }
"" | Out-File -FilePath $bom -Encoding utf8 -Append
"## Toolchains" | Out-File -FilePath $bom -Encoding utf8 -Append
# The Swift version that matters is the one that built this core, so it travels beside the core's binary rather than being
# asked of whatever happens to be on this machine: the installer job has no Swift toolchain, and should not grow one for a
# version string. The core's CI job writes that file next to cadence.exe and keeps both as one artifact.
$swiftVersionFile = Join-Path (Split-Path -Parent $core.Path) "swift-version.txt"
if (Test-Path $swiftVersionFile) {
    Get-Content $swiftVersionFile | Out-File -FilePath $bom -Encoding utf8 -Append
} elseif (Get-Command swift -ErrorAction SilentlyContinue) {
    (swift --version 2>&1) | Out-File -FilePath $bom -Encoding utf8 -Append
} else {
    "swift: not recorded (no swift-version.txt beside the core, and no swift on this machine)" |
        Out-File -FilePath $bom -Encoding utf8 -Append
}
(dotnet --version 2>&1) | Out-File -FilePath $bom -Encoding utf8 -Append
"" | Out-File -FilePath $bom -Encoding utf8 -Append
"## The native runtime beside the app" | Out-File -FilePath $bom -Encoding utf8 -Append
$nativeNotes | Out-File -FilePath $bom -Encoding utf8 -Append
Copy-Item $bom (Join-Path $app "bill-of-materials.txt") -Force
Write-Host "== the bill of materials ends with the toolchains, and says so in the log:"
Get-Content $bom -Tail 6 | ForEach-Object { Write-Host "   $_" }

Write-Host "== NSIS"
# One path out of both lookups. Get-Command gives a CommandInfo whose executable is .Source, and Get-Item gives a FileInfo
# whose executable is .FullName; reading .Source off a FileInfo is $null, and "& $null" is what made this line fail while
# NSIS was installed and one step above had already proved it.
$makensis = $null
$makensisCommand = Get-Command makensis -ErrorAction SilentlyContinue | Select-Object -First 1
if ($makensisCommand) {
    $makensis = if ($makensisCommand.Source) { $makensisCommand.Source } else { $makensisCommand.Path }
}
if (-not $makensis) {
    $candidate = "C:\Program Files (x86)\NSIS\makensis.exe"
    if (Test-Path $candidate) { $makensis = $candidate }
}
if (-not $makensis) { throw "NSIS is not installed: no makensis on PATH and nothing at C:\Program Files (x86)\NSIS" }
Write-Host "   $makensis"
& $makensis `
    "/DAPP_VERSION=$Version" `
    "/DSOURCE_APP=$app" `
    "/DSOURCE_CORE=$($core.Path)" `
    "/DOUTPUT_FILE=$output" `
    (Join-Path $PSScriptRoot "cadence.nsi")
if ($LASTEXITCODE -ne 0) { throw "NSIS did not build the installer" }

if ($CertificatePath -ne "") {
    Write-Host "== signing"
    # A certificate path and password, never a key in the repository. signtool ships with the Windows SDK the runner has.
    & signtool sign /f $CertificatePath /p $CertificatePassword /fd SHA256 /tr http://timestamp.digicert.com /td SHA256 $output
    if ($LASTEXITCODE -ne 0) { throw "signing failed" }
    & signtool verify /pa $output
    if ($LASTEXITCODE -ne 0) { throw "the signature did not verify" }
}

$hash = Get-FileHash -Path $output -Algorithm SHA256
"$($hash.Hash.ToLower())  $(Split-Path -Leaf $output)" | Out-File -FilePath "$output.sha256" -Encoding ascii
Write-Host "== built $(Split-Path -Leaf $output)"
Write-Host "   sha256 $($hash.Hash.ToLower())"
Write-Host "   signed: $([bool]($CertificatePath -ne ''))"
Get-Item $output | Format-List Name, Length
