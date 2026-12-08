// Decimal Time Calculator - C# edition (Windows, WinForms)
// File: src/SimpleJson.cs
//
// A very small JSON reader and writer.
//
// Why hand-written: .NET Framework 4.8 has no built-in JSON support, and a
// NuGet library such as Newtonsoft.Json would put a second DLL next to the
// program. The rule for this project is one .exe with nothing to install, so
// the few hundred lines below replace the dependency.
//
// Scope is deliberately narrow. It reads and writes the session file format and
// nothing more. Reading produces plain objects:
//
//   object   -> Dictionary<string, object>
//   array    -> List<object>
//   string   -> string
//   number   -> double
//   true     -> bool
//   null     -> null
//
// Anything malformed throws JsonException, which the caller turns into a
// friendly message.
//
// Two choices the JSON specification leaves open, written down here so every
// edition makes the SAME one. A file has to mean the same thing to all three.
//
//  - A REPEATED KEY in one object: the last occurrence wins. So
//    { "note": "a", "note": "b" } reads as "b". The specification allows any
//    behaviour here, including refusing the file.
//  - A \u ESCAPE must be exactly four hexadecimal digits. No whitespace, no
//    sign, no shorter run. An escape holding a lone half of a character is
//    accepted on purpose and returned unchanged, which is what lets a note
//    round trip exactly; see the note on the writer.
//  - A BYTE ORDER MARK at the start of the file is skipped, which strict JSON
//    does not allow. Deliberate, and required of every edition: the file is
//    always written without one, but an editor the user opened it in may have
//    added one and the file still has to load.
//
// Beyond those three the reader is STRICT, and deliberately so. It used to
// accept "+5", "05", ".5", "5." and raw control characters inside strings,
// none of which is JSON. A reader that takes more than the specification
// allows accepts files that the other editions then refuse, which is the exact
// opposite of what a shared file format is for. The December 2026 audit
// measured nine such divergences against JSON.parse; they are closed.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace DecimalTimeCalculator
{
    internal sealed class JsonException : Exception
    {
        public JsonException(string message) : base(message) { }
    }

    internal static class SimpleJson
    {
        // The reader calls itself for each nested value, so a file nested
        // thousands of levels deep would run the call stack out. A
        // StackOverflowException cannot be caught in .NET: the process dies on
        // the spot, taking any unsaved work with it. This cap turns that into
        // an ordinary refusal message. The session file format is four levels
        // deep, so 200 is far more than any real file needs.
        private const int MaxDepth = 200;

        // ---- Writing ----

        /// <summary>Writes a value as JSON with two-space indenting.</summary>
        public static string Write(object value)
        {
            StringBuilder sb = new StringBuilder();
            WriteValue(sb, value, 0);
            return sb.ToString();
        }

        private static void WriteValue(StringBuilder sb, object value, int depth)
        {
            if (value == null)
            {
                sb.Append("null");
                return;
            }

            Dictionary<string, object> obj = value as Dictionary<string, object>;
            if (obj != null)
            {
                WriteObject(sb, obj, depth);
                return;
            }

            List<object> arr = value as List<object>;
            if (arr != null)
            {
                WriteArray(sb, arr, depth);
                return;
            }

            if (value is string)
            {
                WriteString(sb, (string)value);
                return;
            }

            if (value is bool)
            {
                sb.Append((bool)value ? "true" : "false");
                return;
            }

            if (value is double || value is int || value is long)
            {
                double d = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                // "R" keeps the shortest round-trippable form, and the
                // invariant culture keeps the separator a dot on every machine.
                sb.Append(d.ToString("R", CultureInfo.InvariantCulture));
                return;
            }

            // Anything else is written as its text, which keeps the writer from
            // ever producing invalid JSON.
            WriteString(sb, Convert.ToString(value, CultureInfo.InvariantCulture));
        }

        private static void WriteObject(StringBuilder sb, Dictionary<string, object> obj, int depth)
        {
            if (obj.Count == 0)
            {
                sb.Append("{}");
                return;
            }

            sb.Append("{\n");
            int i = 0;
            foreach (KeyValuePair<string, object> pair in obj)
            {
                Indent(sb, depth + 1);
                WriteString(sb, pair.Key);
                sb.Append(": ");
                WriteValue(sb, pair.Value, depth + 1);
                if (++i < obj.Count) sb.Append(',');
                sb.Append('\n');
            }
            Indent(sb, depth);
            sb.Append('}');
        }

        private static void WriteArray(StringBuilder sb, List<object> arr, int depth)
        {
            if (arr.Count == 0)
            {
                sb.Append("[]");
                return;
            }

            sb.Append("[\n");
            for (int i = 0; i < arr.Count; i++)
            {
                Indent(sb, depth + 1);
                WriteValue(sb, arr[i], depth + 1);
                if (i < arr.Count - 1) sb.Append(',');
                sb.Append('\n');
            }
            Indent(sb, depth);
            sb.Append(']');
        }

        private static void Indent(StringBuilder sb, int depth)
        {
            sb.Append(' ', depth * 2);
        }

        private static void WriteString(StringBuilder sb, string text)
        {
            sb.Append('"');
            if (text != null)
            {
                for (int i = 0; i < text.Length; i++)
                {
                    char c = text[i];
                    switch (c)
                    {
                        case '"': sb.Append("\\\""); break;
                        case '\\': sb.Append("\\\\"); break;
                        case '\b': sb.Append("\\b"); break;
                        case '\f': sb.Append("\\f"); break;
                        case '\n': sb.Append("\\n"); break;
                        case '\r': sb.Append("\\r"); break;
                        case '\t': sb.Append("\\t"); break;
                        default:
                            if (c < ' ' || IsUnpairedSurrogate(text, i))
                            {
                                AppendEscape(sb, c);
                            }
                            else
                            {
                                sb.Append(c);
                            }
                            break;
                    }
                }
            }
            sb.Append('"');
        }

        /// <summary>
        /// True when the character at this position is half of a character
        /// whose other half is missing.
        ///
        /// Text like that cannot be written as UTF-8. Left alone, the encoder
        /// quietly swaps it for the replacement character and the note comes
        /// back changed, which is the one thing a save must never do. Escaping
        /// it keeps the exact value, and our reader puts it back as it was.
        /// A properly paired character, such as an emoji, is not touched and
        /// still goes into the file as ordinary readable text.
        /// </summary>
        private static bool IsUnpairedSurrogate(string text, int index)
        {
            char c = text[index];

            if (char.IsHighSurrogate(c))
            {
                return index + 1 >= text.Length || !char.IsLowSurrogate(text[index + 1]);
            }

            if (char.IsLowSurrogate(c))
            {
                return index == 0 || !char.IsHighSurrogate(text[index - 1]);
            }

            return false;
        }

        private static void AppendEscape(StringBuilder sb, char c)
        {
            sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
        }

        // ---- Reading ----

        /// <summary>Parses JSON text. Throws JsonException on anything malformed.</summary>
        public static object Read(string text)
        {
            if (text == null) throw new JsonException("There was nothing to read.");

            int pos = 0;
            // A byte order mark at the front of a file is not part of the JSON,
            // and strict JSON refuses a file that starts with one. Skipping it
            // is a DELIBERATE divergence, written into the shared file format:
            // every edition writes UTF-8 with no mark but must read one if it
            // finds it anyway, because an editor the user opened the file in may
            // have put it there. It is the one place this reader is on purpose
            // more forgiving than the specification.
            if (text.Length > 0 && text[0] == '﻿') pos = 1;

            SkipSpace(text, ref pos);
            object value = ReadValue(text, ref pos, 0);
            SkipSpace(text, ref pos);

            if (pos != text.Length) throw new JsonException("There is extra text after the JSON.");
            return value;
        }

        private static object ReadValue(string s, ref int pos, int depth)
        {
            if (pos >= s.Length) throw new JsonException("The JSON ended too early.");

            // ">=", not ">". The top-level value arrives at depth 0, so the
            // old test allowed 201 levels while this file, CLAUDE.md and the
            // README all say the cap is 200. A file sitting exactly on the
            // boundary has to be accepted or refused by every edition alike,
            // and the editions are written from those documents.
            if (depth >= MaxDepth) throw new JsonException("That file is nested too deeply to read.");

            char c = s[pos];
            switch (c)
            {
                case '{': return ReadObject(s, ref pos, depth);
                case '[': return ReadArray(s, ref pos, depth);
                case '"': return ReadString(s, ref pos);
                case 't': Expect(s, ref pos, "true"); return true;
                case 'f': Expect(s, ref pos, "false"); return false;
                case 'n': Expect(s, ref pos, "null"); return null;
                default: return ReadNumber(s, ref pos);
            }
        }

        private static Dictionary<string, object> ReadObject(string s, ref int pos, int depth)
        {
            Dictionary<string, object> obj = new Dictionary<string, object>(StringComparer.Ordinal);
            pos++; // past '{'
            SkipSpace(s, ref pos);

            if (pos < s.Length && s[pos] == '}') { pos++; return obj; }

            while (true)
            {
                SkipSpace(s, ref pos);
                if (pos >= s.Length || s[pos] != '"') throw new JsonException("A property name was expected.");

                string key = ReadString(s, ref pos);
                SkipSpace(s, ref pos);

                if (pos >= s.Length || s[pos] != ':') throw new JsonException("A colon was expected.");
                pos++;

                SkipSpace(s, ref pos);

                // An indexer assignment, so a repeated key takes the LAST
                // occurrence rather than throwing or keeping the first. That is
                // a deliberate choice, recorded in the file header, because
                // every edition has to resolve it the same way for a file to
                // mean one thing.
                obj[key] = ReadValue(s, ref pos, depth + 1);
                SkipSpace(s, ref pos);

                if (pos >= s.Length) throw new JsonException("The JSON ended inside an object.");
                if (s[pos] == ',') { pos++; continue; }
                if (s[pos] == '}') { pos++; return obj; }
                throw new JsonException("A comma or closing brace was expected.");
            }
        }

        private static List<object> ReadArray(string s, ref int pos, int depth)
        {
            List<object> list = new List<object>();
            pos++; // past '['
            SkipSpace(s, ref pos);

            if (pos < s.Length && s[pos] == ']') { pos++; return list; }

            while (true)
            {
                SkipSpace(s, ref pos);
                list.Add(ReadValue(s, ref pos, depth + 1));
                SkipSpace(s, ref pos);

                if (pos >= s.Length) throw new JsonException("The JSON ended inside an array.");
                if (s[pos] == ',') { pos++; continue; }
                if (s[pos] == ']') { pos++; return list; }
                throw new JsonException("A comma or closing bracket was expected.");
            }
        }

        private static string ReadString(string s, ref int pos)
        {
            pos++; // past opening quote
            StringBuilder sb = new StringBuilder();

            while (true)
            {
                if (pos >= s.Length) throw new JsonException("A text value was never closed.");

                char c = s[pos++];
                if (c == '"') return sb.ToString();

                if (c != '\\')
                {
                    // A raw control character is not allowed inside a JSON
                    // string; it has to be escaped. This reader used to take
                    // them, which made it accept files a standard reader in
                    // another edition refuses - the same one-way leniency as
                    // the number grammar. An ESCAPED one is still accepted and
                    // returned unchanged, which is what keeps a note's exact
                    // bytes intact.
                    if (c < ' ') throw new JsonException("A text value held a control character.");

                    sb.Append(c);
                    continue;
                }

                if (pos >= s.Length) throw new JsonException("A text value ended with a backslash.");
                char esc = s[pos++];
                switch (esc)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        if (pos + 4 > s.Length) throw new JsonException("A \\u escape was cut short.");

                        // The four digits are checked one at a time rather than
                        // handed to int.TryParse with NumberStyles.HexNumber.
                        // That style quietly includes AllowLeadingWhite and
                        // AllowTrailingWhite, so "\u 041" was accepted as the
                        // letter A. The file format is a contract shared with
                        // the other editions, and a reader that takes malformed
                        // escapes accepts files the stricter editions refuse,
                        // which is the opposite of what the contract is for.
                        int code = 0;
                        for (int k = 0; k < 4; k++)
                        {
                            int digit = HexDigit(s[pos + k]);
                            if (digit < 0) throw new JsonException("A \\u escape was not valid.");
                            code = code * 16 + digit;
                        }

                        sb.Append((char)code);
                        pos += 4;
                        break;
                    default:
                        throw new JsonException("An unknown backslash escape was found.");
                }
            }
        }

        /// <summary>
        /// The value of one hexadecimal digit, or -1 if the character is not
        /// one. Spelled out rather than using a parser or char.IsDigit, both of
        /// which accept more than the four characters a \u escape allows.
        /// </summary>
        private static int HexDigit(char c)
        {
            if (c >= '0' && c <= '9') return c - '0';
            if (c >= 'a' && c <= 'f') return c - 'a' + 10;
            if (c >= 'A' && c <= 'F') return c - 'A' + 10;
            return -1;
        }

        /// <summary>
        /// Reads a number, holding to the JSON grammar exactly:
        ///
        ///   -? ( 0 | [1-9][0-9]* ) ( "." [0-9]+ )? ( [eE] [+-]? [0-9]+ )?
        ///
        /// It used to take any run of digits, dots, signs and e's and hand the
        /// lot to double.TryParse, which accepted "+5", "05", ".5" and "5." -
        /// none of them JSON. That leniency is a one-way valve: a file this
        /// reader accepts is then refused by a standard reader in Rust or
        /// Python, and the file format is supposed to mean one thing in every
        /// edition. Being the loose one is not a kindness.
        ///
        /// A number too big for a double becomes infinity rather than an error,
        /// which is what JSON.parse in the reference engine does with 1e999.
        /// </summary>
        private static double ReadNumber(string s, ref int pos)
        {
            int start = pos;

            if (pos < s.Length && s[pos] == '-') pos++;

            // An integer part is required, and a leading zero may not be
            // followed by more digits.
            if (pos >= s.Length || !IsDigit(s[pos])) throw new JsonException("A number could not be read.");
            if (s[pos] == '0')
            {
                pos++;
                if (pos < s.Length && IsDigit(s[pos])) throw new JsonException("A number could not be read.");
            }
            else
            {
                while (pos < s.Length && IsDigit(s[pos])) pos++;
            }

            if (pos < s.Length && s[pos] == '.')
            {
                pos++;
                if (pos >= s.Length || !IsDigit(s[pos])) throw new JsonException("A number could not be read.");
                while (pos < s.Length && IsDigit(s[pos])) pos++;
            }

            if (pos < s.Length && (s[pos] == 'e' || s[pos] == 'E'))
            {
                pos++;
                if (pos < s.Length && (s[pos] == '+' || s[pos] == '-')) pos++;
                if (pos >= s.Length || !IsDigit(s[pos])) throw new JsonException("A number could not be read.");
                while (pos < s.Length && IsDigit(s[pos])) pos++;
            }

            string text = s.Substring(start, pos - start);
            double value;
            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            {
                // The text is valid JSON and simply will not fit in a double,
                // so it is out of range rather than malformed. JavaScript gives
                // Infinity here and the reference engine imports the file, so
                // this edition must too.
                return text.Length > 0 && text[0] == '-'
                    ? double.NegativeInfinity
                    : double.PositiveInfinity;
            }
            return value;
        }

        /// <summary>
        /// Spelled out rather than using char.IsDigit, which in .NET also
        /// matches digits from other scripts. JSON allows 0-9 and nothing else,
        /// and the same trap has already bitten the expression validator.
        /// </summary>
        private static bool IsDigit(char c)
        {
            return c >= '0' && c <= '9';
        }

        private static void Expect(string s, ref int pos, string word)
        {
            if (pos + word.Length > s.Length || string.CompareOrdinal(s, pos, word, 0, word.Length) != 0)
            {
                throw new JsonException("An unexpected value was found.");
            }
            pos += word.Length;
        }

        private static void SkipSpace(string s, ref int pos)
        {
            while (pos < s.Length)
            {
                char c = s[pos];
                if (c == ' ' || c == '\t' || c == '\n' || c == '\r') pos++;
                else break;
            }
        }

        // ---- Small helpers the rest of the program uses ----

        public static Dictionary<string, object> AsObject(object value)
        {
            return value as Dictionary<string, object>;
        }

        public static string AsString(object value)
        {
            return value as string;
        }

        /// <summary>Reads one property, or null when it is missing.</summary>
        public static object Get(Dictionary<string, object> obj, string key)
        {
            if (obj == null) return null;
            object value;
            return obj.TryGetValue(key, out value) ? value : null;
        }
    }
}
