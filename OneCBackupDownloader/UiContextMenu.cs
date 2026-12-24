using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace OneCBackupDownloader
{
    /// <summary>Пункт контекстного меню приложения.</summary>
    public class UiMenuItem
    {
        public string Text;
        public string Shortcut;
        public Glyph Glyph;
        public Action Action;
        public bool Enabled = true;
        public bool Bold;
        public bool Separator;

        public UiMenuItem() { }

        public UiMenuItem(string text, Glyph glyph, Action action, bool enabled = true)
        {
            Text = text;
            Glyph = glyph;
            Action = action;
            Enabled = enabled;
        }

        public static UiMenuItem Sep() { return new UiMenuItem { Separator = true }; }
    }

    /// <summary>Контекстное меню в оформлении приложения: скруглённое, с глифами, клавиатурной навигацией.</summary>
    public static class UiContextMenu
    {
        /// <summary>Показывает меню в точке экрана; выбранное действие выполняется после закрытия меню.</summary>
        public static void Show(Control owner, Point screenPoint, IList<UiMenuItem> items)
        {
            if (owner == null || items == null || items.Count == 0) return;
            Form host = owner.FindForm();
            var popup = new MenuForm(items, screenPoint);
            popup.FormClosed += (s, e) =>
            {
                Action chosen = popup.Chosen;
                if (chosen == null) return;
                if (host != null && host.IsHandleCreated && !host.IsDisposed)
                    host.BeginInvoke(chosen);
                else
                    chosen();
            };
            if (host != null) popup.Show(host);
            else popup.Show();
            popup.Activate();
        }

        private class MenuForm : Form
        {
            private const int ItemH = 34;
            private const int SepH = 9;
            private const int Pad = 6;
            private const int TextX = 38;
            private const int ShortcutGap = 26;
            private const int MinW = 250;

            private readonly List<UiMenuItem> _items;
            private readonly int[] _tops;
            private readonly int[] _heights;
            private int _hover = -1;
            private readonly int _menuW, _menuH;

            public Action Chosen { get; private set; }

            protected override CreateParams CreateParams
            {
                get
                {
                    CreateParams cp = base.CreateParams;
                    cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
                    return cp;
                }
            }

            public MenuForm(IList<UiMenuItem> items, Point screenPoint)
            {
                _items = new List<UiMenuItem>(items);
                _tops = new int[_items.Count];
                _heights = new int[_items.Count];

                int maxText = 0, maxShortcut = 0;
                foreach (var it in _items)
                {
                    if (it.Separator) continue;
                    maxText = Math.Max(maxText, Ui.Measure(it.Text ?? "", TextFont(it)).Width);
                    if (!string.IsNullOrEmpty(it.Shortcut))
                        maxShortcut = Math.Max(maxShortcut, Ui.Measure(it.Shortcut, Fonts.Small).Width);
                }
                _menuW = Math.Max(MinW, TextX + maxText + (maxShortcut > 0 ? ShortcutGap + maxShortcut : 0) + 18);

                int y = Pad;
                for (int i = 0; i < _items.Count; i++)
                {
                    _heights[i] = _items[i].Separator ? SepH : ItemH;
                    _tops[i] = y;
                    y += _heights[i];
                }
                _menuH = y + Pad;

                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                TopMost = true;
                StartPosition = FormStartPosition.Manual;
                DoubleBuffered = true;
                AutoScaleMode = AutoScaleMode.None;
                BackColor = Theme.Panel;
                ClientSize = new Size(_menuW, _menuH);
                Location = Place(screenPoint);
                using (var reg = Ui.RoundRect(new RectangleF(0, 0, Width, Height), 10f))
                    Region = new Region(reg);
                KeyPreview = true;
                Deactivate += (s, e) => Close();
            }

            private static Font TextFont(UiMenuItem it)
            {
                return it.Bold ? Fonts.SemiBold : Fonts.Base;
            }

            private Point Place(Point p)
            {
                Rectangle wa = Screen.FromPoint(p).WorkingArea;
                int x = p.X, y = p.Y;
                if (x + _menuW > wa.Right) x = p.X - _menuW;
                if (y + _menuH > wa.Bottom) y = p.Y - _menuH;
                x = Math.Max(wa.Left, Math.Min(x, wa.Right - _menuW));
                y = Math.Max(wa.Top, Math.Min(y, wa.Bottom - _menuH));
                return new Point(x, y);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Theme.Panel);

                for (int i = 0; i < _items.Count; i++)
                {
                    UiMenuItem it = _items[i];
                    if (it.Separator)
                    {
                        float sy = _tops[i] + SepH / 2f;
                        using (var pen = new Pen(Theme.BorderSoft, 1f))
                            g.DrawLine(pen, Pad + 8, sy, _menuW - Pad - 8, sy);
                        continue;
                    }

                    var r = new RectangleF(Pad, _tops[i], _menuW - Pad * 2, ItemH);
                    bool hot = i == _hover && it.Enabled;
                    if (hot) Ui.FillRound(g, r, 6f, Theme.RowHover);

                    Color fg, glyph;
                    if (!it.Enabled)
                    {
                        fg = Theme.Muted2;
                        glyph = Theme.Muted2;
                    }
                    else if (it.Bold)
                    {
                        fg = Theme.AccentFg;
                        glyph = Theme.AccentFg;
                    }
                    else
                    {
                        fg = Theme.Text;
                        glyph = hot ? Theme.AccentFg : Theme.Muted;
                    }

                    if (it.Glyph != Glyph.None)
                        Glyphs.Draw(g, it.Glyph, new RectangleF(13, _tops[i] + (ItemH - 16) / 2f, 16, 16), glyph, 1.9f);

                    float rightReserve = 0;
                    if (!string.IsNullOrEmpty(it.Shortcut))
                    {
                        Size ss = Ui.Measure(it.Shortcut, Fonts.Small);
                        float sx = _menuW - 14 - ss.Width;
                        Ui.Text(g, it.Shortcut, Fonts.Small, Theme.Muted2,
                            new RectangleF(sx, _tops[i], ss.Width + 4, ItemH), Ui.PlainLeft);
                        rightReserve = ss.Width + 14;
                    }
                    Ui.Text(g, it.Text ?? "", TextFont(it), fg,
                        new RectangleF(TextX, _tops[i], _menuW - TextX - 12 - rightReserve, ItemH), Ui.LeftFlags);
                }

                using (var pen = new Pen(Theme.Border, 1f))
                using (var path = Ui.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 10f))
                    g.DrawPath(pen, path);
            }

            private int Hit(Point p)
            {
                if (p.X < Pad || p.X > Width - Pad) return -1;
                for (int i = 0; i < _items.Count; i++)
                {
                    if (_items[i].Separator) continue;
                    if (p.Y >= _tops[i] && p.Y < _tops[i] + _heights[i]) return i;
                }
                return -1;
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                int h = Hit(e.Location);
                if (h != _hover)
                {
                    _hover = h;
                    Cursor = (h >= 0 && _items[h].Enabled) ? Cursors.Hand : Cursors.Default;
                    Invalidate();
                }
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                if (_hover != -1) { _hover = -1; Cursor = Cursors.Default; Invalidate(); }
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                if (e.Button != MouseButtons.Left) return;
                int h = Hit(e.Location);
                if (h >= 0 && _items[h].Enabled)
                {
                    Chosen = _items[h].Action;
                    Close();
                }
            }

            private void MoveHover(int delta)
            {
                int n = _items.Count;
                if (n == 0) return;
                int i = _hover;
                for (int step = 0; step < n; step++)
                {
                    i += delta;
                    if (i < 0) i = n - 1;
                    if (i >= n) i = 0;
                    if (!_items[i].Separator && _items[i].Enabled)
                    {
                        _hover = i;
                        Invalidate();
                        return;
                    }
                }
            }

            private void HoverEdge(bool last)
            {
                int i = last ? _items.Count - 1 : 0;
                int delta = last ? -1 : 1;
                for (int step = 0; step < _items.Count; step++)
                {
                    if (i < 0 || i >= _items.Count) return;
                    if (!_items[i].Separator && _items[i].Enabled)
                    {
                        _hover = i;
                        Invalidate();
                        return;
                    }
                    i += delta;
                }
            }

            protected override void OnKeyDown(KeyEventArgs e)
            {
                base.OnKeyDown(e);
                if (e.KeyCode == Keys.Escape)
                {
                    Close();
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.Down)
                {
                    MoveHover(1);
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.Up)
                {
                    MoveHover(-1);
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.Home)
                {
                    HoverEdge(false);
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.End)
                {
                    HoverEdge(true);
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.Enter)
                {
                    if (_hover >= 0 && _items[_hover].Enabled)
                    {
                        Chosen = _items[_hover].Action;
                        Close();
                    }
                    e.Handled = true;
                }
            }
        }
    }
}
