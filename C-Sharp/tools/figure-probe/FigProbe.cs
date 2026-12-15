// Decimal Time Calculator - C# edition (Windows, WinForms)
// File: tools/figure-probe/FigProbe.cs
//
// Captures the nine screenshots the user manual uses. Run it from
// capture_figures.bat, which compiles it against the edition's own source and
// writes the images straight into manual-figures\ at the repository root.
//
// This is a development tool. It is not part of the program, it ships with
// nothing, and neither build script compiles it: the app project takes
// src\**\*.cs only, and the fallback script names its sources one at a time.
//
// WHY THIS EXISTS, rather than someone pressing Print Screen
//
//   A screen grab catches whatever window is lying on top of the app. One
//   earlier attempt caught the editor window over it. PrintWindow instead
//   asks the window to draw itself, so nothing can get in the way and no
//   window has to be moved or minimised first.
//
//   Driving the running app to set each shot up does not work on this
//   machine. The app resolver does not match the executable's name, and
//   keystrokes sent from a background PowerShell are swallowed by the Windows
//   foreground lock, so menus never open. This builds the real forms from the
//   real source instead and sets their state directly, which exercises the
//   actual layout code and gives numbers rather than impressions.
//
// TWO TRAPS, both of which have cost time before
//
//   The process must stay DPI-UNAWARE. csc.exe writes no application
//   manifest, so an .exe built by capture_figures.bat is unaware by default.
//   Do not add one. A DPI-aware process gets physical pixels back from
//   GetWindowRect while this DPI-unaware app still draws at logical size,
//   which leaves black slack down the side of every bitmap.
//
//   PrintWindow leaves anything it did not draw as pure black, so every
//   capture is trimmed of black edges afterwards. That also removes the
//   invisible resize border Windows keeps outside a sizable window, which is
//   why a trimmed main window is a few pixels smaller than GetWindowRect
//   claims.
//
// WHAT THE DEMO STATE IS FOR
//
//   Three cards are filled in so the figures show the program doing
//   something: Vacation with hours at the top and a sum that has changed
//   them, HIL showing a negative total, SLS showing an error, CTO with hours
//   and nothing else. New at v1.17, with the hours. Changing them means every figure in
//   the manual changes, so leave them alone unless the manual changes too.

using System;
using System.Collections;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DecimalTimeCalculator.FigProbe
{
    internal static class FigProbe
    {
        [DllImport("user32.dll")]
        private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);

        // Stops the text caret blinking into a figure.
        //
        // The caret is a 1px black bar in whichever text box has focus, and
        // it blinks, so whether it lands in a capture is a coin toss. That
        // makes the pixel-by-pixel comparison between releases - which is the
        // whole reason this tool exists - report a difference that is not a
        // difference. It cost a real investigation at v1.15: fig-card.png and
        // fig-negative-and-error.png each came back 19 pixels different from
        // v1.14 on a release that had not touched the card, and all 19 were
        // one column of the caret at x=13.
        //
        // HideCaret is per-window and only works from the thread that owns
        // it, which this is. It has to be called after the window is shown,
        // because showing it creates the caret.
        [DllImport("user32.dll")]
        private static extern bool HideCaret(IntPtr hwnd);

        [DllImport("dwmapi.dll")]
        private static extern int DwmFlush();

        // PW_RENDERFULLCONTENT. Without it a window that paints through a
        // compositor comes back blank.
        private const uint RenderFullContent = 2;

        private const BindingFlags Hidden =
            BindingFlags.Instance | BindingFlags.NonPublic;

        // Far enough off-screen that no part of a window is ever visible,
        // on any arrangement of monitors.
        private static readonly Point OffScreen = new Point(-30000, -30000);

        // The size the published figures were taken at. Pinned rather than
        // left to the screen the probe happens to run on, so the figures come
        // out the same on any machine.
        private static readonly Size FigureClientSize = new Size(1476, 900);

        // How far down the top row of cards the negative-and-error strip
        // reaches: the card header, the expression box, the total and the
        // breakdown line, stopping above History.
        private const int StripHeight = 222;

        private static string _outDir;

        [STAThread]
        private static int Main(string[] args)
        {
            _outDir = args.Length > 0 ? args[0] : ".";
            Directory.CreateDirectory(_outDir);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            try
            {
                CaptureMainWindow();
                CaptureDialog(new ReferenceTableForm(), "fig-reference-table.png");
                CaptureDialog(new AboutForm(), "fig-about.png");
                CaptureTimeCalculator();
                Console.WriteLine("done");
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("FAILED: " + ex);
                return 1;
            }
        }

        // ----- the main window, and the four crops taken out of it -----

        private static void CaptureMainWindow()
        {
            using (MainForm f = new MainForm())
            {
                PlaceOffScreen(f);
                f.ClientSize = FigureClientSize;
                f.Show();
                Pump();

                Panel gridHost = (Panel)Field(f, "_gridHost");
                ArrayList cards = CardsIn(gridHost);

                // The hours first: the logged sum then takes Vacation to 13.5.
                SetHours(f, "Vacation", "20.0");
                SetHours(f, "CTO", "40.0");
                SetExpression(Card(cards, "Vacation"), "20.0 - 6.5");
                Invoke(Card(cards, "Vacation"), "CommitToHistory");
                SetExpression(Card(cards, "HIL"), "2.0 - 5.5");
                SetExpression(Card(cards, "SLS"), "4.6 + 3.75");
                Pump();

                Bitmap shot = Capture(f);
                int trimX, trimY;
                Bitmap trimmed = TrimBlack(shot, out trimX, out trimY);
                Save(trimmed, "fig-main-window.png");

                // Where the client area begins inside the trimmed bitmap.
                RECT wr;
                GetWindowRect(f.Handle, out wr);
                Point client = f.PointToScreen(Point.Empty);
                int ox = client.X - wr.Left - trimX;
                int oy = client.Y - wr.Top - trimY;

                Panel header = (Panel)Field(f, "_headerPanel");
                Panel summary = (Panel)Field(f, "_summaryPanel");

                SaveCrop(trimmed, "fig-header.png",
                         ox + header.Left, oy + header.Top,
                         header.Width, header.Height);

                SaveCrop(trimmed, "fig-summary-bar.png",
                         ox + summary.Left, oy + summary.Top,
                         summary.Width, summary.Height);

                Control first = (Control)cards[0];
                SaveCrop(trimmed, "fig-card.png",
                         ox + gridHost.Left + first.Left,
                         oy + gridHost.Top + first.Top,
                         first.Width, first.Height);

                Control lastInRow = LastCardInTopRow(cards);
                SaveCrop(trimmed, "fig-negative-and-error.png",
                         ox + gridHost.Left + first.Left,
                         oy + gridHost.Top + first.Top,
                         lastInRow.Right - first.Left,
                         StripHeight);

                trimmed.Dispose();
                shot.Dispose();
                f.Hide();
            }
        }

        private static ArrayList CardsIn(Control host)
        {
            ArrayList found = new ArrayList();
            foreach (Control c in host.Controls)
            {
                if (c.GetType().Name == "CategoryCard") found.Add(c);
            }
            // Controls come back in z-order, which is not the order they are
            // laid out in. Sort so "the first card" means the top-left one.
            found.Sort(new ByPosition());
            return found;
        }

        private sealed class ByPosition : IComparer
        {
            public int Compare(object a, object b)
            {
                Control x = (Control)a, y = (Control)b;
                if (x.Top != y.Top) return x.Top.CompareTo(y.Top);
                return x.Left.CompareTo(y.Left);
            }
        }

        private static Control LastCardInTopRow(ArrayList cards)
        {
            Control first = (Control)cards[0];
            Control last = first;
            foreach (Control c in cards)
            {
                if (c.Top == first.Top && c.Right > last.Right) last = c;
            }
            return last;
        }

        private static Control Card(ArrayList cards, string name)
        {
            foreach (Control c in cards)
            {
                PropertyInfo p = c.GetType().GetProperty("CategoryName");
                if (p != null && (string)p.GetValue(c, null) == name) return c;
            }
            throw new InvalidOperationException("no card named " + name);
        }

        private static void SetHours(MainForm form, string category, string hours)
        {
            object chip = ((IDictionary)Field(form, "_chips"))[category];
            ((Control)Field(chip, "_hoursBox")).Text = hours;
        }

        private static void SetExpression(Control card, string text)
        {
            // Setting Text from outside is the same path a screen reader
            // takes, and the card recalculates from it. See the
            // PlaceholderTextBox note in LESSONS.md.
            Control box = (Control)Field(card, "_exprBox");
            box.Text = text;
        }

        // ----- the Time Calculator, plain and showing a negative -----

        private static void CaptureTimeCalculator()
        {
            using (TimeCalculatorForm f = new TimeCalculatorForm())
            {
                PlaceOffScreen(f);
                f.Show();
                Pump();

                Control firstBox = (Control)Field(f, "_firstBox");
                Control secondBox = (Control)Field(f, "_secondBox");

                firstBox.Text = "2:00 pm";
                secondBox.Text = "12:00 pm";
                Pump();
                Invoke(f, "LogCurrent");
                Pump();
                Snap(f, "fig-time-calculator.png");

                // The same window with the two times the other way round, so
                // the difference goes negative. Not logged, so the history
                // box still shows the entry from above.
                firstBox.Text = "12:00 pm";
                secondBox.Text = "2:00 pm";
                Pump();
                Snap(f, "fig-time-calculator-negative.png");

                f.Hide();
            }
        }

        private static void CaptureDialog(Form f, string name)
        {
            using (f)
            {
                PlaceOffScreen(f);
                f.Show();
                Pump();
                Snap(f, name);
                f.Hide();
            }
        }

        // ----- plumbing -----

        private static void PlaceOffScreen(Form f)
        {
            f.StartPosition = FormStartPosition.Manual;
            f.Location = OffScreen;
            f.ShowInTaskbar = false;
        }

        private static void Snap(Form f, string name)
        {
            Bitmap shot = Capture(f);
            int tx, ty;
            Bitmap trimmed = TrimBlack(shot, out tx, out ty);
            Save(trimmed, name);
            trimmed.Dispose();
            shot.Dispose();
        }

        private static object Field(object target, string name)
        {
            Type t = target.GetType();
            while (t != null)
            {
                FieldInfo fi = t.GetField(name, Hidden);
                if (fi != null) return fi.GetValue(target);
                t = t.BaseType;
            }
            throw new InvalidOperationException("no field " + name);
        }

        private static void Invoke(object target, string method)
        {
            MethodInfo mi = target.GetType().GetMethod(method, Hidden);
            if (mi == null) throw new InvalidOperationException("no method " + method);
            mi.Invoke(target, null);
        }

        // Let the window finish laying itself out and painting. There is no
        // event that says "done", so this pumps messages for about half a
        // second, which has always been enough.
        private static void Pump()
        {
            for (int i = 0; i < 12; i++)
            {
                Application.DoEvents();
                System.Threading.Thread.Sleep(40);
            }
        }

        private static Bitmap Capture(Form f)
        {
            HideAnyCaret(f);

            // The picture comes from the compositor, which can be a frame or
            // more behind the window. At v1.17 one figure came out with the
            // first time box updated and the rest of the window still showing
            // the answer from before. Redraw it all, then wait for the
            // compositor to catch up.
            f.Invalidate(true);
            f.Update();
            Pump();
            DwmFlush();
            DwmFlush();

            RECT r;
            GetWindowRect(f.Handle, out r);
            Bitmap bmp = new Bitmap(r.Right - r.Left, r.Bottom - r.Top,
                                    PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                IntPtr hdc = g.GetHdc();
                try { PrintWindow(f.Handle, hdc, RenderFullContent); }
                finally { g.ReleaseHdc(hdc); }
            }
            return bmp;
        }

        /// <summary>
        /// Hides the caret in whatever control currently has focus, so it
        /// cannot blink into the figure. See the HideCaret declaration above
        /// for why this matters more than it sounds like it should.
        /// </summary>
        private static void HideAnyCaret(Form f)
        {
            Control active = f.ActiveControl;

            // A UserControl manages focus for its own children, so the form's
            // ActiveControl may be a container rather than the text box that
            // actually holds the caret. Follow it down.
            while (active is IContainerControl)
            {
                Control inner = ((IContainerControl)active).ActiveControl;
                if (inner == null || inner == active) break;
                active = inner;
            }

            if (active != null && active.IsHandleCreated) HideCaret(active.Handle);
            HideCaret(f.Handle);
        }

        private static bool RowIsBlack(Bitmap b, int y)
        {
            for (int x = 0; x < b.Width; x++)
            {
                Color c = b.GetPixel(x, y);
                if (c.R != 0 || c.G != 0 || c.B != 0) return false;
            }
            return true;
        }

        private static bool ColIsBlack(Bitmap b, int x)
        {
            for (int y = 0; y < b.Height; y++)
            {
                Color c = b.GetPixel(x, y);
                if (c.R != 0 || c.G != 0 || c.B != 0) return false;
            }
            return true;
        }

        private static Bitmap TrimBlack(Bitmap src, out int offX, out int offY)
        {
            int left = 0, right = src.Width - 1, top = 0, bottom = src.Height - 1;
            while (left < right && ColIsBlack(src, left)) left++;
            while (right > left && ColIsBlack(src, right)) right--;
            while (top < bottom && RowIsBlack(src, top)) top++;
            while (bottom > top && RowIsBlack(src, bottom)) bottom--;

            offX = left;
            offY = top;
            Rectangle keep = new Rectangle(left, top, right - left + 1, bottom - top + 1);
            Bitmap outBmp = new Bitmap(keep.Width, keep.Height, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(outBmp))
            {
                g.DrawImage(src, new Rectangle(0, 0, keep.Width, keep.Height),
                            keep, GraphicsUnit.Pixel);
            }
            return outBmp;
        }

        private static void SaveCrop(Bitmap src, string name, int x, int y, int w, int h)
        {
            if (x < 0) x = 0;
            if (y < 0) y = 0;
            if (x + w > src.Width) w = src.Width - x;
            if (y + h > src.Height) h = src.Height - y;
            if (w <= 0 || h <= 0)
            {
                Console.WriteLine("WARN: empty crop for " + name);
                return;
            }

            using (Bitmap outBmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(outBmp))
                {
                    g.DrawImage(src, new Rectangle(0, 0, w, h),
                                new Rectangle(x, y, w, h), GraphicsUnit.Pixel);
                }
                Save(outBmp, name);
            }
        }

        private static void Save(Bitmap b, string name)
        {
            b.Save(Path.Combine(_outDir, name), ImageFormat.Png);
            Console.WriteLine(name + "  " + b.Width + "x" + b.Height);
        }
    }
}
