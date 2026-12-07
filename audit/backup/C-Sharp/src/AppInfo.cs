// Decimal Time Calculator - C# edition (Windows, WinForms)
// Version: 1.11
// File: src/AppInfo.cs
//
// One place for the version string and the product name. Every other file
// reads these, so a version bump only has to touch this file plus the
// project metadata and the build script.

namespace DecimalTimeCalculator
{
    internal static class AppInfo
    {
        public const string AppName = "Decimal Time Calculator";
        public const string AppVersion = "1.11";
        public const string Edition = "C# (WinForms)";

        public static string WindowTitle
        {
            get { return AppName + " v" + AppVersion; }
        }
    }
}
