// Decimal Time Calculator - C# edition (Windows, WinForms)
// File: src/Theme.cs
//
// Fonts and sizes.
//
// The reference is a web page, so every size in it is a CSS pixel: a pixel at
// 100% display scaling. Windows is often set to 125% or more, so every size in
// this program, fonts and positions alike, is written as a CSS pixel and goes
// through this file to become a real one. A size that skips Px looks right at
// 100% and is too small everywhere else.
//
// The program used to draw at 100% and let Windows stretch the picture. The
// text was soft, and a screen reader put its highlight where a control would
// have been without the stretching.
//
// The reference asks for IBM Plex Mono and IBM Plex Sans and then falls back to
// what the machine has. Nothing can be installed here, so Pick() walks the same
// kind of fallback list and takes the first family that is actually present.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DecimalTimeCalculator
{
    internal static class Theme
    {
        /// <summary>
        /// The height of a one-line label: the CSS size, or the font's own
        /// height where that is more. Windows rounds a font's height its own
        /// way, and at 175% it comes out taller than the size scaled up.
        /// </summary>
        public static int LineHeight(int cssPixels, Font font)
        {
            return Math.Max(Px(cssPixels), TextRenderer.MeasureText("Ag", font).Height);
        }

        private static string _sansName;
        private static string _monoName;

        private static readonly Dictionary<string, Font> _cache =
            new Dictionary<string, Font>(StringComparer.Ordinal);
        private static readonly object _cacheLock = new object();

        private static double _scale;
        private static double _screenDpi;

        /// <summary>The dots per inch Windows tells this process the screen has.</summary>
        private static double ScreenDpi
        {
            get
            {
                if (_screenDpi <= 0)
                {
                    using (Graphics screen = Graphics.FromHwnd(IntPtr.Zero))
                    {
                        _screenDpi = screen.DpiX;
                    }
                }
                return _screenDpi;
            }
        }

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        /// <summary>
        /// Tells Windows this program does its own scaling. It only counts
        /// before the first window is made, so Program.Main calls it first.
        /// </summary>
        public static void TakeOverScaling()
        {
            SetProcessDPIAware();
        }

        /// <summary>
        /// The display scaling this process has to draw for: 1.25 at 125%. It
        /// is 1 in a process that left the scaling to Windows, which the tests
        /// and the figure probe both do. A test may set it.
        /// </summary>
        internal static double Scale
        {
            get
            {
                if (_scale <= 0) _scale = ScreenDpi / 96.0;
                return _scale;
            }
            set { _scale = value; }
        }

        /// <summary>A CSS pixel length in real pixels. Half rounds up.</summary>
        public static int Px(int cssPixels)
        {
            return (int)Math.Floor(cssPixels * Scale + 0.5);
        }

        public static string SansName
        {
            get
            {
                if (_sansName == null)
                {
                    _sansName = Pick(new[] { "IBM Plex Sans", "Segoe UI", "Tahoma" }, "Microsoft Sans Serif");
                }
                return _sansName;
            }
        }

        public static string MonoName
        {
            get
            {
                if (_monoName == null)
                {
                    _monoName = Pick(new[] { "IBM Plex Mono", "Consolas", "Lucida Console" }, "Courier New");
                }
                return _monoName;
            }
        }

        public static Font Sans(double cssPixels)
        {
            return Get(SansName, cssPixels, FontStyle.Regular);
        }

        public static Font SansBold(double cssPixels)
        {
            return Get(SansName, cssPixels, FontStyle.Bold);
        }

        public static Font SansUnderline(double cssPixels)
        {
            return Get(SansName, cssPixels, FontStyle.Underline);
        }

        public static Font Mono(double cssPixels)
        {
            return Get(MonoName, cssPixels, FontStyle.Regular);
        }

        public static Font MonoBold(double cssPixels)
        {
            return Get(MonoName, cssPixels, FontStyle.Bold);
        }

        /// <summary>
        /// Hands out a SHARED font for a family, size and style, making it the
        /// first time it is asked for.
        ///
        /// A Font holds a GDI handle and is IDisposable, and Control.Dispose
        /// does NOT dispose the font assigned to Control.Font - the framework
        /// leaves that to whoever owns it, because one font is usually shared
        /// between controls. Nothing in this program disposed one, and the two
        /// Help dialogs are built afresh on every menu click: the reference
        /// table alone makes about two dozen fonts each time it opens. Fifty
        /// openings left well over a thousand handles for the finaliser.
        ///
        /// Caching them makes the count fixed instead: about a dozen distinct
        /// fonts for the life of the program, however many times a dialog is
        /// opened. They are deliberately never disposed. A process-lifetime
        /// cache of a dozen handles is released by Windows when the program
        /// exits, and disposing one would pull it out from under every control
        /// still using it.
        ///
        /// THEREFORE: no caller may dispose a font from Theme. Nothing does
        /// today. A caller that needs its own font should construct it.
        /// </summary>
        private static Font Get(string family, double cssPixels, FontStyle style)
        {
            // Keyed on the three things that identify the font.
            //
            // Points, because a font given in pixels rounds the half sizes
            // used here the other way and some of the text changes shape.
            // Windows scales points by itself, so unless a test has set Scale
            // this comes to 0.75 of the CSS size at any scaling.
            float points = (float)(cssPixels * 0.75 * Scale * 96.0 / ScreenDpi);
            string key = family + "|"
                         + points.ToString("R", CultureInfo.InvariantCulture) + "|"
                         + ((int)style).ToString(CultureInfo.InvariantCulture);

            // The UI thread is the only caller - every call site is a control
            // being built - but the lock costs nothing at this call rate and
            // means a future background use cannot corrupt the dictionary.
            lock (_cacheLock)
            {
                Font cached;
                if (_cache.TryGetValue(key, out cached)) return cached;

                Font made = new Font(family, points, style, GraphicsUnit.Point);
                _cache[key] = made;
                return made;
            }
        }

        /// <summary>
        /// Returns the first installed family from the list, or the fallback when
        /// none of them are present.
        /// </summary>
        private static string Pick(string[] wanted, string fallback)
        {
            try
            {
                using (InstalledFontCollection installed = new InstalledFontCollection())
                {
                    FontFamily[] families = installed.Families;
                    foreach (string name in wanted)
                    {
                        foreach (FontFamily family in families)
                        {
                            if (string.Equals(family.Name, name, StringComparison.OrdinalIgnoreCase))
                            {
                                return name;
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Font enumeration can fail on a locked-down machine. The
                // fallback below is always available.
            }

            return fallback;
        }
    }
}
