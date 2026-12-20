// Nothing here is used. This file exists so the project has something to compile.
//
// The project beside it is a restore target: its only job is to pull the Windows App SDK and the Windows SDK projection
// into the package cache so compile.sh can find the reference assemblies. The Windows workflow builds every project it
// finds, and a project with no source files fails there with "no inputs" - which is how this empty project broke a build
// once. One comment-only file costs nothing and makes the project buildable anywhere.
namespace Cadence.WinUICheck;

internal static class Placeholder
{
}
