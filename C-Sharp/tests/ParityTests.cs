// Decimal Time Calculator - C# edition (Windows, WinForms)
// File: tests/ParityTests.cs
//
// Checks the C# engine against the values the reference HTML engine produced,
// then checks the file format on its own.
//
// There is no test framework here on purpose. A test runner would be a NuGet
// package, and this project keeps its dependencies at zero. A console program
// that prints failures and returns a non-zero exit code does the same job.
//
// Run it with:  dotnet run --project tests\ParityTests.csproj

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

namespace DecimalTimeCalculator.Tests
{
    internal static class ParityTests
    {
        private static int _checks;
        private static readonly List<string> _failures = new List<string>();

        // STAThread because the expression-box test creates a real WinForms
        // control, and WinForms needs a single-threaded apartment.
        [STAThread]
        private static int Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.WriteLine("Decimal Time Calculator - C# parity tests (v" + AppInfo.AppVersion + ")");
            Console.WriteLine();

            RunPlaceholderBoxCases();
            RunKeyboardReachCases();
            RunEngineCases();
            RunRoundingCases();
            RunFileFormatCases();
            RunHoursCases();
            RunImportCases();
            RunSettingsCases();
            RunColorCases();
            RunClockCases();
            WindowTests.Run(Check, Fail, Guard);

            Console.WriteLine();
            if (_failures.Count == 0)
            {
                Console.WriteLine("PASS - " + _checks + " checks, 0 failures.");
                return 0;
            }

            Console.WriteLine("FAIL - " + _checks + " checks, " + _failures.Count + " failures:");
            foreach (string failure in _failures)
            {
                Console.WriteLine("  " + failure);
            }
            return 1;
        }

        // ---- 0. The expression box itself ----

        /// <summary>
        /// The box that shows grey hint text when empty. A real control with a
        /// real window handle, because the behaviour under test only happens
        /// once the handle exists.
        /// </summary>
        private static void RunPlaceholderBoxCases()
        {
            using (Form host = new Form())
            {
                PlaceholderTextBox box = new PlaceholderTextBox
                {
                    PlaceholderText = "4.7 + 3.2 + 4.5",
                    NormalColor = Color.Black,
                    PlaceholderColor = Color.Gray
                };
                host.Controls.Add(box);

                // The host is SHOWN, off the side of the screen, not merely
                // created. A control cannot take focus unless it and every
                // parent are visible, and CreateControl leaves the form
                // invisible. With only CreateControl the box.Focus() call below
                // returned false and did nothing, so the assertion after it -
                // the guard against the 2026-10-05 placeholder defect coming
                // back - passed no matter what the control did. ShowInTaskbar
                // off and a far-off position keep it from flickering into view.
                host.StartPosition = FormStartPosition.Manual;
                host.Location = new Point(-30000, -30000);
                host.ShowInTaskbar = false;
                host.Show();
                box.CreateControl();

                int raised = 0;
                box.ValueChanged += delegate { raised++; };

                // Empty and unfocused, so the hint is on screen and Value is
                // empty even though Text is not.
                Check(box.Value == string.Empty, "an unfocused empty box should report no value");
                Check(raised == 0, "showing the hint must not look like the user typing");

                // Something sets a value without focusing first, which screen
                // readers and automation tools do. Until the 2026-10-05 audit
                // this was ignored: the total never updated, Value kept
                // reporting empty, and the next click cleared the text.
                box.Text = "4.6 + 3.7";
                Check(box.Value == "4.6 + 3.7",
                      "a value set without focus should be the box's value (got " + Show(box.Value) + ")");
                Check(raised == 1,
                      "a value set without focus should raise ValueChanged once (raised " + raised + ")");

                // And it must survive the box being focused afterwards. The
                // focus is asserted first: if it did not happen, the check
                // below is vacuous and must say so rather than pass.
                bool tookFocus = box.Focus() && box.Focused;
                Check(tookFocus,
                      "the box must actually take focus, or the next check proves nothing");
                Check(box.Value == "4.6 + 3.7",
                      "focusing the box must not wipe a value that was set externally");

                // Setting it to exactly the hint text is still treated as the hint.
                PlaceholderTextBox second = new PlaceholderTextBox
                {
                    PlaceholderText = "4.7 + 3.2 + 4.5",
                    NormalColor = Color.Black
                };
                host.Controls.Add(second);
                second.CreateControl();
                Check(second.Value == string.Empty, "a fresh box should report no value");

                // SetValueQuietly is how import replaces a note: it must not
                // look like the user typing.
                int quietRaised = 0;
                second.ValueChanged += delegate { quietRaised++; };
                second.SetValueQuietly("imported text");
                Check(second.Value == "imported text", "SetValueQuietly should set the value");
                Check(quietRaised == 0, "SetValueQuietly must not raise ValueChanged");
            }

            Console.WriteLine("Expression box behaviour: checked");
        }

        // ---- 0b. The two controls that are reachable without a mouse ----

        /// <summary>
        /// Raises a key press the way the framework does. OnKeyDown is
        /// protected, so there is no way in from here but reflection; it is the
        /// same method a real key press arrives at, so what it proves is real.
        /// </summary>
        private static void RaiseKeyDown(Control c, Keys key)
        {
            MethodInfo method = null;
            Type t = c.GetType();
            while (t != null && method == null)
            {
                method = t.GetMethod("OnKeyDown",
                    BindingFlags.Instance | BindingFlags.NonPublic,
                    null,
                    new Type[] { typeof(KeyEventArgs) },
                    null);
                t = t.BaseType;
            }
            if (method == null) throw new Exception("no OnKeyDown on " + c.GetType().Name);
            method.Invoke(c, new object[] { new KeyEventArgs(key) });
        }

        /// <summary>
        /// Clear history and the summary chips used to be mouse-only: a plain
        /// Label cannot take focus at all, and the chips opted out of the tab
        /// order. Both are now reachable and both activate on Enter and Space.
        ///
        /// The host form is SHOWN off-screen, not merely created, for the reason
        /// spelled out in RunPlaceholderBoxCases: Focus() returns false while any
        /// parent is invisible, and a check after a focus that never happened
        /// proves nothing at all.
        /// </summary>
        private static void RunKeyboardReachCases()
        {
            using (Form host = new Form())
            {
                host.StartPosition = FormStartPosition.Manual;
                host.Location = new Point(-30000, -30000);
                host.ShowInTaskbar = false;
                host.Show();

                // ---- Clear history, a LinkText ----

                LinkText link = new LinkText(
                    "Clear history", Color.Black, Color.Blue, host.Font);
                host.Controls.Add(link);
                link.CreateControl();

                Check(link.TabStop, "a LinkText should be in the tab order");
                Check(link.AccessibleRole == AccessibleRole.PushButton,
                      "a LinkText should report itself as a button");

                // CanSelect, not CanFocus, is the property Tab goes by, and it
                // is the one ControlStyles.Selectable governs. CanFocus only
                // asks whether the control is visible, enabled and has a
                // handle, so it is TRUE even for a plain Label and proves
                // nothing here - an earlier version of this test asserted the
                // opposite and failed, which is how that came to light.
                Check(link.CanSelect,
                      "a LinkText should be selectable, which is what Tab needs");

                bool linkFocused = link.Focus() && link.Focused;
                Check(linkFocused, "a LinkText must take focus");

                // The contrast that proves the line above is about this control
                // and not about the host: an ordinary Label in the same form is
                // still not selectable, so Tab still skips it.
                Label plain = new Label { Text = "not a link" };
                host.Controls.Add(plain);
                plain.CreateControl();
                Check(!plain.CanSelect,
                      "a plain Label must still not be selectable, or the test proves nothing");
                Check(!plain.TabStop,
                      "a plain Label must still be outside the tab order");

                int linkClicks = 0;
                link.Click += delegate { linkClicks++; };

                link.Focus();
                RaiseKeyDown(link, Keys.Enter);
                Check(linkClicks == 1,
                      "Enter on a LinkText should activate it once (got " + linkClicks + ")");

                RaiseKeyDown(link, Keys.Space);
                Check(linkClicks == 2,
                      "Space on a LinkText should activate it too (got " + linkClicks + ")");

                // A key it does not own must be left alone.
                RaiseKeyDown(link, Keys.A);
                Check(linkClicks == 2,
                      "an ordinary letter must not activate a LinkText (got " + linkClicks + ")");

                // ---- A summary chip ----

                SummaryChip chip = new SummaryChip("Vacation");
                host.Controls.Add(chip);
                chip.CreateControl();

                Check(chip.TabStop, "a summary chip should be in the tab order");
                Check(chip.CanSelect, "a summary chip should be selectable");
                Check(chip.AccessibleRole == AccessibleRole.PushButton,
                      "a summary chip should report itself as a button");
                Check(chip.AccessibleName == "Vacation, no hours set",
                      "a chip with no hours should say so (got "
                      + Show(chip.AccessibleName) + ")");

                // The name has to follow the number, or a screen reader reads a
                // total that is no longer on screen.
                chip.SetHours("4.6");
                Check(chip.AccessibleName == "Vacation hours 4.6",
                      "a chip's accessible name should follow the total (got "
                      + Show(chip.AccessibleName) + ")");

                bool chipFocused = chip.Focus() && chip.Focused;
                Check(chipFocused, "a summary chip must take focus");

                int chipClicks = 0;
                chip.Click += delegate { chipClicks++; };

                RaiseKeyDown(chip, Keys.Enter);
                Check(chipClicks == 1,
                      "Enter on a chip should activate it once (got " + chipClicks + ")");

                RaiseKeyDown(chip, Keys.Space);
                Check(chipClicks == 2,
                      "Space on a chip should activate it too (got " + chipClicks + ")");

                RaiseKeyDown(chip, Keys.A);
                Check(chipClicks == 2,
                      "an ordinary letter must not activate a chip (got " + chipClicks + ")");
            }

            Console.WriteLine("Keyboard reach of the mouse-only controls: checked");
        }

        // ---- 1. Every case the reference engine produced ----

        private static void RunEngineCases()
        {
            string path = FindFixture();
            if (path == null)
            {
                Fail("reference-cases.tsv could not be found. The engine cases did not run.");
                return;
            }

            int lineNumber = 0;
            int cases = 0;
            int declared = -1;

            foreach (string rawLine in File.ReadAllLines(path, Encoding.UTF8))
            {
                lineNumber++;

                // "# cases: 469" in the header says how many there should be.
                // See below for why that matters.
                if (rawLine.StartsWith("# cases:", StringComparison.Ordinal))
                {
                    int parsed;
                    if (int.TryParse(rawLine.Substring(8).Trim(), NumberStyles.None,
                                     CultureInfo.InvariantCulture, out parsed))
                    {
                        declared = parsed;
                    }
                    continue;
                }

                if (rawLine.Length == 0 || rawLine[0] == '#') continue;

                string[] parts = rawLine.Split('\t');
                if (parts.Length < 2)
                {
                    Fail("line " + lineNumber + " of the fixture is malformed.");
                    continue;
                }

                string input = parts[0];
                string kind = parts[1];
                cases++;

                if (kind == "~")
                {
                    // The card treats this as an empty box and shows 0.0
                    // without ever calling the engine.
                    Check(TimeMath.CleanExpression(input).Length == 0,
                          "[" + Show(input) + "] should clean to an empty expression");
                    continue;
                }

                EvalResult evaluated = TimeMath.Evaluate(input);

                if (kind == "!")
                {
                    string expectedError = parts.Length > 2 ? parts[2] : string.Empty;
                    Check(evaluated.HasError && evaluated.Error == expectedError,
                          "[" + Show(input) + "] expected error " + Show(expectedError)
                          + " but got " + Show(evaluated.HasError ? evaluated.Error : "no error"));
                    continue;
                }

                if (evaluated.HasError)
                {
                    Fail("[" + Show(input) + "] expected " + Show(kind)
                         + " but got error " + Show(evaluated.Error));
                    continue;
                }

                string value = TimeMath.FormatDecimal(evaluated.Result.DecimalValue);
                Check(value == kind,
                      "[" + Show(input) + "] expected value " + Show(kind) + " but got " + Show(value));

                if (parts.Length > 2)
                {
                    double expectedMinutes = double.Parse(parts[2], NumberStyles.Float,
                                                          CultureInfo.InvariantCulture);
                    Check(Math.Abs(evaluated.TotalMinutes - expectedMinutes) < 1e-9,
                          "[" + Show(input) + "] expected " + expectedMinutes
                          + " minutes but got " + evaluated.TotalMinutes);
                }

                if (parts.Length > 3)
                {
                    string breakdown = TimeMath.BreakdownText(evaluated);
                    Check(breakdown == parts[3],
                          "[" + Show(input) + "] expected breakdown " + Show(parts[3])
                          + " but got " + Show(breakdown));
                }
            }

            // How many cases there SHOULD have been, checked against how many
            // there were.
            //
            // Without this the fixture carries all 469 expected values and
            // nothing at all guards its size. Truncated to a single line the
            // run still printed "PASS", so a fixture lost to a bad merge, a
            // half-finished edit or a broken checkout would look exactly like a
            // healthy one. The project's own LESSONS.md says a test that cannot
            // fail is worse than no test, and this was the largest example of
            // it left.
            if (declared < 0)
            {
                Fail("the fixture has no \"# cases:\" line, so its size is unguarded.");
            }
            else
            {
                Check(cases == declared,
                      "the fixture should hold " + declared + " cases but holds " + cases
                      + ". If that is deliberate, update the \"# cases:\" line in"
                      + " reference-cases.tsv.");
            }

            Console.WriteLine("Engine cases from the reference: " + cases);
        }

        /// <summary>
        /// Looks for the fixture beside this file and then up through the build
        /// folders, so the test runs from wherever it was started.
        /// </summary>
        private static string FindFixture()
        {
            string folder = AppDomain.CurrentDomain.BaseDirectory;

            for (int up = 0; up < 8 && folder != null; up++)
            {
                string direct = Path.Combine(folder, "reference-cases.tsv");
                if (File.Exists(direct)) return direct;

                string inTests = Path.Combine(Path.Combine(folder, "tests"), "reference-cases.tsv");
                if (File.Exists(inTests)) return inTests;

                DirectoryInfo parent = Directory.GetParent(folder);
                folder = parent == null ? null : parent.FullName;
            }

            return null;
        }

        // ---- 2. The rounding rule itself ----

        private static void RunRoundingCases()
        {
            // The whole point of RoundToMicro is that it rounds half away from
            // zero on the positive side the way JavaScript Math.round does,
            // instead of the banker's rounding C# uses by default. If someone
            // ever swaps in Math.Round, these fail.
            Check(TimeMath.RoundToMicro(0.0000005) == 0.000001,
                  "RoundToMicro(0.0000005) should be 0.000001");
            // The one that separates half-up from banker's rounding. Half-up,
            // which is what JavaScript's Math.round does and what the reference
            // engine therefore relies on, gives 0.000002. Banker's rounding -
            // the DEFAULT for C#'s Math.Round - rounds a tie to the nearest
            // even digit and gives 0.000002 here as well, so this case alone
            // does not tell them apart; the 0.0000005 case above does, where
            // half-up gives 0.000001 and banker's gives 0.
            Check(TimeMath.RoundToMicro(0.0000015) == 0.000002,
                  "RoundToMicro(0.0000015) should be 0.000002, rounding the half up");
            Check(Math.Round(0.0000005, 6) == 0.0,
                  "this machine's Math.Round should still be banker's by default, "
                  + "which is why the engine must not use it");
            Check(TimeMath.RoundToMicro(-0.0000005) == 0.0,
                  "RoundToMicro(-0.0000005) should be 0, matching JavaScript");

            // A negative total smaller than a whole block reads as 0.0, never -0.0.
            Check(TimeMath.FormatDecimal(TimeMath.MinutesToDecimalTime(-3).DecimalValue) == "0.0",
                  "-3 minutes should display as 0.0");

            // Times are read from the text, so these two are identical.
            Check(TimeMath.DecimalTimeToMinutes(".9") == 54, ".9 should be 54 minutes");
            Check(TimeMath.DecimalTimeToMinutes("0.9") == 54, "0.9 should be 54 minutes");
            Check(TimeMath.DecimalTimeToMinutes("4.6") == 276, "4.6 should be 276 minutes");

            // Spaces are the ones JavaScript's \s matches, not the ones .NET
            // thinks of. The two disagree about exactly these characters.
            Check(TimeMath.Evaluate("4" + (char)0x0085 + "6").HasError,
                  "U+0085 is not a space, so 4 and 6 must not join into 46");
            Check(!TimeMath.Evaluate("4.6" + (char)0xFEFF).HasError,
                  "U+FEFF is a space and should be ignored");

            // The tenth never exceeds 9, even at 59 minutes past the hour.
            Check(TimeMath.MinutesToDecimalTime(59.999).Tenth == 9,
                  "59.999 minutes should bucket to tenth 9");

            // Numbers too big for a double. JavaScript turns these into
            // Infinity and the size check then reports them. .NET Framework
            // double.Parse throws instead, which used to crash the program on
            // about 309 digits or more. Found in the 2026-10-05 audit.
            string huge = new string('9', 400);
            CheckNoThrow("a 400-digit number should be refused, not thrown on", huge,
                         TimeMath.ErrNumberTooLarge);
            CheckNoThrow("a 400-digit time with a tenth", huge + ".5",
                         TimeMath.ErrNumberTooLarge);
            CheckNoThrow("a 400-digit plain number after x", "4.6 x " + huge,
                         TimeMath.ErrNumberTooLarge);
            CheckNoThrow("310 digits, just over what a double holds", new string('9', 310),
                         TimeMath.ErrNumberTooLarge);
            CheckNoThrow("308 digits, just under what a double holds", new string('9', 308),
                         TimeMath.ErrNumberTooLarge);

            // Catastrophic backtracking. The number pattern must stay
            // unambiguous. The reference form "[0-9]+\.?[0-9]*" lets the engine
            // split a run of digits many ways, and inside the per-operand "*"
            // that becomes exponential on a failing match. A half-typed
            // expression - anything ending in an operator - is exactly such a
            // match, and it is evaluated on the UI thread on every keystroke.
            // Measured before the 2026-10-05 fix: 2.5 seconds for this input.
            // Found in the audit.
            StringBuilder halfTyped = new StringBuilder();
            for (int i = 0; i < 22; i++) halfTyped.Append("99 + ");

            System.Diagnostics.Stopwatch backtrack = System.Diagnostics.Stopwatch.StartNew();
            TimeMath.Evaluate(halfTyped.ToString());
            backtrack.Stop();

            Check(backtrack.ElapsedMilliseconds < 250,
                  "a half-typed expression with 22 whole-hour operands must evaluate promptly (took "
                  + backtrack.ElapsedMilliseconds + " ms)");

            Console.WriteLine("Rounding and conversion rules: checked");
        }

        /// <summary>
        /// Runs an expression that must produce a given error rather than throw.
        /// </summary>
        private static void CheckNoThrow(string description, string input, string expectedError)
        {
            Guard(description, () =>
            {
                EvalResult evaluated = TimeMath.Evaluate(input);
                Check(evaluated.HasError && evaluated.Error == expectedError,
                      description + " (got " + (evaluated.HasError ? Show(evaluated.Error) : "no error") + ")");
            });
        }

        // ---- 3. The shared file format ----

        private static void RunFileFormatCases()
        {
            Dictionary<string, CategoryState> state = NewState();
            state["Vacation"].History.Add(new HistoryEntry("4.5 x 2", "9.0"));
            state["Vacation"].Note = "line one\nline two with \"quotes\" and a backslash \\";
            state["Misc"].History.Add(new HistoryEntry("4.6 - 3.7", "0.9"));

            string json = SessionStore.BuildJson(state);

            // It has to come back out the way it went in.
            ImportResult round = SessionStore.ParseImport(json);
            Check(round.Ok, "a file this edition wrote should import again");

            if (round.Ok)
            {
                CategoryState vacation = round.Found["Vacation"];
                Check(vacation.History.Count == 1, "Vacation should have one entry after a round trip");
                Check(vacation.History[0].Expr == "4.5 x 2", "the expression should survive a round trip");
                Check(vacation.History[0].Value == "9.0", "the value should survive a round trip");
                Check(vacation.Note == state["Vacation"].Note,
                      "a note with quotes, a backslash and a newline should survive a round trip");
                Check(round.Found.Count == Categories.Names.Length,
                      "every category should be present in a file this edition wrote");
            }

            // The agreed shape, which every other edition relies on.
            Check(json.Contains("\"app\": \"Decimal Time Calculator\""), "the file should name the app");
            Check(json.Contains("\"version\": \"" + AppInfo.AppVersion + "\""),
                  "the file should record the current version, not an older one");
            Check(json.Contains("\"exportedAt\""), "the file should record when it was written");
            Check(json.Contains("\"data\""), "the file should have a data block");
            Check(json.Contains("\"history\""), "each category should have a history list");
            Check(json.Contains("\"note\""), "each category should have a note");

            // Awkward text in a note. Everything a person can paste has to come
            // back exactly as it went in. The half-character cases were silently
            // turned into the replacement character until the 2026-10-05 audit.
            CheckNoteSurvives("quotes and a backslash", "she said \"hi\" \\ bye");
            CheckNoteSurvives("newlines and tabs", "line1\nline2\r\n\tindented");
            CheckNoteSurvives("an emoji", "annual leave \U0001F334");
            CheckNoteSurvives("Japanese", "年休暇");
            CheckNoteSurvives("right to left", "إجازة");
            CheckNoteSurvives("a control character", "bell\u0007end");
            CheckNoteSurvives("a lone leading half-character", "x\ud800y");
            CheckNoteSurvives("a lone trailing half-character", "x\udc00y");
            CheckNoteSurvives("a half-character at the very end", "x\ud800");
            CheckNoteSurvives("two halves in the wrong order", "\udc00\ud800");

            // A properly paired emoji must stay ordinary readable text in the
            // file rather than being escaped, so the files stay easy to read
            // and small.
            Dictionary<string, CategoryState> emoji = NewState();
            emoji["Misc"].Note = "\U0001F334";
            Check(SessionStore.BuildJson(emoji).IndexOf("\\ud83c", StringComparison.OrdinalIgnoreCase) < 0,
                  "a properly paired emoji should not be escaped");

            // The \u escape itself. A well-formed one must be read, and a
            // malformed one must be REFUSED rather than guessed at - this
            // reader is one end of a contract with the other editions, and one
            // that accepts more than the others do accepts files they reject.
            CheckEscapeRead("a well-formed escape", "\\u0041", "A");
            CheckEscapeRead("lower-case hex", "\\u00e9", "\u00e9");
            CheckEscapeRead("upper-case hex", "\\u00E9", "\u00e9");

            // "\u 041" was accepted as the letter A, because
            // NumberStyles.HexNumber quietly allows leading and trailing
            // whitespace inside the four digits.
            CheckEscapeRefused("a space inside the escape", "\\u 041");
            CheckEscapeRefused("a trailing space inside the escape", "\\u41 ");
            CheckEscapeRefused("a tab inside the escape", "\\u\t041");
            CheckEscapeRefused("a sign inside the escape", "\\u+041");
            CheckEscapeRefused("letters that are not hex", "\\uzzzz");
            CheckEscapeRefused("an escape cut short", "\\u41");

            // A repeated key. The JSON specification leaves this open, so the
            // choice is written down in SimpleJson's header and pinned here:
            // the LAST occurrence wins. Every edition has to agree, or one file
            // means two things.
            ImportResult repeated = SessionStore.ParseImport(
                "{ \"app\": \"Decimal Time Calculator\", \"data\": { \"Misc\": "
                + "{ \"history\": [], \"note\": \"first\", \"note\": \"second\" } } }");
            Check(repeated.Ok, "a file with a repeated key should still be readable");
            if (repeated.Ok)
            {
                Check(repeated.Found["Misc"].Note == "second",
                      "a repeated key should take the last occurrence (got "
                      + Show(repeated.Found["Misc"].Note) + ")");
            }

            Console.WriteLine("File format round trip: checked");
        }

        /// <summary>
        /// Reads a note value containing a raw escape sequence and checks what
        /// the reader makes of it. The JSON is assembled by hand, because the
        /// point is to feed the reader text this edition would never write.
        /// </summary>
        private static void CheckEscapeRead(string description, string escape, string expected)
        {
            Guard(description, () =>
            {
                ImportResult result = SessionStore.ParseImport(NoteJson(escape));
                if (!result.Ok)
                {
                    Fail(description + " should be read, not refused (" + result.Error + ")");
                    return;
                }

                string note = result.Found["Misc"].Note;
                Check(note == expected,
                      description + " should read as " + Show(expected) + " (got " + Show(note) + ")");
            });
        }

        /// <summary>
        /// The same, for an escape the reader must refuse. It must say no
        /// cleanly - a message, not an exception escaping to the caller.
        /// </summary>
        private static void CheckEscapeRefused(string description, string escape)
        {
            Guard(description, () =>
            {
                ImportResult result = SessionStore.ParseImport(NoteJson(escape));
                Check(!result.Ok && !string.IsNullOrEmpty(result.Error),
                      description + " should be refused with a message");
            });
        }

        /// <summary>
        /// A one-category file whose note holds the given text exactly as
        /// given. Assembled by hand on purpose: the two checks above feed the
        /// reader text this edition would never itself write, so it cannot be
        /// built with BuildJson.
        /// </summary>
        private static string NoteJson(string escape)
        {
            return "{ \"app\": \"Decimal Time Calculator\", \"data\": { \"Misc\": "
                   + "{ \"history\": [], \"note\": \"" + escape + "\" } } }";
        }

        /// <summary>
        /// Writes a note, reads it back, and insists it is unchanged.
        /// </summary>
        private static void CheckNoteSurvives(string description, string note)
        {
            Dictionary<string, CategoryState> state = NewState();
            state["Vacation"].Note = note;

            ImportResult result = SessionStore.ParseImport(SessionStore.BuildJson(state));
            if (!result.Ok)
            {
                Fail("a note with " + description + " made the file unreadable");
                return;
            }

            string back = result.Found["Vacation"].Note;
            Check(back == note,
                  "a note with " + description + " should survive a round trip unchanged (got "
                  + Show(back) + ")");
        }

        // ---- 4. Reading other editions and older files ----

        /// <summary>The hours at the top: reading them, comparing, saving, importing.</summary>
        private static void RunHoursCases()
        {
            string[,] good =
            {
                { "", "" }, { "   ", "" }, { "20", "20.0" }, { "20.", "20.0" }, { ".5", "0.5" },
                { " 13.5 ", "13.5" }, { "-1.5", "-1.5" }, { "+4", "4.0" }, { "-0", "0.0" },
                { "007.2", "7.2" }, { "10000", "10000.0" }
            };
            for (int i = 0; i < good.GetLength(0); i++)
            {
                string hours;
                string error = TimeMath.ReadHours(good[i, 0], out hours);
                Check(error == null && hours == good[i, 1],
                      "hours " + Show(good[i, 0]) + " should read as " + Show(good[i, 1])
                      + " (got " + Show(hours) + ", " + Show(error) + ")");
            }

            string[,] bad =
            {
                { "abc", TimeMath.ErrOneNumber }, { "20-3", TimeMath.ErrOneNumber },
                { "4 x 2", TimeMath.ErrOneNumber }, { "-", TimeMath.ErrOneNumber },
                { "20.55", TimeMath.ErrTooManyDecimals }, { "10001", TimeMath.ErrNumberTooLarge }
            };
            for (int i = 0; i < bad.GetLength(0); i++)
            {
                string hours;
                string error = TimeMath.ReadHours(bad[i, 0], out hours);
                Check(error == bad[i, 1],
                      "hours " + Show(bad[i, 0]) + " should be refused with " + Show(bad[i, 1])
                      + " (got " + Show(error) + ")");
            }

            // Out to a file and back, for every category, including "none set".
            Dictionary<string, CategoryState> state = NewState();
            state["Vacation"].Hours = "13.5";
            state["HIL"].Hours = "-1.0";
            string json = SessionStore.BuildJson(state);
            ImportResult back = SessionStore.ParseImport(json);
            Check(back.Ok && back.Found["Vacation"].Hours == "13.5", "hours should survive a save");
            Check(back.Ok && back.Found["HIL"].Hours == "-1.0", "negative hours should survive a save");
            Check(back.Ok && back.Found["CTO"].Hours == string.Empty,
                  "a category saved with no hours should say so, not stay silent");

            // Null means the file does not say, and the number is left alone.
            string[] silent =
            {
                "{\"data\":{\"CTO\":{\"history\":[],\"note\":\"\"}}}",
                "{\"data\":{\"CTO\":[]}}",
                "{\"data\":{\"CTO\":{\"hours\":20}}}",
                "{\"data\":{\"CTO\":{\"hours\":null}}}",
                "{\"data\":{\"CTO\":{\"hours\":\"lots\"}}}",
                "{\"data\":{\"CTO\":{\"hours\":\"20-3\"}}}"
            };
            foreach (string text in silent)
            {
                ImportResult result = SessionStore.ParseImport(text);
                Check(result.Ok && result.Found["CTO"].Hours == null,
                      "hours should be unknown after reading " + text);
            }

            Console.WriteLine("The hours at the top: checked");
        }

        private static void RunImportCases()
        {
            // A v1.5-style export: no autosave fields, and the old version
            // string that v1.5 wrote by mistake. It still has to load.
            string v15 =
                "{\n"
                + "  \"app\": \"Decimal Time Calculator\",\n"
                + "  \"version\": \"1.4\",\n"
                + "  \"exportedAt\": \"2026-01-02T03:04:05.678Z\",\n"
                + "  \"data\": {\n"
                + "    \"HIL\": { \"history\": [ { \"expr\": \"4.6\", \"value\": \"4.6\" } ], \"note\": \"kept\" }\n"
                + "  }\n"
                + "}";

            ImportResult older = SessionStore.ParseImport(v15);
            Check(older.Ok, "a v1.5-style export should import");
            if (older.Ok)
            {
                Check(older.Found.Count == 1, "only the categories in the file should be found");
                Check(older.Found.ContainsKey("HIL"), "HIL should be the category that was found");
                Check(older.Found["HIL"].Note == "kept", "the note should be read");
            }

            // More than ten entries: only ten survive.
            StringBuilder many = new StringBuilder();
            many.Append("{ \"data\": { \"CTO\": { \"history\": [");
            for (int i = 0; i < 25; i++)
            {
                if (i > 0) many.Append(',');
                many.Append("{ \"expr\": \"").Append(i).Append("\", \"value\": \"0.0\" }");
            }
            many.Append("], \"note\": \"\" } } }");

            ImportResult capped = SessionStore.ParseImport(many.ToString());
            Check(capped.Ok, "a file with a long history should still import");
            if (capped.Ok)
            {
                Check(capped.Found["CTO"].History.Count == Categories.MaxHistory,
                      "no more than " + Categories.MaxHistory + " entries should be kept");
                Check(capped.Found["CTO"].History[0].Expr == "0",
                      "the newest entries are the ones kept, in order");
            }

            // Entries missing a field are dropped, the rest are kept.
            ImportResult partial = SessionStore.ParseImport(
                "{ \"data\": { \"SLS\": { \"history\": ["
                + "{ \"expr\": \"4.6\" },"
                + "{ \"value\": \"4.6\" },"
                + "{ \"expr\": \"4.6\", \"value\": \"4.6\" },"
                + "\"not an object\""
                + "], \"note\": 7 } } }");
            Check(partial.Ok, "a file with some bad entries should still import");
            if (partial.Ok)
            {
                Check(partial.Found["SLS"].History.Count == 1,
                      "only the well-formed entry should be kept");
                Check(partial.Found["SLS"].Note == string.Empty,
                      "a note that is not text should become an empty note");
            }

            // Files that must be refused, each with its own message.
            Check(!SessionStore.ParseImport("this is not json").Ok,
                  "text that is not JSON should be refused");
            Check(!SessionStore.ParseImport("{ \"app\": \"x\" }").Ok,
                  "JSON with no data block should be refused");
            Check(!SessionStore.ParseImport("{ \"data\": { \"Nonsense\": {} } }").Ok,
                  "a data block with no known category should be refused");
            Check(!SessionStore.ParseImport("[]").Ok,
                  "a JSON array should be refused");

            // A refused file says which of the three problems it was.
            Check(SessionStore.ParseImport("not json").Error
                  != SessionStore.ParseImport("{ \"app\": \"x\" }").Error,
                  "an unreadable file and a wrong file should give different messages");

            // Deeply nested JSON. Before the 2026-10-05 audit this ran the call
            // stack out, and a StackOverflowException kills the process on the
            // spot: no message, no chance to save. It has to come back as an
            // ordinary refusal instead.
            CheckImportRefused("JSON nested 60 deep is still refused politely", NestedJson(60));
            CheckImportRefused("JSON nested 5,000 deep must not crash", NestedJson(5000));
            CheckImportRefused("JSON nested 50,000 deep must not crash", NestedJson(50000));

            // A number too large for a double inside a file must not throw, and
            // must not be refused either.
            //
            // This test used to assert that the file was REFUSED, which was
            // wrong: a 400-digit number is perfectly good JSON that simply will
            // not fit in a double. JSON.parse gives Infinity and the reference
            // engine imports the file, so refusing it here meant one file
            // loaded in the browser and not in this edition. Confirmed against
            // the reference in a browser, December 2026.
            CheckImportAccepted("a file holding an enormous number loads, as it does in the reference",
                "{ \"data\": { \"Misc\": { \"history\": [], \"note\": \"\" } }, \"n\": "
                + new string('9', 400) + " }");

            // The nesting limit itself, read directly. The refusals above are
            // for holding no category, so they would pass at any depth.
            CheckDepth(200, true);
            CheckDepth(201, false);

            // Not UTF-8: refused, never read with the odd letters replaced.
            string file = Path.Combine(Path.GetTempPath(),
                                       "dtc-encoding-test-" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                File.WriteAllBytes(file, new byte[] { (byte)'"', (byte)'f', 0xE9, (byte)'"' });
                bool refused = false;
                try { SessionStore.ReadImportText(file); }
                catch (DecoderFallbackException) { refused = true; }
                Check(refused, "a file that is not UTF-8 should be refused");

                // UTF-16 and UTF-32 announce themselves in the first bytes, and
                // .NET's own file reader would follow that and accept them.
                foreach (Encoding other in new Encoding[] { Encoding.Unicode, Encoding.BigEndianUnicode, Encoding.UTF32 })
                {
                    File.WriteAllText(file, "{\"data\":{\"HIL\":{}}}", other);
                    refused = false;
                    try { SessionStore.ReadImportText(file); }
                    catch (DecoderFallbackException) { refused = true; }
                    Check(refused, other.WebName + " should be refused");
                }

                File.WriteAllText(file, "caf\u00e9", new UTF8Encoding(true));
                Check(SessionStore.ReadImportText(file) == "caf\u00e9",
                      "a UTF-8 file with a byte order mark should read cleanly");
            }
            finally
            {
                try { File.Delete(file); } catch (Exception) { }
            }

            Console.WriteLine("Import cases: checked");
        }

        private static void CheckDepth(int depth, bool accepted)
        {
            bool read = true;
            try { SimpleJson.Read(new string('[', depth) + new string(']', depth)); }
            catch (JsonException) { read = false; }
            Check(read == accepted,
                  "JSON " + depth + " levels deep should be " + (accepted ? "accepted" : "refused"));
        }

        /// <summary>Builds JSON nested to the given depth, to probe the reader.</summary>
        private static string NestedJson(int depth)
        {
            StringBuilder sb = new StringBuilder(depth * 2 + 32);
            sb.Append("{ \"data\": ");
            sb.Append('[', depth);
            sb.Append(']', depth);
            sb.Append(" }");
            return sb.ToString();
        }

        /// <summary>A file that must be refused with a message, never by crashing.</summary>
        private static void CheckImportRefused(string description, string json)
        {
            Guard(description, () =>
            {
                ImportResult result = SessionStore.ParseImport(json);
                Check(!result.Ok, description + " (it was accepted instead)");
            });
        }

        private static void CheckImportAccepted(string description, string json)
        {
            Guard(description, () =>
            {
                ImportResult result = SessionStore.ParseImport(json);
                Check(result.Ok, description + " (it was refused instead)");
            });
        }

        // ---- 5. The settings file ----

        private static void RunSettingsCases()
        {
            // A missing or unreadable settings file has to mean off, because the
            // program must never start writing files the user did not ask for.
            string folder = Path.Combine(Path.GetTempPath(),
                                         "dtc-settings-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, "Time Calculator Settings.json");

            // These call the SHIPPED reader through its path overload. They used
            // to call a copy of its logic that lived in this file, so the real
            // function was never executed by the suite and the two could have
            // drifted apart silently.
            try
            {
                Check(SessionStore.LoadAutosaveAtStartup(path) == false,
                      "a missing settings file should mean off");

                File.WriteAllText(path, "{ not valid json", Encoding.UTF8);
                Check(SessionStore.LoadAutosaveAtStartup(path) == false,
                      "an unreadable settings file should mean off");

                File.WriteAllText(path, "{ \"autosaveAtStartup\": true }", Encoding.UTF8);
                Check(SessionStore.LoadAutosaveAtStartup(path),
                      "autosaveAtStartup true should mean on");

                File.WriteAllText(path, "{ \"autosaveAtStartup\": false }", Encoding.UTF8);
                Check(SessionStore.LoadAutosaveAtStartup(path) == false,
                      "autosaveAtStartup false should mean off");

                File.WriteAllText(path, "{ \"autosaveAtStartup\": \"yes\" }", Encoding.UTF8);
                Check(SessionStore.LoadAutosaveAtStartup(path) == false,
                      "a setting that is not true or false should mean off");

                // And the writer, through the same door. The setting has to
                // survive a round trip, because the program writes it the
                // moment the user changes it and reads it on the next start.
                File.Delete(path);
                SessionStore.SaveAutosaveAtStartup(path, true);
                Check(File.Exists(path), "saving the setting should create the file");
                Check(SessionStore.LoadAutosaveAtStartup(path),
                      "a saved ON setting should read back as on");

                SessionStore.SaveAutosaveAtStartup(path, false);
                Check(SessionStore.LoadAutosaveAtStartup(path) == false,
                      "a saved OFF setting should read back as off");

                // No byte order mark, which the file-format contract requires of
                // every file the editions write.
                byte[] raw = File.ReadAllBytes(path);
                Check(!(raw.Length >= 3 && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF),
                      "the settings file must not be written with a byte order mark");
            }
            finally
            {
                try { Directory.Delete(folder, true); } catch (Exception) { }
            }

            RunWriteFileCases();
            RunSweepCases();

            // The session file name is stamped once, so the whole session shares it.
            DateTime opened = new DateTime(2026, 10, 4, 9, 7, 5);
            Check(SessionStore.SessionFileName(opened, 12345) == "Time Calculator 2026-10-04 090705 p12345.json",
                  "the session file name should match the agreed pattern");

            // The whole point of the process id: two copies of the program
            // opened inside the same second used to share one file name, and
            // each silently overwrote the other's work. Found in the
            // 2026-10-05 audit.
            DateTime sameSecondA = new DateTime(2026, 10, 4, 9, 7, 5, 100);
            DateTime sameSecondB = new DateTime(2026, 10, 4, 9, 7, 5, 900);
            Check(SessionStore.SessionFileName(sameSecondA, 1111)
                  != SessionStore.SessionFileName(sameSecondB, 2222),
                  "two copies opened in the same second must not share a session file name");

            // The same copy must keep the same name all session, otherwise it
            // would litter the folder with a file per save instead of one.
            Check(SessionStore.SessionFileName(sameSecondA, 1111)
                  == SessionStore.SessionFileName(sameSecondB, 1111),
                  "one copy must keep one session file name within a second");

            // Still a .json, so the Import dialog still lists it.
            Check(SessionStore.SessionFileName(opened).EndsWith(".json", StringComparison.Ordinal),
                  "the session file must still be a .json");

            Console.WriteLine("Settings and file naming: checked");
        }

        /// <summary>
        /// The file writer, which is the most data-sensitive code in the
        /// edition and was not executed by this suite at all. Its promise is
        /// that a failure part way through never leaves the user worse off than
        /// before the save: either the new file is there, or the previous one
        /// still is. These cases hold it to that.
        /// </summary>
        private static void RunWriteFileCases()
        {
            string folder = Path.Combine(Path.GetTempPath(),
                                         "dtc-writefile-test-" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(folder, "written.json");

            try
            {
                // A fresh write, into a folder that does not exist yet. The
                // writer creates it, which is what makes the autosave folder
                // appear on the first save.
                SessionStore.WriteFile(path, "first");
                Check(File.Exists(path), "a fresh write should create the file");
                Check(File.ReadAllText(path, Encoding.UTF8) == "first",
                      "a fresh write should hold what was written");
                Check(NoTempLeftBehind(folder),
                      "a successful write should leave no .tmp behind");

                // An overwrite goes through File.Replace rather than a delete
                // and a move, so there is no moment with no file at all.
                SessionStore.WriteFile(path, "second");
                Check(File.ReadAllText(path, Encoding.UTF8) == "second",
                      "an overwrite should replace the contents");
                Check(NoTempLeftBehind(folder),
                      "an overwrite should leave no .tmp behind");

                // No byte order mark, and real UTF-8 for text outside the basic
                // range. The cross-edition file contract turns on this.
                SessionStore.WriteFile(path, "café \U0001F600");
                byte[] raw = File.ReadAllBytes(path);
                Check(!(raw.Length >= 3 && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF),
                      "WriteFile must not write a byte order mark");
                Check(File.ReadAllText(path, Encoding.UTF8) == "café \U0001F600",
                      "WriteFile should round trip text outside the basic range");

                // The one that matters: the destination is LOCKED, so the swap
                // cannot happen. The previous good file must survive untouched,
                // and the attempt must not leave a stray .tmp in the folder for
                // the user to find.
                SessionStore.WriteFile(path, "good");
                bool threw = false;
                using (FileStream hold = new FileStream(path, FileMode.Open, FileAccess.Read,
                                                        FileShare.None))
                {
                    try { SessionStore.WriteFile(path, "should not land"); }
                    catch (Exception) { threw = true; }
                }

                Check(threw, "a write to a locked destination should report a failure, not fail quietly");
                Check(File.Exists(path), "a failed write must leave the previous file in place");
                Check(File.ReadAllText(path, Encoding.UTF8) == "good",
                      "a failed write must leave the previous file's contents intact");
                Check(NoTempLeftBehind(folder),
                      "a failed write must clean up its own .tmp");
            }
            finally
            {
                try { Directory.Delete(folder, true); } catch (Exception) { }
            }
        }

        /// <summary>
        /// The startup clean-up. The folder beside the program is an ordinary
        /// folder, so it may hold files that only look like this program's
        /// leftovers. It used to delete any day-old .old file it found there.
        /// </summary>
        private static void RunSweepCases()
        {
            string folder = Path.Combine(Path.GetTempPath(),
                                         "dtc-sweep-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                string[] keep =
                {
                    "work.json",
                    "My tax return.old", "report.2024.old", "report", "report.2024.tmp",
                    "notes.tmp", "~RF12ab.TMP",
                    "gone.json.77.old", "gone.json.77.tmp"
                };
                string[] remove = { "work.json.77.old", "work.json.77.tmp" };

                foreach (string name in keep) WriteAged(folder, name, 5);
                foreach (string name in remove) WriteAged(folder, name, 5);
                WriteAged(folder, "work.json.88.old", 0);

                SessionStore.SweepFolder(folder);

                foreach (string name in keep)
                {
                    Check(File.Exists(Path.Combine(folder, name)),
                          "the startup clean-up must leave " + name + " alone");
                }
                foreach (string name in remove)
                {
                    Check(!File.Exists(Path.Combine(folder, name)),
                          "the startup clean-up should remove its own " + name);
                }
                Check(File.Exists(Path.Combine(folder, "work.json.88.old")),
                      "a leftover less than a day old may belong to a running copy");
            }
            finally
            {
                try { Directory.Delete(folder, true); } catch (Exception) { }
            }
        }

        private static void WriteAged(string folder, string name, int days)
        {
            string path = Path.Combine(folder, name);
            File.WriteAllText(path, name);
            File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddDays(-days));
        }

        /// <summary>
        /// True when the folder holds no temporary file at all.
        ///
        /// Deliberately a wildcard sweep rather than a check for one expected
        /// name. The temporary file carries the writing process's id, so a test
        /// that looked for "written.json.tmp" would pass without proving
        /// anything the moment that name changed - which is exactly what
        /// happened when the id was added.
        /// </summary>
        private static bool NoTempLeftBehind(string folder)
        {
            if (!Directory.Exists(folder)) return true;
            return Directory.GetFiles(folder, "*.tmp").Length == 0;
        }

        // ---- 6. The colour shades ----

        private static void RunColorCases()
        {
            // Spot checks against the reference blend(). Vacation is #2b6cb0,
            // so 30% toward black is rgb(30,76,123).
            Shades vacation = Categories.ShadesFor("Vacation");
            Check(vacation.Base.R == 0x2b && vacation.Base.G == 0x6c && vacation.Base.B == 0xb0,
                  "Vacation should be #2b6cb0");
            Check(vacation.Dark.R == 30 && vacation.Dark.G == 76 && vacation.Dark.B == 123,
                  "Vacation dark should be rgb(30,76,123)");

            Check(Categories.Names.Length == 9, "there should be nine categories");

            // The whole order is pinned, not just the two ends. Stephen set it
            // on 2026-12-06 and reads it as rows of the four-column grid, so a
            // single category moving changes which row it lands on. This check
            // caught the reorder when it was made, which is the point of it.
            string[] expectedOrder =
            {
                "Vacation", "HIL", "CTO", "SLS",
                "Misc", "SLF", "LWOP", "Wellness",
                "Bereavement"
            };
            // Compared as joined strings, which is the same comparison the
            // failure message below already makes to report it: same length,
            // same names, same order.
            bool orderMatches =
                string.Join(", ", Categories.Names) == string.Join(", ", expectedOrder);
            Check(orderMatches,
                  "the category order should be "
                  + string.Join(", ", expectedOrder)
                  + " but was "
                  + string.Join(", ", Categories.Names));

            Console.WriteLine("Colours and categories: checked");
        }

        // ---- Tools > Time Calculator -----------------------------------------

        /// <summary>
        /// The clock parser behind the time calculator window. This is not
        /// reference-engine parity - the v1.5 page has no clock - but the rules
        /// still have edges worth pinning: midnight and noon, a suffix on a
        /// 24-hour time, and the decimal box agreeing with the main window.
        /// </summary>
        private static void RunClockCases()
        {
            // 12-hour, with a suffix.
            CheckClock("10:47 am", 10 * 60 + 47);
            CheckClock("2:24 pm", 14 * 60 + 24);
            CheckClock("2:24pm", 14 * 60 + 24);
            CheckClock("2:24 p.m.", 14 * 60 + 24);
            CheckClock("2:24 p", 14 * 60 + 24);

            // Midnight and noon are the two the 12-hour clock always gets wrong.
            CheckClock("12:00 am", 0);
            CheckClock("12:30 am", 30);
            CheckClock("12:00 pm", 12 * 60);
            CheckClock("12:30 pm", 12 * 60 + 30);

            // 24-hour. Any suffix is ignored, as asked.
            CheckClock("14:13", 14 * 60 + 13);
            CheckClock("14:13 am", 14 * 60 + 13);
            CheckClock("00:30", 30);
            CheckClock("00:30 pm", 30);
            CheckClock("23:59", 23 * 60 + 59);

            // No suffix on an hour of 1 to 12 is read as the clock shows it.
            CheckClock("2:24", 2 * 60 + 24);

            // No colon.
            CheckClock("1413", 14 * 60 + 13);
            CheckClock("947", 9 * 60 + 47);
            CheckClock("947 pm", 21 * 60 + 47);

            // A full stop standing in for the colon, which the manual documents.
            CheckClock("2.24 pm", 14 * 60 + 24);
            CheckClock("10.47 am", 10 * 60 + 47);
            CheckClock("14.13", 14 * 60 + 13);

            // A whole hour written the way people say it. The marker is what
            // makes it unambiguous; a bare "9" is still refused below.
            CheckClock("9am", 9 * 60);
            CheckClock("9 am", 9 * 60);
            CheckClock("2pm", 14 * 60);
            CheckClock("12am", 0);
            CheckClock("12pm", 12 * 60);
            CheckClock("11 p.m.", 23 * 60);

            // Rejected.
            CheckClockRefused("empty", "");
            CheckClockRefused("only a suffix", "pm");
            CheckClockRefused("words", "half past two");
            CheckClockRefused("hour above 23", "24:00");
            CheckClockRefused("minutes above 59", "10:60");
            CheckClockRefused("seconds", "10:47:30");
            CheckClockRefused("one-digit minutes", "10:7");
            CheckClockRefused("a non-ASCII digit", "1٤:13");

            // A bare hour with no marker stays refused. Nothing says whether
            // "9" is nine in the morning or nine at night, and the window
            // should not pick one silently.
            CheckClockRefused("a bare one-digit hour", "9");
            CheckClockRefused("a bare two-digit hour", "14");

            // A decimal-looking entry must NOT be read as some other time.
            // Deleting every full stop turned "10.4" into "104" and then into
            // 01:04 am - a silent wrong answer in a program whose whole
            // subject is decimal time. As a separator the dot reaches the
            // minute-length check and is refused instead.
            CheckClockRefused("decimal hours", "10.4");
            CheckClockRefused("decimal hours with a marker", "10.4 pm");
            CheckClockRefused("a trailing dot after the hour", "10.");
            CheckClockRefused("both markers at once", "2:24 ampm");

            // The gap, signed, as the request's worked example asks: 2:00 pm in
            // the first box and 12:00 pm in the second gives 2:00.
            Check(ClockTime.FormatGap(14 * 60 - 12 * 60) == "2:00",
                  "2:00 pm minus 12:00 pm should read 2:00");
            Check(ClockTime.FormatGap(12 * 60 - 14 * 60) == "-2:00",
                  "12:00 pm minus 2:00 pm should read -2:00");
            Check(ClockTime.FormatGap(0) == "0:00", "no gap should read 0:00");
            Check(ClockTime.FormatGap(5) == "0:05",
                  "five minutes should read 0:05, zero padded");
            Check(ClockTime.FormatGap(8 * 60 + 30) == "8:30",
                  "eight and a half hours should read 8:30");

            // The subtraction itself, not just the formatting. This is the one
            // that decides which way round every answer comes out, so the
            // worked example from the request is pinned here rather than left
            // inside the window where only a person could see it.
            CheckGap("2:00 pm", "12:00 pm", 2 * 60);
            CheckGap("12:00 pm", "2:00 pm", -(2 * 60));
            CheckGap("5:13 pm", "12:00 pm", 5 * 60 + 13);
            CheckGap("9:00 am", "9:00 am", 0);
            CheckGap("12:00 am", "11:59 pm", -(23 * 60 + 59));

            // The decimal box must bucket exactly as the main window does,
            // including flooring to the 6-minute block and showing a small
            // negative as 0.0 rather than -0.1.
            Check(TimeMath.MinutesToDecimalTime(8 * 60 + 30).DecimalValue == 8.5,
                  "8:30 should be 8.5 in decimal");
            Check(TimeMath.MinutesToDecimalTime(2 * 60 + 5).DecimalValue == 2.0,
                  "2:05 should floor to 2.0, not round to 2.1");
            Check(TimeMath.MinutesToDecimalTime(-3).DecimalValue == 0.0,
                  "a 3 minute negative gap should be 0.0");

            // The canonical display used in the history box. The out variable
            // is declared up front rather than inline: the no-SDK build script
            // compiles these tests with the csc.exe inside Windows, which is
            // C# 5 and has neither inline out variables nor discards.
            string ignored;
            ClockValue noon = ClockTime.Parse("12:00 pm", out ignored);
            Check(noon != null && noon.Display == "12:00 pm",
                  "noon should display as 12:00 pm");
            ClockValue evening = ClockTime.Parse("14:13", out ignored);
            Check(evening != null && evening.Display == "02:13 pm",
                  "14:13 should display as 02:13 pm, zero padded for alignment");

            Console.WriteLine("Clock times and the time calculator: checked");
        }

        private static void CheckClock(string input, int expectedMinutes)
        {
            Guard(Show(input), () =>
            {
                string error;
                ClockValue value = ClockTime.Parse(input, out error);
                if (value == null)
                {
                    Fail(Show(input) + " should be a time (was refused with " + Show(error) + ")");
                    return;
                }
                Check(value.MinutesSinceMidnight == expectedMinutes,
                      Show(input) + " should be " + expectedMinutes
                      + " minutes past midnight (got " + value.MinutesSinceMidnight + ")");
            });
        }

        /// <summary>
        /// Parses two times and checks the signed gap between them. Both texts
        /// must be times, so a typo in a case here shows up as a parse failure
        /// rather than as a wrong-looking gap.
        /// </summary>
        private static void CheckGap(string firstText, string secondText, int expectedMinutes)
        {
            Guard("the gap case " + Show(firstText) + " less " + Show(secondText), () =>
            {
                string error;
                ClockValue first = ClockTime.Parse(firstText, out error);
                ClockValue second = ClockTime.Parse(secondText, out error);
                if (first == null || second == null)
                {
                    Fail("the gap case " + Show(firstText) + " less " + Show(secondText)
                         + " has a time in it that does not parse");
                    return;
                }

                int got = ClockTime.GapMinutes(first, second);
                Check(got == expectedMinutes,
                      Show(firstText) + " less " + Show(secondText) + " should be "
                      + expectedMinutes + " minutes (got " + got + ")");
            });
        }

        private static void CheckClockRefused(string description, string input)
        {
            Guard(description, () =>
            {
                string error;
                ClockValue value = ClockTime.Parse(input, out error);
                Check(value == null && !string.IsNullOrEmpty(error),
                      description + " should be refused with a message");
            });
        }

        // ---- Plumbing ----

        private static Dictionary<string, CategoryState> NewState()
        {
            Dictionary<string, CategoryState> state =
                new Dictionary<string, CategoryState>(StringComparer.Ordinal);
            foreach (string name in Categories.Names)
            {
                state[name] = new CategoryState();
            }
            return state;
        }

        private static void Check(bool condition, string description)
        {
            _checks++;
            if (!condition) _failures.Add(description);
        }

        private static void Fail(string description)
        {
            _checks++;
            _failures.Add(description);
        }

        /// <summary>
        /// Runs one check's body and turns an exception escaping from it into a
        /// recorded failure, instead of letting it end the whole run.
        ///
        /// Seven of the Check helpers need this and each carried its own copy
        /// of the try and the catch. "what" names the case; the message reads
        /// "&lt;what&gt; threw TypeName".
        /// </summary>
        private static void Guard(string what, Action body)
        {
            try
            {
                body();
            }
            catch (Exception ex)
            {
                Fail(what + " threw " + ex.GetType().Name);
            }
        }

        private static string Show(string text)
        {
            if (text == null) return "null";
            return "\"" + text.Replace("\n", "\\n").Replace("\t", "\\t") + "\"";
        }
    }
}
