// Decimal Time Calculator - C# edition (Windows, WinForms)
// File: src/Dialogs.cs
//
// The two windows under the Help menu: the minute-to-decimal reference table
// and About.

using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace DecimalTimeCalculator
{
    /// <summary>
    /// Laying out wrapping text in a dialog.
    ///
    /// This used to live inside AboutForm as a private helper, which is why the
    /// reference table next door had its own hard-coded 40-pixel label instead.
    /// A wrapping label given a fixed height has lost this app its last line of
    /// text four times; the only reliable guard is for every dialog to measure,
    /// so the measuring lives somewhere both can reach.
    /// </summary>
    internal static class DialogLayout
    {
        /// <summary>
        /// Adds a paragraph at the given position, sized to the height its text
        /// actually needs at that width, and returns that height so the caller
        /// can place the next control under it.
        /// </summary>
        internal static int AddLine(Form host, string text, Font font, Color color,
                                    int x, int y, int width)
        {
            Size measured = TextRenderer.MeasureText(
                text, font, new Size(width, int.MaxValue), TextFormatFlags.WordBreak);

            int height = measured.Height + Theme.Px(2);

            host.Controls.Add(new Label
            {
                Text = text,
                Font = font,
                ForeColor = color,
                AutoSize = false,
                Bounds = new Rectangle(x, y, width, height)
            });

            return height;
        }
    }

    /// <summary>The ten 6-minute blocks, the same table the reference shows.</summary>
    internal sealed class ReferenceTableForm : Form
    {
        public ReferenceTableForm()
        {
            Text = "Minute-to-decimal reference table";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Categories.Panel;
            ShowIcon = false;
            AutoScaleMode = AutoScaleMode.None;     // Theme.Px does the scaling

            int Left = Theme.Px(16);
            int TextWidth = Theme.Px(268);

            // Measured, not fixed at 40 pixels. Everything below flows from the
            // height this comes out at, so a wider fallback font pushes the
            // table down instead of cutting the sentence off. The window's own
            // ClientSize is set at the end from the same running total.
            int introTop = Theme.Px(14);
            int introHeight = DialogLayout.AddLine(
                this,
                "A tenth stands for a 6-minute block. Minutes always round down to the block.",
                Theme.Sans(12.5), Categories.InkSoft, Left, introTop, TextWidth);

            int lineHeight = Math.Max(Theme.LineHeight(16, Theme.SansBold(11.5)),
                                      Theme.LineHeight(16, Theme.Mono(12.5)));
            int headerTop = introTop + introHeight + Theme.Px(4);

            Panel header = new Panel
            {
                Bounds = new Rectangle(Left, headerTop, TextWidth, Theme.Px(26)),
                BackColor = Categories.AccentSoft
            };
            header.Controls.Add(new Label
            {
                Text = "Minutes",
                Font = Theme.SansBold(11.5),
                ForeColor = Categories.Accent,
                Bounds = new Rectangle(Theme.Px(8), Theme.Px(6), Theme.Px(140), lineHeight)
            });
            header.Controls.Add(new Label
            {
                Text = "Decimal",
                Font = Theme.SansBold(11.5),
                ForeColor = Categories.Accent,
                Bounds = new Rectangle(Theme.Px(170), Theme.Px(6), Theme.Px(90), lineHeight),
                TextAlign = ContentAlignment.TopRight
            });
            Controls.Add(header);

            int y = headerTop + Theme.Px(26);
            for (int tenth = 0; tenth <= 9; tenth++)
            {
                int startMin = tenth * 6;
                int endMin = startMin + 5;

                Panel row = new Panel
                {
                    Bounds = new Rectangle(Left, y, TextWidth, Theme.Px(24)),
                    BackColor = tenth % 2 == 0 ? Categories.Panel : Categories.Paper
                };
                row.Controls.Add(new Label
                {
                    Text = startMin.ToString(CultureInfo.InvariantCulture)
                           + "–" + endMin.ToString(CultureInfo.InvariantCulture) + " min",
                    Font = Theme.Mono(12.5),
                    ForeColor = Categories.Ink,
                    Bounds = new Rectangle(Theme.Px(8), Theme.Px(4), Theme.Px(140), lineHeight)
                });
                row.Controls.Add(new Label
                {
                    Text = "." + tenth.ToString(CultureInfo.InvariantCulture),
                    Font = Theme.MonoBold(12.5),
                    ForeColor = Categories.Accent,
                    Bounds = new Rectangle(Theme.Px(170), Theme.Px(4), Theme.Px(90), lineHeight),
                    TextAlign = ContentAlignment.TopRight
                });
                Controls.Add(row);
                y += Theme.Px(24);
            }

            Button close = new Button
            {
                Text = "Close",
                Font = Theme.Sans(12.5),
                DialogResult = DialogResult.OK,
                Bounds = new Rectangle(Left + TextWidth - Theme.Px(72), y + Theme.Px(10),
                                       Theme.Px(72), Theme.Px(26))
            };
            Controls.Add(close);
            AcceptButton = close;
            CancelButton = close;

            ClientSize = new Size(Left * 2 + TextWidth, y + Theme.Px(10) + Theme.Px(26) + Left);
        }
    }

    internal sealed class AboutForm : Form
    {
        public AboutForm()
        {
            Text = "About " + AppInfo.AppName;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Categories.Panel;
            ShowIcon = false;
            AutoScaleMode = AutoScaleMode.None;     // Theme.Px does the scaling

            // The paragraphs below are measured rather than given a fixed
            // height, and the window is then sized to hold them. A fixed height
            // was used here before and the description lost its last line,
            // ending at "the maths runs left to right, with no". Measuring also
            // means the dialog still fits if the text or the font ever changes.
            int Pad = Theme.Px(16);
            int TextWidth = Theme.Px(348);
            int y = Pad;

            y += DialogLayout.AddLine(
                this, AppInfo.AppName,
                Theme.SansBold(15), Categories.Ink, Pad, y, TextWidth);
            y += Theme.Px(2);
            y += DialogLayout.AddLine(
                this, "Version " + AppInfo.AppVersion + "  ·  " + AppInfo.Edition,
                Theme.Mono(12.5), Categories.InkSoft, Pad, y, TextWidth);
            y += Theme.Px(10);

            y += DialogLayout.AddLine(
                this,
                "A leave-tracking calculator for decimal time, where a tenth of an "
                + "hour is one 6-minute block. Times are added and subtracted with "
                + "+ and −. A plain number after × or ÷ multiplies or divides. The "
                + "maths runs left to right, with no operator precedence.",
                Theme.Sans(12.5), Categories.Ink, Pad, y, TextWidth);
            y += Theme.Px(10);

            y += DialogLayout.AddLine(
                this,
                "Files are saved next to the program, in the folder\n"
                + "Time Calculator Autosaves.",
                Theme.Sans(12.5), Categories.InkSoft, Pad, y, TextWidth);
            y += Theme.Px(14);

            Button close = new Button
            {
                Text = "Close",
                Font = Theme.Sans(12.5),
                DialogResult = DialogResult.OK,
                Bounds = new Rectangle(Pad + TextWidth - Theme.Px(72), y, Theme.Px(72), Theme.Px(26))
            };
            Controls.Add(close);
            AcceptButton = close;
            CancelButton = close;

            ClientSize = new Size(Pad * 2 + TextWidth, y + Theme.Px(26) + Pad);
        }
    }
}
