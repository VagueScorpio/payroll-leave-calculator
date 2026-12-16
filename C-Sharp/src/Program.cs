// Decimal Time Calculator - C# edition (Windows, WinForms)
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
            // Before anything that could make a window.
            Theme.TakeOverScaling();

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Said explicitly rather than left at Automatic. On Automatic,
            // whether ThreadException fires at all is decided by configuration
            // this program does not own - a jitDebugging setting in a config
            // file beside it, or a machine-wide one. The handler below is how
            // the user is told their work is still there and how the dying path
            // gets its emergency save, so it should not be switchable from
            // outside.
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException, true);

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

        // How many recoverable errors are reported before the program stops
        // reporting them and offers to close instead.
        //
        // A fault that repeats - one in a timer tick, or in a paint handler -
        // used to produce one modal dialog per occurrence with no limit and no
        // way out: 31 dialogs in 8 seconds, measured. The message loop carries
        // on after each one, so the fault fires again, and the user is left
        // clicking OK at a machine that will not stop asking. The third time is
        // enough to establish that it is not going to stop on its own.
        private const int MaxRecoverableReports = 3;

        private static int _recoverableReports;
        private static bool _stopReporting;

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
                if (_stopReporting) return;

                _recoverableReports++;
                if (_recoverableReports >= MaxRecoverableReports)
                {
                    _stopReporting = true;
                    OfferToClose(message);
                    return;
                }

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

        /// <summary>
        /// Said once, when the same kind of error keeps coming back. The user
        /// is offered a way out instead of another identical dialog, and is
        /// told plainly that nothing more will be reported if they stay.
        /// </summary>
        private static void OfferToClose(string message)
        {
            try
            {
                DialogResult answer = MessageBox.Show(
                    "Something keeps going wrong:\n\n" + message + "\n\n"
                    + "This has happened several times, so it is unlikely to stop on its own. "
                    + "Close the program?\n\n"
                    + "Yes closes it, saving your work first if it can. "
                    + "No keeps the window open so you can use File then Save Now, "
                    + "but no further errors will be reported.",
                    AppInfo.AppName,
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Error,
                    MessageBoxDefaultButton.Button1);

                if (answer != DialogResult.Yes) return;
            }
            catch (Exception)
            {
                // No dialog was possible. Closing is still the right answer.
            }

            try
            {
                string savedAs;
                MainForm.TryEmergencySave(out savedAs);
            }
            catch (Exception) { }

            Application.Exit();
        }
    }
}
