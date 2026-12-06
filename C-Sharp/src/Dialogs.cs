// Decimal Time Calculator - C# edition (Windows, WinForms)
// Version: 1.10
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
            ClientSize = new Size(300, 360);
            ShowIcon = false;

            Label intro = new Label
            {
                Text = "A tenth stands for a 6-minute block. Minutes always round down to the block.",
                Font = Theme.Sans(12.5),
                ForeColor = Categories.InkSoft,
                Bounds = new Rectangle(16, 14, 268, 40)
            };
            Controls.Add(intro);

            Panel header = new Panel
            {
                Bounds = new Rectangle(16, 58, 268, 26),
                BackColor = Categories.AccentSoft
            };
            header.Controls.Add(new Label
            {
                Text = "Minutes",
                Font = Theme.SansBold(11.5),
                ForeColor = Categories.Accent,
                Bounds = new Rectangle(8, 6, 140, 16)
            });
            header.Controls.Add(new Label
            {
                Text = "Decimal",
                Font = Theme.SansBold(11.5),
                ForeColor = Categories.Accent,
                Bounds = new Rectangle(170, 6, 90, 16),
                TextAlign = ContentAlignment.TopRight
            });
            Controls.Add(header);

            int y = 84;
            for (int tenth = 0; tenth <= 9; tenth++)
            {
                int startMin = tenth * 6;
                int endMin = startMin + 5;

                Panel row = new Panel
                {
                    Bounds = new Rectangle(16, y, 268, 24),
                    BackColor = tenth % 2 == 0 ? Categories.Panel : Categories.Paper
                };
                row.Controls.Add(new Label
                {
                    Text = startMin.ToString(CultureInfo.InvariantCulture)
                           + "–" + endMin.ToString(CultureInfo.InvariantCulture) + " min",
                    Font = Theme.Mono(12.5),
                    ForeColor = Categories.Ink,
                    Bounds = new Rectangle(8, 4, 140, 16)
                });
                row.Controls.Add(new Label
                {
                    Text = "." + tenth.ToString(CultureInfo.InvariantCulture),
                    Font = Theme.MonoBold(12.5),
                    ForeColor = Categories.Accent,
                    Bounds = new Rectangle(170, 4, 90, 16),
                    TextAlign = ContentAlignment.TopRight
                });
                Controls.Add(row);
                y += 24;
            }

            Button close = new Button
            {
                Text = "Close",
                Font = Theme.Sans(12.5),
                DialogResult = DialogResult.OK,
                Bounds = new Rectangle(212, y + 10, 72, 26)
            };
            Controls.Add(close);
            AcceptButton = close;
            CancelButton = close;

            ClientSize = new Size(300, y + 50);
        }
    }

    internal sealed class AboutForm : Form
    {
        /// <summary>
        /// Adds a paragraph at the given position, sized to the height its text
        /// actually needs at that width, and returns that height so the caller
        /// can place the next one under it.
        /// </summary>
        private static int AddLine(Form host, string text, Font font, Color color,
                                   int x, int y, int width)
        {
            Size measured = TextRenderer.MeasureText(
                text, font, new Size(width, int.MaxValue), TextFormatFlags.WordBreak);

            int height = measured.Height + 2;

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

        public AboutForm()
        {
            Text = "About " + AppInfo.AppName;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Categories.Panel;
            ShowIcon = false;

            // The paragraphs below are measured rather than given a fixed
            // height, and the window is then sized to hold them. A fixed height
            // was used here before and the description lost its last line,
            // ending at "the maths runs left to right, with no". Measuring also
            // means the dialog still fits if the text or the font ever changes.
            const int Pad = 16;
            const int TextWidth = 348;
            int y = Pad;

            y += AddLine(this, AppInfo.AppName, Theme.SansBold(15), Categories.Ink, Pad, y, TextWidth);
            y += 2;
            y += AddLine(this, "Version " + AppInfo.AppVersion + "  ·  " + AppInfo.Edition,
                         Theme.Mono(12.5), Categories.InkSoft, Pad, y, TextWidth);
            y += 10;

            y += AddLine(this,
                         "A leave-tracking calculator for decimal time, where a tenth of an "
                         + "hour is one 6-minute block. Times are added and subtracted with "
                         + "+ and −. A plain number after × or ÷ multiplies or divides. The "
                         + "maths runs left to right, with no operator precedence.",
                         Theme.Sans(12.5), Categories.Ink, Pad, y, TextWidth);
            y += 10;

            y += AddLine(this,
                         "Files are saved next to the program, in the folder\n"
                         + "Time Calculator Autosaves.",
                         Theme.Sans(12.5), Categories.InkSoft, Pad, y, TextWidth);
            y += 14;

            Button close = new Button
            {
                Text = "Close",
                Font = Theme.Sans(12.5),
                DialogResult = DialogResult.OK,
                Bounds = new Rectangle(Pad + TextWidth - 72, y, 72, 26)
            };
            Controls.Add(close);
            AcceptButton = close;
            CancelButton = close;

            ClientSize = new Size(Pad * 2 + TextWidth, y + 26 + Pad);
        }
    }
}
