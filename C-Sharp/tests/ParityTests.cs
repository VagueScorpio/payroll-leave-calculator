// Decimal Time Calculator - C# edition (Windows, WinForms)
// Version: 1.10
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
using System.Globalization;
using System.IO;
using System.Text;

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
            RunEngineCases();
            RunRoundingCases();
            RunFileFormatCases();
            RunImportCases();
            RunSettingsCases();
            RunColorCases();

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
            using (System.Windows.Forms.Form host = new System.Windows.Forms.Form())
            {
                PlaceholderTextBox box = new PlaceholderTextBox
                {
                    PlaceholderText = "4.7 + 3.2 + 4.5",
                    NormalColor = System.Drawing.Color.Black,
                    PlaceholderColor = System.Drawing.Color.Gray
                };
                host.Controls.Add(box);
                host.CreateControl();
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

                // And it must survive the box being focused afterwards.
                box.Focus();
                Check(box.Value == "4.6 + 3.7",
                      "focusing the box must not wipe a value that was set externally");

                // Setting it to exactly the hint text is still treated as the hint.
                PlaceholderTextBox second = new PlaceholderTextBox
                {
                    PlaceholderText = "4.7 + 3.2 + 4.5",
                    NormalColor = System.Drawing.Color.Black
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

            foreach (string rawLine in File.ReadAllLines(path, Encoding.UTF8))
            {
                lineNumber++;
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
            Check(TimeMath.RoundToMicro(0.0000015) == 0.000002,
                  "RoundToMicro(0.0000015) should be 0.000002 and not 0.000002 by chance");
            Check(TimeMath.RoundToMicro(-0.0000005) == 0.0,
                  "RoundToMicro(-0.0000005) should be 0, matching JavaScript");

            // A negative total smaller than a whole block reads as 0.0, never -0.0.
            Check(TimeMath.FormatDecimal(TimeMath.MinutesToDecimalTime(-3).DecimalValue) == "0.0",
                  "-3 minutes should display as 0.0");

            // Times are read from the text, so these two are identical.
            Check(TimeMath.DecimalTimeToMinutes(".9") == 54, ".9 should be 54 minutes");
            Check(TimeMath.DecimalTimeToMinutes("0.9") == 54, "0.9 should be 54 minutes");
            Check(TimeMath.DecimalTimeToMinutes("4.6") == 276, "4.6 should be 276 minutes");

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
            try
            {
                EvalResult evaluated = TimeMath.Evaluate(input);
                Check(evaluated.HasError && evaluated.Error == expectedError,
                      description + " (got " + (evaluated.HasError ? Show(evaluated.Error) : "no error") + ")");
            }
            catch (Exception ex)
            {
                Fail(description + " (threw " + ex.GetType().Name + ")");
            }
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

            Console.WriteLine("File format round trip: checked");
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

            // A number too large for a double inside a file must not throw.
            CheckImportRefused("a file holding an enormous number",
                "{ \"data\": { \"Misc\": { \"history\": [], \"note\": \"\" } }, \"n\": "
                + new string('9', 400) + " }");

            Console.WriteLine("Import cases: checked");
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
            try
            {
                ImportResult result = SessionStore.ParseImport(json);
                Check(!result.Ok, description + " (it was accepted instead)");
            }
            catch (Exception ex)
            {
                Fail(description + " (threw " + ex.GetType().Name + ")");
            }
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

            try
            {
                Check(ReadSetting(path) == false, "a missing settings file should mean off");

                File.WriteAllText(path, "{ not valid json", Encoding.UTF8);
                Check(ReadSetting(path) == false, "an unreadable settings file should mean off");

                File.WriteAllText(path, "{ \"autosaveAtStartup\": true }", Encoding.UTF8);
                Check(ReadSetting(path), "autosaveAtStartup true should mean on");

                File.WriteAllText(path, "{ \"autosaveAtStartup\": false }", Encoding.UTF8);
                Check(ReadSetting(path) == false, "autosaveAtStartup false should mean off");

                File.WriteAllText(path, "{ \"autosaveAtStartup\": \"yes\" }", Encoding.UTF8);
                Check(ReadSetting(path) == false,
                      "a setting that is not true or false should mean off");
            }
            finally
            {
                try { Directory.Delete(folder, true); } catch (Exception) { }
            }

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
        /// Reads a settings file at an arbitrary path, using the same logic as
        /// SessionStore but without needing the program folder.
        /// </summary>
        private static bool ReadSetting(string path)
        {
            try
            {
                if (!File.Exists(path)) return false;
                string text = File.ReadAllText(path, Encoding.UTF8);
                Dictionary<string, object> root = SimpleJson.AsObject(SimpleJson.Read(text));
                object value = SimpleJson.Get(root, "autosaveAtStartup");
                return value is bool && (bool)value;
            }
            catch (Exception)
            {
                return false;
            }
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
            Check(Categories.Names[0] == "Vacation" && Categories.Names[8] == "Misc",
                  "the category order should start at Vacation and end at Misc");

            Console.WriteLine("Colours and categories: checked");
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

        private static string Show(string text)
        {
            if (text == null) return "null";
            return "\"" + text.Replace("\n", "\\n").Replace("\t", "\\t") + "\"";
        }
    }
}
