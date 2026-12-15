// Decimal Time Calculator - C# edition (Windows, WinForms)
// File: src/TimeMath.cs
//
// The math engine, ported line by line from reference/time_calculator-v1.5.html.
// Every rule here exists because the HTML does it that way. Do not change
// anything in this file without changing the reference and every other edition
// at the same time.
//
// Three parity traps are handled on purpose:
//
// 1. Rounding. JavaScript Math.round is half-up. The C# Math.Round default is
//    banker's rounding, which would give different answers. RoundToMicro uses
//    floor(x * 1e6 + 0.5) / 1e6, which matches JavaScript for both signs.
// 2. Digits. In .NET, \d in a regular expression also matches non-ASCII
//    digits. The JavaScript \d does not. Every pattern here spells out [0-9].
// 3. Culture. A machine set to a comma decimal separator would read "4.6" as
//    46. Every parse and format call passes InvariantCulture.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace DecimalTimeCalculator
{
    /// <summary>One operand and the operator that introduced it.</summary>
    internal sealed class Step
    {
        public char Op;
        public string Text;
        public bool IsTime;
    }

    /// <summary>Result of bucketing a minute total back into decimal time.</summary>
    internal sealed class Bucket
    {
        public double DecimalValue;

        /// <summary>
        /// KEPT ON PURPOSE, though nothing in this edition reads it. The
        /// reference engine's bucket object has the same member, and the Rust
        /// and Python editions are ports of the same blueprint, so the shape is
        /// worth holding to even where one edition does not need every field.
        /// Do not delete it as dead code without deciding that for all three.
        /// </summary>
        public double Hours;

        /// <summary>Read by the parity tests, which check the bucketing directly.</summary>
        public int Tenth;

        public string MinuteRangeLabel;
    }

    internal sealed class ParseResult
    {
        public string Error;
        public List<Step> Steps;
    }

    internal sealed class EvalResult
    {
        public string Error;
        public double TotalMinutes;
        public Bucket Result;

        /// <summary>
        /// The parsed steps, carried through from ParseResult. Like
        /// Bucket.Hours, nothing in this edition reads it; it mirrors the
        /// reference object so all three editions keep one shape. The reference
        /// page used it to show the working. See the note on Bucket.Hours
        /// before removing either.
        /// </summary>
        public List<Step> Steps;

        public bool HasError
        {
            get { return Error != null; }
        }
    }

    internal static class TimeMath
    {
        private const double RoundScale = 1e6;

        // The JavaScript pattern is '(?:\d+\.?\d*|\.\d+)', with \d written out.
        //
        // Written here as [0-9]+(?:\.[0-9]*)? rather than the reference's
        // [0-9]+\.?[0-9]* . The two accept exactly the same text: digits, then
        // optionally a dot and more digits. The difference is that the
        // reference form is AMBIGUOUS. On a run of digits with no dot, "[0-9]+"
        // and "[0-9]*" can divide that run in any of n ways, and the choice
        // sits inside the outer "*" that repeats once per operand. When the
        // whole expression fails to match - which is exactly what a half-typed
        // expression does the moment the user types an operator - the engine
        // tries the combinations across every operand, and the cost grows
        // exponentially. Measured before this change: 163ms for 18 whole-hour
        // operands, 2.5s for 22, and 23s for 16 three-digit ones. All of it on
        // the UI thread, on every keystroke. The form below leaves the engine
        // no choice to make, so a failing match costs linear time.
        private const string NumberPattern = @"(?:[0-9]+(?:\.[0-9]*)?|\.[0-9]+)";

        // Defence in depth. The pattern above should never come close to this,
        // but these run on the UI thread and a frozen window is a bad way to
        // discover otherwise. A timeout is reported as the ordinary format
        // message rather than thrown at the user.
        private static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(2);

        private static readonly Regex ShapeRe =
            new Regex("^[+-]?" + NumberPattern + "(?:[-+*/][+-]?" + NumberPattern + ")*$",
                      RegexOptions.None, MatchTimeout);

        private static readonly Regex FirstRe =
            new Regex("^[+-]?" + NumberPattern, RegexOptions.None, MatchTimeout);

        private static readonly Regex StepRe =
            new Regex("([-+*/])([+-]?" + NumberPattern + ")", RegexOptions.None, MatchTimeout);

        // ---- Error messages (exact strings from the reference) ----

        public const string ErrEmpty = "Enter an expression.";
        public const string ErrShape = "Use numbers with + − × ÷ only, e.g. 4.6 - 3.7 + 4.6";
        public const string ErrTooManyDecimals = "Times take one digit after the decimal point, e.g. 4.6";
        public const string ErrNumberTooLarge = "That number looks too large.";
        public const string ErrDivideByZero = "Can't divide by zero.";
        public const string ErrResultTooLarge = "That result is too large.";

        /// <summary>
        /// Rounds to 6 decimal places the way JavaScript Math.round does, so the
        /// tiny floating point noise left by a divide is cleared off identically
        /// in every edition.
        /// </summary>
        public static double RoundToMicro(double value)
        {
            return Math.Floor(value * RoundScale + 0.5) / RoundScale;
        }

        /// <summary>
        /// True for exactly the characters the reference engine's /\s+/g strips,
        /// and nothing else.
        ///
        /// char.IsWhiteSpace is NOT the same set, and it differs in both
        /// directions. It is true for U+0085 (next line), which JavaScript's \s
        /// is not, so "4" U+0085 "6" had its separator removed here and read as
        /// 46.0 while the reference refused the expression - a silently
        /// different, wrong answer in the one place this program cannot afford
        /// one. And it is false for U+FEFF, which JavaScript's \s does match,
        /// so an expression carrying a stray byte order mark - which almost any
        /// copy out of a text file does - was refused here and accepted there.
        ///
        /// The set below is the ECMAScript definition: WhiteSpace plus
        /// LineTerminator. Rust's char::is_whitespace and Python's
        /// str.isspace() both have the U+0085 problem too, so every edition
        /// needs this list rather than its own language's idea of a space.
        /// </summary>
        public static bool IsExpressionSpace(char c)
        {
            switch (c)
            {
                case '\t':      // U+0009
                case '\n':      // U+000A
                case '\v':      // U+000B
                case '\f':      // U+000C
                case '\r':      // U+000D
                case ' ':       // U+0020
                case (char)0x00a0:  // no-break space
                case (char)0x1680:  // ogham space mark
                case (char)0x2028:  // line separator
                case (char)0x2029:  // paragraph separator
                case (char)0x202f:  // narrow no-break space
                case (char)0x205f:  // medium mathematical space
                case (char)0x3000:  // ideographic space
                case (char)0xfeff:  // zero width no-break space / byte order mark
                    return true;
                default:
                    // U+2000 to U+200A, the en/em quad family.
                    return c >= (char)0x2000 && c <= (char)0x200a;
            }
        }

        /// <summary>
        /// Strips whitespace, normalises the symbols people actually type, and
        /// drops trailing "=" signs.
        /// </summary>
        public static string CleanExpression(string expr)
        {
            if (string.IsNullOrEmpty(expr)) return string.Empty;

            StringBuilder sb = new StringBuilder(expr.Length);
            foreach (char raw in expr)
            {
                if (IsExpressionSpace(raw)) continue;

                char c = raw;
                if (c == '−') c = '-';                                  // Unicode minus
                else if (c == 'x' || c == 'X' || c == '×') c = '*';      // x, X, multiplication sign
                else if (c == '÷') c = '/';                             // division sign

                sb.Append(c);
            }

            int end = sb.Length;
            while (end > 0 && sb[end - 1] == '=') end--;
            return sb.ToString(0, end);
        }

        /// <summary>
        /// A decimal time such as "4.6" is 4 hours plus tenth-bucket 6, so
        /// 4 * 60 + 6 * 6 = 276 minutes. Read from the typed TEXT, never from a
        /// float, so ".9" and "0.9" are both exactly 54 minutes.
        /// </summary>
        public static double DecimalTimeToMinutes(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;

            bool negative = text[0] == '-';
            string body = (text[0] == '+' || text[0] == '-') ? text.Substring(1) : text;

            int dot = body.IndexOf('.');
            string whole = dot < 0 ? body : body.Substring(0, dot);
            string frac = dot < 0 ? string.Empty : body.Substring(dot + 1);

            // Parsed as a double, not an int, so an absurd number of digits
            // cannot overflow before the size check rejects it. TryParse for
            // the same reason as in ToNumber: on .NET Framework the throwing
            // overload would crash on a number of about 309 digits or more.
            double hours;
            if (whole.Length == 0)
            {
                hours = 0;
            }
            else if (!double.TryParse(whole, NumberStyles.None, CultureInfo.InvariantCulture, out hours))
            {
                hours = double.PositiveInfinity;
            }

            int tenths = frac.Length > 0 ? frac[0] - '0' : 0;

            double minutes = hours * 60 + tenths * 6;
            return negative ? -minutes : minutes;
        }

        /// <summary>
        /// Turns a minute total back into decimal time. Takes the sign off
        /// first, buckets the absolute value by flooring to the 6-minute block,
        /// then puts the sign back. That is why -3 minutes is 0.0 and not -0.1.
        /// </summary>
        public static Bucket MinutesToDecimalTime(double totalMinutes)
        {
            // Not-a-number and infinity are refused HERE rather than relied on
            // being refused by the caller. Evaluate does check IsFinite first,
            // so nothing in this edition reaches the next line with either -
            // but the arithmetic below is undefined for them and lies rather
            // than failing: (int)Math.Min(9, Math.Floor(NaN / 6)) is
            // int.MinValue, and the label then reported a confident "0–5 min".
            // This function is also the blueprint the Rust and Python editions
            // are written from, and in Python the same line raises instead. A
            // shared engine should not depend on its caller to stay defined.
            if (double.IsNaN(totalMinutes) || double.IsInfinity(totalMinutes))
            {
                totalMinutes = 0;
            }

            int sign = totalMinutes < 0 ? -1 : 1;

            double abs = RoundToMicro(Math.Abs(totalMinutes));
            double hours = Math.Floor(abs / 60);
            double remMinutes = abs - hours * 60;
            int tenth = (int)Math.Min(9, Math.Floor(remMinutes / 6));

            return new Bucket
            {
                DecimalValue = sign * (hours + tenth / 10.0),
                Hours = sign * hours,
                Tenth = tenth,
                MinuteRangeLabel = (tenth * 6).ToString(CultureInfo.InvariantCulture)
                                   + "–"
                                   + (tenth * 6 + 5).ToString(CultureInfo.InvariantCulture)
                                   + " min"
            };
        }

        /// <summary>
        /// Splits a chain such as "4.6 - 3.7 + 4.6 x 2 / 3" into steps and
        /// checks the size and decimal-place limits.
        /// </summary>
        public static ParseResult Parse(string expr)
        {
            string cleaned = CleanExpression(expr);
            if (cleaned.Length == 0) return Fail(ErrEmpty);

            try
            {
                if (!ShapeRe.IsMatch(cleaned)) return Fail(ErrShape);
            }
            catch (RegexMatchTimeoutException)
            {
                // Should be unreachable with the unambiguous pattern above.
                // If it ever happens, the user gets the format message rather
                // than an unhandled exception on the UI thread.
                return Fail(ErrShape);
            }

            string first = FirstRe.Match(cleaned).Value;
            string rest = cleaned.Substring(first.Length);

            List<Step> steps = new List<Step>();
            steps.Add(new Step { Op = '+', Text = first, IsTime = true });

            foreach (Match m in StepRe.Matches(rest))
            {
                char op = m.Groups[1].Value[0];
                steps.Add(new Step
                {
                    Op = op,
                    Text = m.Groups[2].Value,
                    IsTime = (op == '+' || op == '-')
                });
            }

            foreach (Step step in steps)
            {
                double value = Math.Abs(ToNumber(step.Text));

                if (step.IsTime)
                {
                    // "4." is fine. "4.65" is not.
                    int dot = step.Text.IndexOf('.');
                    if (dot >= 0 && step.Text.Length - dot - 1 > 1) return Fail(ErrTooManyDecimals);
                    if (value > 10000) return Fail(ErrNumberTooLarge);
                }
                else if (value > 100000)
                {
                    return Fail(ErrNumberTooLarge);
                }
            }

            return new ParseResult { Steps = steps };
        }

        /// <summary>
        /// Runs the chain strictly left to right, with no operator precedence.
        /// Plus and minus take a time. Multiply and divide take a plain number.
        /// Exact minutes are carried the whole way; only the final total is
        /// bucketed.
        /// </summary>
        public static EvalResult Evaluate(string expr)
        {
            ParseResult parsed = Parse(expr);
            if (parsed.Error != null) return new EvalResult { Error = parsed.Error };

            double total = 0;
            for (int i = 0; i < parsed.Steps.Count; i++)
            {
                Step step = parsed.Steps[i];

                if (step.IsTime)
                {
                    double mins = DecimalTimeToMinutes(step.Text);
                    if (i == 0 || step.Op == '+') total += mins;
                    else total -= mins;
                }
                else
                {
                    double n = ToNumber(step.Text);
                    if (step.Op == '/')
                    {
                        if (n == 0) return new EvalResult { Error = ErrDivideByZero };
                        total = total / n;
                    }
                    else
                    {
                        total = total * n;
                    }
                }
            }

            if (double.IsNaN(total) || double.IsInfinity(total) || Math.Abs(total) > 1e9)
            {
                return new EvalResult { Error = ErrResultTooLarge };
            }

            total = RoundToMicro(total);

            return new EvalResult
            {
                Steps = parsed.Steps,
                TotalMinutes = total,
                Result = MinutesToDecimalTime(total)
            };
        }

        /// <summary>The big number on the card. A negative zero shows as 0.0.</summary>
        public static string FormatDecimal(double value)
        {
            string sign = value < 0 ? "-" : string.Empty;
            double abs = Math.Abs(value);
            return sign + abs.ToString("0.0", CultureInfo.InvariantCulture);
        }

        /// <summary>The small line under the total.</summary>
        public static string BreakdownText(EvalResult evaluated)
        {
            double totalAbsMin = Math.Abs(evaluated.TotalMinutes);
            double h = Math.Floor(totalAbsMin / 60);
            double m = Math.Floor((totalAbsMin - h * 60) * 100 + 0.5) / 100;
            string sign = evaluated.TotalMinutes < 0 ? "-" : string.Empty;

            return "= " + sign
                   + h.ToString("0", CultureInfo.InvariantCulture) + "h "
                   + m.ToString("0.##", CultureInfo.InvariantCulture) + "m total • falls in "
                   + evaluated.Result.MinuteRangeLabel + " bucket";
        }

        /// <summary>
        /// The JavaScript Number() conversion for an operand, made safe for the
        /// forms the framework parser is fussy about (".9" and "4.").
        /// </summary>
        public static double ToNumber(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;

            string t = text;
            bool negative = false;
            if (t[0] == '+' || t[0] == '-')
            {
                negative = t[0] == '-';
                t = t.Substring(1);
            }
            if (t.Length == 0) return 0;

            if (t[0] == '.') t = "0" + t;
            if (t[t.Length - 1] == '.') t = t + "0";

            double value;
            if (!double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            {
                // A fourth parity trap. JavaScript turns a number too big for a
                // double into Infinity, and the size checks in Parse rely on
                // that: Infinity > 10000, so the user gets "That number looks
                // too large." On .NET Framework, double.Parse THROWS instead,
                // which crashed the program on a number of about 309 digits or
                // more. TryParse plus Infinity restores the reference
                // behaviour. The regex has already vetted the shape, so an
                // over-large value is the only way this can fail.
                value = double.PositiveInfinity;
            }

            return negative ? -value : value;
        }

        // ---- The hours at the top of the window ----
        //
        // Not part of the reference engine, which has no such thing. Every
        // edition has to give the same answers here too.

        public const string ErrOneNumber = "Type one number of hours, e.g. 20.0";

        /// <summary>
        /// Reads one number of hours, as typed in a box at the top of the
        /// window or found in a saved file. Returns null when it is good, with
        /// the number tidied to one decimal place, or the reason it is not.
        /// Nothing at all is good, and means no hours are set.
        /// </summary>
        public static string ReadHours(string text, out string hours)
        {
            hours = string.Empty;
            if (CleanExpression(text).Length == 0) return null;

            ParseResult parsed = Parse(text);
            if (parsed.Error == ErrShape) return ErrOneNumber;
            if (parsed.Error != null) return parsed.Error;
            if (parsed.Steps.Count != 1) return ErrOneNumber;

            hours = FormatDecimal(
                MinutesToDecimalTime(DecimalTimeToMinutes(parsed.Steps[0].Text)).DecimalValue);
            return null;
        }

        /// <summary>
        /// Compares the number a sum starts with to the hours at the top.
        /// Zero: it starts with them, so logging it changes them. Below zero:
        /// it starts lower, so it is an ordinary sum. Above zero: it starts
        /// with more than there is, which is refused.
        /// </summary>
        public static int CompareStartToHours(EvalResult evaluated, string hours)
        {
            return DecimalTimeToMinutes(evaluated.Steps[0].Text)
                .CompareTo(DecimalTimeToMinutes(hours));
        }

        private static ParseResult Fail(string message)
        {
            return new ParseResult { Error = message };
        }
    }
}
