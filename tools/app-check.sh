#!/bin/sh
# Compiles the app's C# without its XAML.
#
# `dotnet build Cadence.App` cannot run here: its App.xaml makes the XAML compiler run, and that compiler crashes on Linux. That
# is why the local gate never compiled the shell, and why five errors in App.xaml.cs reached the runner while every suite was
# green. This is the harness-check's own trick applied to the shell: copy the app's sources into a scratch project with no XAML
# items, add a stub for the one member the XAML generator would have written, and build that.
#
# It is not a substitute for the runner: nothing is drawn and no XAML is generated. It answers one question, does the app's C#
# compile against the projects it references.
set -eu

if [ -d "$HOME/.dotnet" ]; then
    PATH="$HOME/.dotnet:$PATH"
    export PATH
fi

root=$(cd "$(dirname "$0")/.." && pwd)
work=${TMPDIR:-/tmp}/cadence-app-check
rm -rf "$work"
mkdir -p "$work"
cp "$root"/Cadence.App/*.cs "$work"/

# The XAML generator writes InitializeComponent into each partial class, and a field for every x:Name in the markup. With no
# XAML, both are written here instead, so the rest of each class compiles exactly as it does in the app. The names come from
# Cadence.App/MainWindow.xaml; a new x:Name there needs a line here, which is the one maintenance cost of this check.
cat > "$work/GeneratedStub.cs" <<STUB
using Microsoft.UI.Xaml.Controls;

namespace Cadence.App;

public partial class App
{
    private void InitializeComponent() { }
}

public sealed partial class MainWindow
{
    private void InitializeComponent() { }

    private TextBlock SubtitleText = new();
    private TextBlock StatusText = new();
    private TextBlock FooterText = new();
    private Button OpenFolderButton = new();
    private Button CopyDiagnosticsButton = new();
    private Button RefreshButton = new();
}
STUB

# Every project the app can reach, by glob rather than by a list kept here: a hand-kept list is how a gate stops seeing a project
# nobody remembered to add, which is the same failure as naming two projection assemblies by hand. The app's own project is left
# out because its XAML is the thing this check exists to avoid, and the test projects because they are not the app's tree.
references=$(cd "$root" && find . -maxdepth 2 -name '*.csproj' \
    -not -path './Cadence.App/*' \
    -not -path './Cadence.Tests/*' -not -path './Cadence.Contracts.Tests/*' \
    -not -path './Cadence.DesignSystem.Tests/*' -not -path './Cadence.UITests/*' \
    -not -path './Cadence.UI.CaptureHarness/*' -not -path './Cadence.Preview/*' \
    -not -path './Cadence.TempoCompare/*' \
  | sed "s|^\./|    <ProjectReference Include=\"$root/|; s|$|\" />|" | sort)

cat > "$work/ac.csproj" <<PROJECT
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0-windows10.0.19041.0</TargetFramework>
    <TargetPlatformMinVersion>10.0.17763.0</TargetPlatformMinVersion>
    <OutputType>Library</OutputType>
    <UseWinUI>true</UseWinUI>
    <EnableDefaultXamlItems>false</EnableDefaultXamlItems>
    <Nullable>enable</Nullable>
    <!-- The app's own csproj sets TreatWarningsAsErrors, which is what makes a nullable warning a build error on the runner.
         Without it here the gate compiled a null dereference in App.xaml.cs and the native shell job failed on it: the check
         that exists to catch the app's errors has to compile the app the way the runner does. -->
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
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
$references
  </ItemGroup>
</Project>
PROJECT

cd "$work"
dotnet build ac.csproj -c Release -v q --nologo \
  -p:EnableWindowsTargeting=true -p:AppxGeneratePriEnabled=false -p:EnableMsixTooling=false
