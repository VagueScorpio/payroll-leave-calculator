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
//     "version": "1.14",
//     "exportedAt": "2026-10-04T12:34:56.789Z",
//     "data": {
//       "Vacation": { "history": [ { "expr": "4.5 x 2", "value": "9.0" } ], "note": "text" }
//     }
//   }
//
// History is newest first. The expression is stored as the user typed it.
// Import ignores "version" and "exportedAt", which is what lets files from
// v1.4 and v1.5 still load.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;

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
    }

    /// <summary>What a read of an import file produced.</summary>
    internal sealed class ImportResult
    {
        public string Error;
        public Dictionary<string, CategoryState> Found;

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

                if (!File.Exists(path))
                {
                    File.Move(temp, path);
                    return;
                }

                // Replace swaps the new file in as one operation. Deleting
                // first and then moving would leave a moment where neither
                // file is there, and a failure in that moment loses the
                // previous save as well as the new one. Replace is not
                // available on every file system, so the old way is kept as a
                // fallback.
                try
                {
                    File.Replace(temp, path, null);
                }
                catch (PlatformNotSupportedException) { DeleteThenMove(temp, path); }
                catch (IOException) { DeleteThenMove(temp, path); }
            }
            catch
            {
                // The save failed, so take the half-finished temporary file
                // with it. Left behind it clutters the autosave folder and
                // looks like a save that worked. Deleting it must not mask the
                // real error, hence the rethrow.
                try { File.Delete(temp); }
                catch (Exception) { }
                throw;
            }
        }

        /// <summary>
        /// The fallback for a file system that has no File.Replace: take the
        /// old file away, then move the new one into place. Both catch blocks
        /// above need it, and C# 5 has no multi-type catch to let one block
        /// serve both.
        /// </summary>
        private static void DeleteThenMove(string temp, string path)
        {
            File.Delete(path);
            File.Move(temp, path);
        }

        // ---- Reading ----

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

            foreach (string name in Categories.Names)
            {
                Dictionary<string, object> block = SimpleJson.AsObject(SimpleJson.Get(src, name));
                if (block == null) continue;

                CategoryState cat = new CategoryState();
                cat.History = CleanHistory(SimpleJson.Get(block, "history") as List<object>);

                string note = SimpleJson.AsString(SimpleJson.Get(block, "note"));
                cat.Note = note ?? string.Empty;

                found[name] = cat;
            }

            if (found.Count == 0)
            {
                return Fail("No matching categories were found in that file.");
            }

            return new ImportResult { Found = found };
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
