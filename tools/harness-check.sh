#!/bin/sh
# Compiles the capture harness's C# without its XAML.
#
# The harness cannot be built in this sandbox: its App.xaml makes the XAML compiler run, and that compiler crashes on Linux
# before any C# is looked at. So a broken sheet gets found by the runner instead of here, which is how a bad sheet cost a
# run. This builds Harness.cs on its own, in a scratch project with no XAML items, against the same three projects the
# harness references - so every signature a sheet uses is checked here, and only the XAML step is missing.
#
# It is not a substitute for the runner: nothing is drawn and no sheet is rendered. It answers one question, does the
# harness's C# compile.
set -eu

# The dotnet this sandbox installs lives under the home directory, not on the default PATH.
if [ -d "$HOME/.dotnet" ]; then
    PATH="$HOME/.dotnet:$PATH"
    export PATH
fi

root=$(cd "$(dirname "$0")/.." && pwd)
work=${TMPDIR:-/tmp}/cadence-harness-check
rm -rf "$work"
mkdir -p "$work"
cp "$root/Cadence.UI.CaptureHarness/Harness.cs" "$work/"

cat > "$work/hc.csproj" <<PROJECT
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0-windows10.0.19041.0</TargetFramework>
    <TargetPlatformMinVersion>10.0.17763.0</TargetPlatformMinVersion>
    <OutputType>Library</OutputType>
    <UseWinUI>true</UseWinUI>
    <EnableDefaultXamlItems>false</EnableDefaultXamlItems>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <LangVersion>latest</LangVersion>
    <EnableMsixTooling>false</EnableMsixTooling>
    <AppxGeneratePriEnabled>false</AppxGeneratePriEnabled>
    <WindowsPackageType>None</WindowsPackageType>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.WindowsAppSDK" Version="2.7.2" />
    <PackageReference Include="Microsoft.Windows.SDK.BuildTools" Version="10.0.28000.3231" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="$root/Cadence.UI/Cadence.UI.csproj" />
    <ProjectReference Include="$root/Cadence.Capture/Cadence.Capture.csproj" />
    <ProjectReference Include="$root/Cadence.DesignSystem/Cadence.DesignSystem.csproj" />
  </ItemGroup>
</Project>
PROJECT

cd "$work"
dotnet build hc.csproj -c Release -v q --nologo \
  -p:EnableWindowsTargeting=true -p:AppxGeneratePriEnabled=false -p:EnableMsixTooling=false
