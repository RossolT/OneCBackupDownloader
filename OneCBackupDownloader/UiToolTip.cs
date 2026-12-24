using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace OneCBackupDownloader
{
    /// <summary>Всплывающая подсказка, оформленная в теме приложения.</summary>
    public class UiToolTip : ToolTip
    {
        public UiToolTip()
        {
            OwnerDraw = true;
            InitialDelay = 300;
            ReshowDelay = 80;
            AutoPopDelay = 15000;
            UseFading = true;
            UseAnimation = true;
            Draw += OnDraw;
        }

        /// <summary>Задаёт подсказку; текст дополняется отступами, т.к. размер окна подсказки считается по тексту.</summary>
        public new void SetToolTip(Control control, string caption)
        {
            base.SetToolTip(control, string.IsNullOrEmpty(caption) ? caption : "  " + caption + "  ");
        }

        private void OnDraw(object sender, DrawToolTipEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            Rectangle b = e.Bounds;

            using (var bg = new SolidBrush(Theme.Panel)) g.FillRectangle(bg, b);
            using (var pen = new Pen(Theme.Mix(Theme.Border, Theme.Muted2, 0.55), 1f))
            using (var path = Ui.RoundRect(new RectangleF(0.5f, 0.5f, b.Width - 1.5f, b.Height - 1.5f), 5f))
                g.DrawPath(pen, path);

            var textRect = new Rectangle(b.X + 4, b.Y + 2, Math.Max(4, b.Width - 8), Math.Max(4, b.Height - 4));
            TextRenderer.DrawText(g, e.ToolTipText, Fonts.Small, textRect, Theme.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }
    }
}
