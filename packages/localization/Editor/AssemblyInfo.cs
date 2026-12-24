using System.Runtime.CompilerServices;

// The edit-mode tests read the characters the Localization Character Collector gathers and the scripts the
// Localization Data Exporter builds, which stay internal so the editor keeps its public surface.
[assembly: InternalsVisibleTo("Mu3Library.Localization.Tests.Editor")]
