using System.Reflection;
using System.Runtime.InteropServices;

// Shown in the exe's Properties > Details, Task Manager and SmartScreen prompts.
[assembly: AssemblyTitle("Cursors")]
[assembly: AssemblyDescription("One-click cursor packs for Windows")]
[assembly: AssemblyProduct("Cursors")]
[assembly: AssemblyCompany("Rohan")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Rohan. MIT License.")]
[assembly: AssemblyVersion("2.2.0.0")]
[assembly: AssemblyFileVersion("2.2.0.0")]
[assembly: AssemblyInformationalVersion("2.2.0")]
[assembly: ComVisible(false)]

// It's started from wherever it was downloaded to, so no file beside it may pass for a part of Windows.
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
