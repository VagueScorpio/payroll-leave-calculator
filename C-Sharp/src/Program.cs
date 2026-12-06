// Decimal Time Calculator - C# edition (Windows, WinForms)
// Version: 1.10
// File: src/Program.cs
//
// The starting point. Turns on visual styles, then opens the window.
//
// Culture note: the maths engine always parses and formats with the invariant
// culture, so a machine set to a comma decimal separator still reads "4.6" as
// four hours and six tenths. Only the clock times in the status line follow the
// machine's own settings, which is what a person would expect.

using System;
using System.Windows.Forms;

namespace DecimalTimeCalculator
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // An unexpected error should say so plainly rather than vanish.
            Application.ThreadException += (sender, e) => ReportCrash(e.Exception);
            AppDomain.CurrentDomain.UnhandledException +=
                (sender, e) => ReportCrash(e.ExceptionObject as Exception);

            Application.Run(new MainForm());
        }

        private static void ReportCrash(Exception error)
        {
            string message = error == null ? "An unknown error occurred." : error.Message;

            MessageBox.Show(
                "Something went wrong:\n\n" + message
                + "\n\nYour work is still in the window. Use File then Save Now to keep it.",
                AppInfo.AppName,
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
