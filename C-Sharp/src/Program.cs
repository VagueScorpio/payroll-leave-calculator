// Decimal Time Calculator - C# edition (Windows, WinForms)
// Version: 1.12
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
            //
            // The two handlers are NOT the same situation and no longer tell the
            // user the same story. An exception caught by ThreadException
            // happened inside the message loop, which carries on afterwards, so
            // the window really is still there and the advice to use Save Now
            // can be followed. An UnhandledException did not: on .NET Framework
            // the process terminates as soon as the handler returns. Telling
            // that user their work is still in the window was advice they could
            // not take - they clicked OK and the window disappeared with the
            // work in it.
            Application.ThreadException += (sender, e) => ReportCrash(e.Exception, true);
            AppDomain.CurrentDomain.UnhandledException +=
                (sender, e) => ReportCrash(e.ExceptionObject as Exception, false);

            Application.Run(new MainForm());
        }

        /// <summary>
        /// Shows what went wrong. When <paramref name="recoverable"/> is false
        /// the process is about to end, so this tries to save the work first and
        /// then says honestly what happened.
        /// </summary>
        private static void ReportCrash(Exception error, bool recoverable)
        {
            string message = error == null ? "An unknown error occurred." : error.Message;
            string advice;

            if (recoverable)
            {
                advice = "Your work is still in the window. Use File then Save Now to keep it.";
            }
            else
            {
                // Last chance. Whatever this returns, the sentence after it is
                // true - which is the whole point of the change.
                string savedAs;
                bool saved = MainForm.TryEmergencySave(out savedAs);

                if (saved)
                {
                    advice = "The program has to close.\n\n"
                             + "Your work was saved first, to:\n" + savedAs + "\n\n"
                             + "Open the program again and use File then Import History to "
                             + "bring it back.";
                }
                else
                {
                    advice = "The program has to close, and your work could not be saved.";
                }
            }

            // The message box itself is wrapped: a crash handler that throws
            // replaces a clear error with an obscure one, and on the dying path
            // there is nothing left to catch it.
            try
            {
                MessageBox.Show(
                    "Something went wrong:\n\n" + message + "\n\n" + advice,
                    AppInfo.AppName,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch (Exception)
            {
                // Nothing further can be done or said.
            }
        }
    }
}
