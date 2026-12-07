// Decimal Time Calculator - C# edition (Windows, WinForms)
// Version: 1.11
// File: src/ClockTime.cs
//
// Reading and formatting a time of day, for the Tools > Time Calculator window.
//
// This is deliberately separate from both TimeMath and the window itself.
// TimeMath is the audited decimal-expression engine held to parity with the
// v1.5 reference, and a clock has nothing to do with that. Keeping the parser
// out of TimeCalculatorForm means it has no WinForms dependency, so it sits in
// the engine file list and the parity tests can exercise it without standing
// up a window.
//
// Nothing here converts to decimal time. The window asks
// TimeMath.MinutesToDecimalTime to do that, so the decimal box buckets exactly
// the way every total in the main window does.

using System;
using System.Globalization;

namespace DecimalTimeCalculator
{
    /// <summary>A time of day, held as minutes since midnight.</summary>
    internal sealed class ClockValue
    {
        public int MinutesSinceMidnight;

        /// <summary>
        /// Canonical 12-hour form, such as "02:24 pm". The hour is zero padded
        /// so a column of these lines up in the monospace history box.
        /// </summary>
        public string Display
        {
            get
            {
                int hour24 = MinutesSinceMidnight / 60;
                int minute = MinutesSinceMidnight % 60;

                string suffix = hour24 < 12 ? "am" : "pm";
                int hour12 = hour24 % 12;
                if (hour12 == 0) hour12 = 12;

                return hour12.ToString("00", CultureInfo.InvariantCulture)
                       + ":" + minute.ToString("00", CultureInfo.InvariantCulture)
                       + " " + suffix;
            }
        }
    }

    internal static class ClockTime
    {
        public const string ErrEmpty = "Enter a time.";
        public const string ErrShape = "Use a time like 10:47 am, 2:24 pm, or 14:13.";
        public const string ErrHour = "The hour must be 0 to 23.";
        public const string ErrMinute = "The minutes must be 00 to 59.";

        /// <summary>
        /// Reads "10:47 am", "2:24 pm", "14:13", "1413" or "947". Returns null
        /// and sets error when the text is not a time.
        ///
        /// A 24-hour time ignores any am or pm written after it, as asked. An
        /// hour of 13 to 23, or an hour of 0, can only be a 24-hour time, so
        /// that settles it on its own. A bare 1 to 12 with no suffix is read as
        /// the clock shows it, so "2:24" is twenty-four minutes past two in the
        /// morning; write "2:24 pm" for the afternoon.
        /// </summary>
        public static ClockValue Parse(string text, out string error)
        {
            error = null;

            if (text == null)
            {
                error = ErrEmpty;
                return null;
            }

            // Lower case, drop spaces, and drop the dots so a.m. and p.m. work
            // as well as am and pm.
            string s = text.Trim().ToLowerInvariant();
            s = s.Replace(" ", string.Empty).Replace(".", string.Empty);

            if (s.Length == 0)
            {
                error = ErrEmpty;
                return null;
            }

            bool sawAm = false;
            bool sawPm = false;

            if (s.EndsWith("am", StringComparison.Ordinal))
            {
                sawAm = true;
                s = s.Substring(0, s.Length - 2);
            }
            else if (s.EndsWith("pm", StringComparison.Ordinal))
            {
                sawPm = true;
                s = s.Substring(0, s.Length - 2);
            }
            else if (s.EndsWith("a", StringComparison.Ordinal))
            {
                sawAm = true;
                s = s.Substring(0, s.Length - 1);
            }
            else if (s.EndsWith("p", StringComparison.Ordinal))
            {
                sawPm = true;
                s = s.Substring(0, s.Length - 1);
            }

            if (s.Length == 0)
            {
                error = ErrShape;
                return null;
            }

            string hourText;
            string minuteText;

            int colon = s.IndexOf(':');
            if (colon >= 0)
            {
                hourText = s.Substring(0, colon);
                minuteText = s.Substring(colon + 1);

                // A second colon, as in 10:47:30, is not a time this takes.
                if (minuteText.IndexOf(':') >= 0)
                {
                    error = ErrShape;
                    return null;
                }
            }
            else if (s.Length == 3 || s.Length == 4)
            {
                // 947 is 9:47 and 1413 is 14:13.
                hourText = s.Substring(0, s.Length - 2);
                minuteText = s.Substring(s.Length - 2);
            }
            else
            {
                error = ErrShape;
                return null;
            }

            if (!AllAsciiDigits(hourText) || !AllAsciiDigits(minuteText)
                || hourText.Length == 0 || minuteText.Length == 0
                || hourText.Length > 2 || minuteText.Length != 2)
            {
                error = ErrShape;
                return null;
            }

            int hour;
            int minute;
            if (!int.TryParse(hourText, NumberStyles.None, CultureInfo.InvariantCulture, out hour)
                || !int.TryParse(minuteText, NumberStyles.None, CultureInfo.InvariantCulture, out minute))
            {
                error = ErrShape;
                return null;
            }

            if (hour > 23)
            {
                error = ErrHour;
                return null;
            }
            if (minute > 59)
            {
                error = ErrMinute;
                return null;
            }

            // An hour of 1 to 12 is the only case a suffix can change. Anything
            // else is already a 24-hour time, so am or pm is ignored.
            if (hour >= 1 && hour <= 12)
            {
                if (sawPm && hour < 12) hour += 12;
                else if (sawAm && hour == 12) hour = 0;
            }

            ClockValue value = new ClockValue();
            value.MinutesSinceMidnight = hour * 60 + minute;
            return value;
        }

        /// <summary>
        /// Spelled out rather than using the regex digit shorthand, which in
        /// .NET also matches non-ASCII digits. TimeMath notes the same trap.
        /// </summary>
        private static bool AllAsciiDigits(string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] < '0' || s[i] > '9') return false;
            }
            return true;
        }

        /// <summary>Formats a signed minute count as H:MM, or -H:MM.</summary>
        public static string FormatGap(int minutes)
        {
            string sign = minutes < 0 ? "-" : string.Empty;
            int abs = minutes < 0 ? -minutes : minutes;

            return sign
                   + (abs / 60).ToString(CultureInfo.InvariantCulture)
                   + ":" + (abs % 60).ToString("00", CultureInfo.InvariantCulture);
        }
    }
}
