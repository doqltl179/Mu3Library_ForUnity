using System.Runtime.CompilerServices;

// The edit-mode tests read the scripts the InputSystem Data Exporter builds, which stay internal so the
// editor keeps its public surface.
[assembly: InternalsVisibleTo("Mu3Library.InputSystem.Tests.Editor")]
