// Decimal Time Calculator - C# edition (Windows, WinForms)
// File: src/SessionStore.cs
//
// The data behind the nine cards, plus everything that touches the disk:
// the shared JSON file format, the autosave folder, and the settings file.
//
// The file format is a hard contract. A file written by any edition must
// import into every other edition, so the shape below must not drift:
//
//   {
//     "app": "Decimal Time Calculator",
//     "version": "<APP_VERSION>",
//     "exportedAt": "2026-10-04T12:34:56.789Z",
//     "data": {
//       "Vacation": { "history": [ { "expr": "4.5 x 2", "value": "9.0" } ], "note": "text",
//                     "hours": "20.0" }
//     }
//   }
//
// History is newest first. The expression is stored as the user typed it.
// Import ignores "version" and "exportedAt", which is what lets files from
// v1.4 and v1.5 still load.
//
// "hours" is the number at the top of the window, as text. An empty string
// means none is set. Files from before v1.17 have no "hours" at all, which
// says nothing either way, so importing one leaves the number alone.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace DecimalTimeCalculator
{
    /// <summary>One logged line in a card's history.</summary>
    internal sealed class HistoryEntry
    {
        public string Expr;
        public string Value;

        public HistoryEntry(string expr, string value)
        {
            Expr = expr;
            Value = value;
        }
    }

    /// <summary>Everything that is saved for one category.</summary>
    internal sealed class CategoryState
    {
        public List<HistoryEntry> History = new List<HistoryEntry>();
        public string Note = string.Empty;

        /// <summary>
        /// The hours at the top of the window, such as "13.5". Empty when none
        /// are set. Null only on a state read from a file that does not say.
        /// </summary>
        public string Hours;
    }

    /// <summary>What a read of an import file produced.</summary>
    internal sealed class ImportResult
    {
        public string Error;
        public Dictionary<string, CategoryState> Found;

        /// <summary>
        /// True when the file held text the note box cannot store and the
        /// import left some of it out. The user is told, because a save that
        /// changes what someone typed without saying so is the one thing this
        /// program must never do.
        /// </summary>
        public bool TextWasChanged;

        public bool Ok
        {
            get { return Error == null; }
        }
    }

    internal static class SessionStore
    {
        // ---- Where things live ----

        /// <summary>The folder the .exe sits in. Everything is kept beside it.</summary>
        public static string ProgramFolder
        {
            get { return AppDomain.CurrentDomain.BaseDirectory; }
        }

        public static string AutosaveFolder
        {
            get { return Path.Combine(ProgramFolder, "Time Calculator Autosaves"); }
        }

        public static string SettingsPath
        {
            get { return Path.Combine(ProgramFolder, "Time Calculator Settings.json"); }
        }

        /// <summary>
        /// The start of the name of the file the startup write test makes.
        /// </summary>
        private const string WriteTestPrefix = "Time Calculator write test p";

        /// <summary>
        /// Whether the folder beside the program can actually be written to.
        /// Null when it can; the reason it cannot otherwise.
        ///
        /// Everything this program keeps - the session files, the autosave
        /// folder and the settings file - goes beside the .exe, and until now
        /// nothing established that this was possible. The first a user heard
        /// of it was a failure at the moment they first tried to keep their
        /// work, which is the worst possible time and, while the header label
        /// was a fixed width, a message they could not even read to the end.
        /// Someone who unzips the program into Program Files, onto a
        /// read-only share, or onto a memory stick with the write tab on hits
        /// exactly this (audit v2.0, finding V2-026).
        ///
        /// It is settled by WRITING, not by reading permissions. Effective
        /// access on Windows is the sum of group membership, inherited denials
        /// and whether the volume itself is read-only, and predicting all of
        /// that from an ACL is how a confident wrong answer gets made. A file
        /// that is created, written to, closed and deleted answers the only
        /// question being asked.
        /// </summary>
        public static string DescribeFolderProblem()
        {
            string folder = ProgramFolder;
            if (string.IsNullOrEmpty(folder))
            {
                return "The program's own folder could not be determined.";
            }

            string probe = Path.Combine(
                folder,
                WriteTestPrefix + ProcessId.ToString(CultureInfo.InvariantCulture) + ".tmp");

            try
            {
                if (!Directory.Exists(folder))
                {
                    return "The folder the program is in no longer exists.";
                }

                using (FileStream stream = new FileStream(
                    probe, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.WriteByte(0x20);
                }

                return null;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
            finally
            {
                // Best effort. If the write got as far as creating the file it
                // is litter, and the startup sweep collects a leftover a day
                // later by the name above.
                try { File.Delete(probe); }
                catch (Exception) { }
            }
        }

        /// <summary>
        /// The id of this running copy of the program. Read once: every call to
        /// Process.GetCurrentProcess allocates an object that needs disposing,
        /// and the answer cannot change while we are running.
        /// </summary>
        private static readonly int ProcessId = ReadProcessId();

        private static int ReadProcessId()
        {
            using (Process current = Process.GetCurrentProcess())
            {
                return current.Id;
            }
        }

        /// <summary>
        /// The session file name, including the process id of the copy that
        /// owns it.
        ///
        /// One file per session: the name is stamped when the app opens and the
        /// same file is overwritten for the rest of the session, so a day of
        /// work leaves one file per run rather than hundreds.
        ///
        /// The id is there because the timestamp alone is only accurate to the
        /// second. Two copies of the program opened within the same second
        /// produced the same name, and each then silently overwrote the
        /// other's work every time it saved. Windows never gives two running
        /// processes the same id, so adding it makes a collision impossible
        /// between copies running at once. An id can be reused after a process
        /// ends, but by then the timestamp differs.
        /// </summary>
        public static string SessionFileName(DateTime openedAt, int processId)
        {
            return "Time Calculator "
                   + openedAt.ToString("yyyy-MM-dd HHmmss", CultureInfo.InvariantCulture)
                   + " p" + processId.ToString(CultureInfo.InvariantCulture)
                   + ".json";
        }

        /// <summary>The session file name for this running copy.</summary>
        public static string SessionFileName(DateTime openedAt)
        {
            return SessionFileName(openedAt, ProcessId);
        }

        public static string SessionFilePath(DateTime openedAt)
        {
            return Path.Combine(AutosaveFolder, SessionFileName(openedAt));
        }

        /// <summary>The name offered in the Export History dialog.</summary>
        public static string SuggestedExportName()
        {
            return "decimal-time-calculator-"
                   + DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                   + ".json";
        }

        // ---- Writing ----

        /// <summary>Builds the JSON text for the current state of all nine cards.</summary>
        public static string BuildJson(Dictionary<string, CategoryState> state)
        {
            Dictionary<string, object> data = new Dictionary<string, object>(StringComparer.Ordinal);

            foreach (string name in Categories.Names)
            {
                CategoryState cat;
                if (!state.TryGetValue(name, out cat) || cat == null) cat = new CategoryState();

                List<object> history = new List<object>();
                foreach (HistoryEntry entry in cat.History)
                {
                    Dictionary<string, object> item = new Dictionary<string, object>(StringComparer.Ordinal);
                    item["expr"] = entry.Expr ?? string.Empty;
                    item["value"] = entry.Value ?? string.Empty;
                    history.Add(item);
                }

                Dictionary<string, object> block = new Dictionary<string, object>(StringComparer.Ordinal);
                block["history"] = history;
                block["note"] = cat.Note ?? string.Empty;
                block["hours"] = cat.Hours ?? string.Empty;

                data[name] = block;
            }

            Dictionary<string, object> root = new Dictionary<string, object>(StringComparer.Ordinal);
            root["app"] = AppInfo.AppName;
            root["version"] = AppInfo.AppVersion;
            root["exportedAt"] = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ",
                                                          CultureInfo.InvariantCulture);
            root["data"] = data;

            return SimpleJson.Write(root);
        }

        /// <summary>
        /// Writes the file. Written to a temporary name first and then moved into
        /// place, so a crash partway through cannot leave a half-written file
        /// where a good one used to be.
        /// </summary>
        public static void WriteFile(string path, string text)
        {
            string folder = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(folder) && !Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }

            // No byte order mark, so the other editions read the file cleanly.
            UTF8Encoding utf8NoBom = new UTF8Encoding(false);

            // The temporary name carries the process id, so two copies of the
            // program never share one. The session file already had the id in
            // its own name after the October fix, but the SETTINGS file does
            // not, so both copies were writing one
            // "Time Calculator Settings.json.tmp". Two copies toggling the
            // setting at the same moment could then fail with a sharing
            // violation, or one copy's half-written temp could be replaced into
            // place by the other, storing a value neither copy chose.
            string temp = path + "." + ProcessId.ToString(CultureInfo.InvariantCulture) + ".tmp";

            try
            {
                // Inside the try, not above it. The catch below deletes the
                // half-finished temp, and with this line outside it that
                // cleanup covered the move and the replace but not the write
                // that creates the file. A disk filling up or a removable drive
                // being pulled mid-write left a partial .tmp in the user's
                // autosave or export folder - the stale-temp fault the v1.10
                // changelog already claims to have fixed.
                File.WriteAllText(temp, text, utf8NoBom);

                PutIntoPlace(temp, path);
            }
            catch
            {
                // The save failed, so take the half-finished temporary file
                // with it. Left behind it clutters the autosave folder and
                // looks like a save that worked. Deleting it must not mask the
                // real error, hence the rethrow.
                //
                // The one exception: when there is no file at the destination,
                // this temp holds the ONLY copy of what the user just saved.
                // Deleting it then destroys the save outright, so it is kept.
                // A leftover file the user can rename by hand is better than
                // nothing at all, and the startup sweep clears it once a real
                // file is back in its place.
                try
                {
                    if (File.Exists(path)) File.Delete(temp);
                }
                catch (Exception) { }
                throw;
            }
        }

        // Two copies of the program writing one path collide for a few
        // milliseconds at a time: File.Replace fails with a sharing violation
        // while the other copy has the file open. Measured over 400 racing
        // writes, 115 failed outright. A few short retries turn nearly all of
        // those into successes, and neither the old file nor the new one is
        // ever left half written either way.
        private const int PlaceAttempts = 4;
        private const int PlaceRetryMs = 40;

        /// <summary>
        /// Moves the finished temporary file into its real name, retrying a
        /// few times through the brief collisions two running copies cause.
        /// </summary>
        private static void PutIntoPlace(string temp, string path)
        {
            IOException last = null;

            for (int attempt = 0; attempt < PlaceAttempts; attempt++)
            {
                if (attempt > 0) Thread.Sleep(PlaceRetryMs);

                try
                {
                    if (!File.Exists(path))
                    {
                        File.Move(temp, path);
                        return;
                    }

                    // Replace swaps the new file in as one operation. Deleting
                    // first and then moving would leave a moment where neither
                    // file is there, and a failure in that moment loses the
                    // previous save as well as the new one.
                    File.Replace(temp, path, null);
                    return;
                }
                catch (PlatformNotSupportedException)
                {
                    // This file system has no atomic replace at all - a FAT32
                    // stick, for one - so retrying can never help.
                    ReplaceByRename(temp, path);
                    return;
                }
                catch (IOException ex)
                {
                    // Nearly always the other copy of the program holding the
                    // file open for a moment. Worth another go.
                    last = ex;
                }
            }

            // Out of retries. The rename fallback is only any use when there
            // IS an old file to step aside; with nothing at the destination the
            // first move is all there was to try, and its own error is the one
            // worth reporting.
            if (!File.Exists(path)) throw last;

            ReplaceByRename(temp, path);
        }

        /// <summary>
        /// The fallback for a file system that has no File.Replace, or for a
        /// destination that would not let go.
        ///
        /// The old file is RENAMED aside, never deleted. Deleting it first and
        /// then moving - which is what this function used to do - leaves a
        /// moment with no good file anywhere, and a move that fails in that
        /// moment destroys the previous save as well as the new one. Worse, the
        /// caller's cleanup then deleted the replacement too, so both copies
        /// went. Renaming means the worst case leaves the old file under a .old
        /// name and the new one under .tmp: ugly, but nothing is lost.
        /// </summary>
        private static void ReplaceByRename(string temp, string path)
        {
            string aside = path + "." + ProcessId.ToString(CultureInfo.InvariantCulture) + ".old";

            try { File.Delete(aside); }
            catch (Exception) { }

            File.Move(path, aside);

            try
            {
                File.Move(temp, path);
            }
            catch
            {
                // Put the old file back, so a failure here leaves the user
                // exactly where they started rather than with nothing.
                try { File.Move(aside, path); }
                catch (Exception) { }
                throw;
            }

            try { File.Delete(aside); }
            catch (Exception) { }
        }

        /// <summary>
        /// Clears up the leftovers a failed or interrupted write can leave
        /// beside the program. Called once at startup; every failure is
        /// ignored, because tidying up must never stop the program opening.
        ///
        /// Two kinds of litter, neither of which anything else ever removed:
        /// a .tmp from a write that failed after the temp was created and
        /// could not then be deleted, and a .old from a rename fallback that
        /// did not finish. A ~RF......TMP, which File.Replace can leave behind
        /// in the autosave folder, is removed there only. Its name does not
        /// say which program made it, and that folder holds nothing but ours.
        ///
        /// Only files a day old or more are touched, so nothing another copy
        /// of the program is using right now is taken away from it.
        /// </summary>
        public static void SweepStaleTempFiles()
        {
            SweepFolder(ProgramFolder);
            SweepFolder(AutosaveFolder);
            SweepReplaceBackups(AutosaveFolder);
        }

        internal static void SweepFolder(string folder)
        {
            try
            {
                if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return;

                DateTime cutoff = DateTime.UtcNow.AddDays(-1);

                SweepOwnLeftovers(folder, ".tmp", cutoff);
                SweepOwnLeftovers(folder, ".old", cutoff);

                // The startup write test, if one was left behind by a crash
                // between creating it and deleting it. Named explicitly
                // because it deliberately does not carry the .<pid>.tmp shape
                // that DestinationOfLeftover recognises - it belongs to no real
                // file, and the loop above would have had to keep it.
                foreach (string file in Directory.GetFiles(folder, WriteTestPrefix + "*.tmp"))
                {
                    DeleteIfOlderThan(file, cutoff);
                }
            }
            catch (Exception) { }
        }

        private static void SweepReplaceBackups(string folder)
        {
            try
            {
                if (!Directory.Exists(folder)) return;
                foreach (string file in Directory.GetFiles(folder, "~RF*.TMP"))
                {
                    DeleteIfOlderThan(file, DateTime.UtcNow.AddDays(-1));
                }
            }
            catch (Exception) { }
        }

        /// <summary>
        /// Removes old leftovers with the given extension, and only ones this
        /// program made. The folder beside the .exe is an ordinary folder
        /// someone may keep other things in. This once deleted any day-old
        /// .tmp there, and after that was repaired, still any day-old .old.
        ///
        /// A leftover whose real file is missing is kept as well. It may be the
        /// only copy of that save, and WriteFile keeps it on purpose.
        /// </summary>
        private static void SweepOwnLeftovers(string folder, string extension, DateTime cutoff)
        {
            foreach (string file in Directory.GetFiles(folder, "*" + extension))
            {
                string destination = DestinationOfLeftover(file, extension);
                if (destination == null || !File.Exists(destination)) continue;
                DeleteIfOlderThan(file, cutoff);
            }
        }

        /// <summary>
        /// The real file a leftover belongs to, for a name this program made:
        /// "whatever.json.12345.tmp" gives "whatever.json". Null for any other
        /// file, which is then left alone.
        /// </summary>
        private static string DestinationOfLeftover(string file, string extension)
        {
            if (!file.EndsWith(extension, StringComparison.OrdinalIgnoreCase)) return null;

            string rest = file.Substring(0, file.Length - extension.Length);
            int dot = rest.LastIndexOf('.');
            if (dot < 0 || dot + 1 >= rest.Length) return null;

            for (int i = dot + 1; i < rest.Length; i++)
            {
                if (rest[i] < '0' || rest[i] > '9') return null;
            }

            string destination = rest.Substring(0, dot);
            return destination.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
                ? destination
                : null;
        }

        private static void DeleteIfOlderThan(string file, DateTime cutoff)
        {
            try
            {
                if (File.GetLastWriteTimeUtc(file) > cutoff) return;
                File.Delete(file);
            }
            catch (Exception) { }
        }

        // ---- Reading ----

        /// <summary>
        /// The text of a file to import. Throws DecoderFallbackException when
        /// the file is not UTF-8.
        ///
        /// A THROWING decoder, not Encoding.UTF8, which never fails: every byte
        /// it cannot make sense of becomes U+FFFD, the replacement character. A
        /// note written in Windows-1252, which an older Notepad still produces,
        /// was imported as "caf? ? na?ve" and reported as a success. The user's
        /// text was changed and nobody was told. Refusing the file is the
        /// honest answer.
        ///
        /// The bytes are decoded here and not by File.ReadAllText, which looks
        /// at the first few and quietly switches to UTF-16 or UTF-32. No other
        /// edition would read such a file.
        /// </summary>
        public static string ReadImportText(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            bool marked = bytes.Length >= 3
                          && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
            int start = marked ? 3 : 0;
            return new UTF8Encoding(false, true).GetString(bytes, start, bytes.Length - start);
        }

        /// <summary>
        /// Reads an export, a Save Now file, or an autosave file, including ones
        /// written by v1.4 and v1.5. Only well-formed history entries survive,
        /// capped at ten per category.
        /// </summary>
        public static ImportResult ParseImport(string text)
        {
            object parsed;
            try
            {
                parsed = SimpleJson.Read(text);
            }
            catch (JsonException)
            {
                return Fail("That file could not be read. Choose a file made by Export History or Save Now.");
            }

            Dictionary<string, object> root = SimpleJson.AsObject(parsed);
            Dictionary<string, object> src = SimpleJson.AsObject(SimpleJson.Get(root, "data"));

            if (src == null)
            {
                return Fail("That file is not a calculator file. Choose a file made by Export History or Save Now.");
            }

            Dictionary<string, CategoryState> found =
                new Dictionary<string, CategoryState>(StringComparer.Ordinal);

            bool textChanged = false;

            foreach (string name in Categories.Names)
            {
                object raw = SimpleJson.Get(src, name);
                if (raw == null) continue;

                Dictionary<string, object> block = SimpleJson.AsObject(raw);

                // An ARRAY counts as a category that is present in the file,
                // and it clears that category. That looks odd until you run
                // the reference engine: its filter is
                // "src[name] && typeof src[name] === 'object'", and in
                // JavaScript typeof [] IS "object", so an array passes, then
                // reads an absent history and an absent note. Skipping it here
                // instead - which is what this code used to do - would make one
                // file mean two different things in two editions, and the file
                // format is a contract shared by all of them.
                //
                // Everything else that is not an object is skipped, which also
                // matches: a string, a number or a boolean fails the reference's
                // typeof test, and null fails its truthiness test.
                if (block == null && !(raw is List<object>)) continue;

                CategoryState cat = new CategoryState();

                if (block != null)
                {
                    cat.History = CleanHistory(SimpleJson.Get(block, "history") as List<object>);
                    foreach (HistoryEntry entry in cat.History)
                    {
                        entry.Expr = KeepWhatTheBoxCanHold(entry.Expr, ref textChanged);
                        entry.Value = KeepWhatTheBoxCanHold(entry.Value, ref textChanged);
                    }

                    string note = SimpleJson.AsString(SimpleJson.Get(block, "note"));
                    cat.Note = KeepWhatTheBoxCanHold(note ?? string.Empty, ref textChanged);

                    // Anything that is not a number of hours is treated as
                    // though the file did not say, the same as an older file.
                    string hours;
                    string typed = SimpleJson.AsString(SimpleJson.Get(block, "hours"));
                    if (typed != null && TimeMath.ReadHours(typed, out hours) == null)
                    {
                        cat.Hours = hours;
                    }
                }

                found[name] = cat;
            }

            if (found.Count == 0)
            {
                return Fail("No matching categories were found in that file.");
            }

            return new ImportResult { Found = found, TextWasChanged = textChanged };
        }

        /// <summary>
        /// Takes out the one character a note box cannot hold.
        ///
        /// A Windows text box is a native control and takes a null-terminated
        /// string, so assigning text with a U+0000 in it silently throws away
        /// everything from that character on. The note then showed short while
        /// the saved state still held the whole thing, and the first keystroke
        /// in that box wrote the short version back over the user's own text -
        /// a save that changed what someone typed, which is exactly what the
        /// escaping of lone surrogates exists to prevent.
        ///
        /// The reader accepts \u0000 on purpose and hands it back unchanged, so
        /// the character does reach this program: Python's json.dumps writes it
        /// without complaint, and a note pasted from a broken source can carry
        /// one. It cannot be kept, so it is dropped HERE, once, where the user
        /// can be told about it, rather than silently later.
        /// </summary>
        public static string KeepWhatTheBoxCanHold(string text, ref bool changed)
        {
            if (string.IsNullOrEmpty(text)) return text ?? string.Empty;
            if (text.IndexOf('\0') < 0) return text;

            changed = true;
            return text.Replace("\0", string.Empty);
        }

        /// <summary>
        /// Keeps only entries that have both an expression and a value as text,
        /// and never more than ten.
        /// </summary>
        public static List<HistoryEntry> CleanHistory(List<object> list)
        {
            List<HistoryEntry> kept = new List<HistoryEntry>();
            if (list == null) return kept;

            foreach (object item in list)
            {
                Dictionary<string, object> entry = SimpleJson.AsObject(item);
                if (entry == null) continue;

                string expr = SimpleJson.AsString(SimpleJson.Get(entry, "expr"));
                string value = SimpleJson.AsString(SimpleJson.Get(entry, "value"));
                if (expr == null || value == null) continue;

                kept.Add(new HistoryEntry(expr, value));
                if (kept.Count >= Categories.MaxHistory) break;
            }

            return kept;
        }

        // ---- Settings ----

        /// <summary>
        /// Reads the autosave-at-startup setting. A missing or unreadable
        /// settings file means off, which is the safe default: the program
        /// writes nothing until the user asks it to.
        /// </summary>
        public static bool LoadAutosaveAtStartup()
        {
            return LoadAutosaveAtStartup(SettingsPath);
        }

        /// <summary>
        /// The same read, against a given path.
        ///
        /// It is split out so the tests can run THIS code rather than a copy of
        /// it. The settings test used to reimplement this logic against a temp
        /// file, because the no-argument version can only read the real
        /// settings file next to the program. The copy and the shipped function
        /// could have drifted apart without a single test failing.
        /// </summary>
        public static bool LoadAutosaveAtStartup(string path)
        {
            try
            {
                if (!File.Exists(path)) return false;

                string text = File.ReadAllText(path, Encoding.UTF8);
                Dictionary<string, object> root = SimpleJson.AsObject(SimpleJson.Read(text));
                object value = SimpleJson.Get(root, "autosaveAtStartup");

                if (value is bool) return (bool)value;
                return false;
            }
            catch (Exception)
            {
                // Any problem at all means off.
                return false;
            }
        }

        /// <summary>Writes the setting straight away, so it survives a crash.</summary>
        public static void SaveAutosaveAtStartup(bool on)
        {
            SaveAutosaveAtStartup(SettingsPath, on);
        }

        /// <summary>
        /// The same write, against a given path, so a test can write and read
        /// the setting back through the shipped code in a temp folder.
        /// </summary>
        public static void SaveAutosaveAtStartup(string path, bool on)
        {
            Dictionary<string, object> root = new Dictionary<string, object>(StringComparer.Ordinal);
            root["app"] = AppInfo.AppName;
            root["version"] = AppInfo.AppVersion;
            root["autosaveAtStartup"] = on;

            WriteFile(path, SimpleJson.Write(root));
        }

        private static ImportResult Fail(string message)
        {
            return new ImportResult { Error = message };
        }
    }
}
