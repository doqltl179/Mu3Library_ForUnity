using System.Runtime.CompilerServices;

// The edit-mode tests drive the Observable drawers' target lookup, the Mu3Window drawer list
// lookup, the script the Resources path exporter builds, and the release tags the package updater
// looks for, which stay internal so the editor keeps its public surface.
[assembly: InternalsVisibleTo("Mu3Library.Tests.Editor")]
