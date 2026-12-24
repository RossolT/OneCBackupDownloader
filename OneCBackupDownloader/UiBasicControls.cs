using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace OneCBackupDownloader
{
    /// <summary>Базовый класс для контролов, которые перерисовываются при смене темы.</summary>
    public abstract class ThemedControl : Control
    {
        private Surface _surface = Surface.Bg;

        protected ThemedControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Theme.Changed += HandleThemeChanged;
        }

        /// <summary>Тип поверхности под контролом — ею заливается фон (для скруглённых карточек и панелей).</summary>
        public Surface Surface
        {
            get { return _surface; }
            set
            {
                if (_surface == value) return;
                _surface = value;
                if (IsHandleCreated) Invalidate();
            }
        }

        protected Color SurfaceColor { get { return Theme.SurfaceColor(_surface); } }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(SurfaceColor);
        }

        private void HandleThemeChanged()
        {
            if (IsDisposed) return;
            OnThemeChanged();
            Invalidate();
        }

        protected virtual void OnThemeChanged() { }

        protected override void Dispose(bool disposing)
        {
            if (disposing) Theme.Changed -= HandleThemeChanged;
            base.Dispose(disposing);
        }
    }

    public enum ButtonKind { Primary, Secondary, Danger, Ghost }

    /// <summary>Кнопка со скруглёнными углами, векторной иконкой и состояниями наведения.</summary>
    public class UiButton : Button
    {
        private bool _hover, _down;
        private Surface _surface = Surface.Bg;

        public ButtonKind Kind { get; set; } = ButtonKind.Secondary;
        public Glyph Glyph { get; set; } = Glyph.None;
        public int GlyphSize { get; set; } = 16;
        public bool IconOnly { get; set; }
        public bool AlignLeft { get; set; }
        public string HintText { get; set; }
        public int Radius { get; set; } = 8;
        public int TextPadding { get; set; } = 14;

        public UiButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            UseMnemonic = false;
            Font = Fonts.Btn;
            Cursor = Cursors.Hand;
            Theme.Changed += HandleThemeChanged;
        }

        public Surface Surface
        {
            get { return _surface; }
            set { if (_surface != value) { _surface = value; Invalidate(); } }
        }

        private void HandleThemeChanged()
        {
            if (!IsDisposed) Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) Theme.Changed -= HandleThemeChanged;
            base.Dispose(disposing);
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            pevent.Graphics.Clear(Theme.SurfaceColor(_surface));
        }

        /// <summary>Подгоняет ширину под текст, иконку и (необязательно) подсказку-клавиши.</summary>
        public void FitWidth(int hPadding = -1, int minWidth = 0, int height = 0)
        {
            int h = height > 0 ? height : Height;
            if (IconOnly)
            {
                Size = new Size(h, h);
                return;
            }
            int pad = hPadding >= 0 ? hPadding : TextPadding;
            Size ts = Ui.Measure(Text ?? "", Font);
            bool hasGlyph = Glyph != Glyph.None;
            bool hasText = !string.IsNullOrEmpty(Text);
            int gap = hasGlyph && hasText ? 7 : 0;
            int hint = string.IsNullOrEmpty(HintText) ? 0 : 14 + Ui.Measure(HintText, Fonts.MonoSmall).Width + 8;
            int w = pad * 2 + (hasGlyph ? GlyphSize : 0) + gap + ts.Width + hint;
            if (minWidth > 0 && w < minWidth) w = minWidth;
            Size = new Size(w, h);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.SurfaceColor(_surface));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color fill, border, fg, glyphColor;
            ResolveColors(out fill, out border, out fg, out glyphColor);

            using (var path = Ui.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Radius))
            {
                if (fill.A > 0) using (var b = new SolidBrush(fill)) g.FillPath(b, path);
                if (border.A > 0) using (var pen = new Pen(border, 1f)) g.DrawPath(pen, path);
            }

            if (Focused && ShowFocusCues)
            {
                using (var pen = new Pen(Theme.A(Theme.Accent, 170), 1.5f))
                using (var path = Ui.RoundRect(new RectangleF(0.75f, 0.75f, Width - 2.5f, Height - 2.5f), Radius))
                    g.DrawPath(pen, path);
            }

            float dy = (_down && Enabled) ? 1f : 0f;

            if (IconOnly)
            {
                float gs = GlyphSize;
                Glyphs.Draw(g, Glyph, new RectangleF((Width - gs) / 2f, (Height - gs) / 2f + dy, gs, gs), glyphColor, 2.0f);
                return;
            }

            string text = Text ?? "";
            Size ts = Ui.Measure(text, Font);
            bool hasGlyph = Glyph != Glyph.None;
            bool hasText = text.Length > 0;
            float gap = hasGlyph && hasText ? 7 : 0;
            Size hintSize = string.IsNullOrEmpty(HintText) ? Size.Empty : Ui.Measure(HintText, Fonts.MonoSmall);
            float total = (hasGlyph ? GlyphSize : 0) + gap + ts.Width;
            float x = AlignLeft ? 10 : (Width - total) / 2f;
            if (hasGlyph)
            {
                Glyphs.Draw(g, Glyph, new RectangleF(x, (Height - GlyphSize) / 2f + dy, GlyphSize, GlyphSize), glyphColor, 2.1f);
                x += GlyphSize + gap;
            }
            if (hasText)
                Ui.Text(g, text, Font, fg, new RectangleF(x, dy, ts.Width + 4, Height),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            if (hintSize.Width > 0 && AlignLeft)
                Ui.Text(g, HintText, Fonts.MonoSmall, _hover ? Theme.Muted : Theme.Muted2,
                    new RectangleF(Width - hintSize.Width - 12, 0, hintSize.Width + 4, Height), Ui.PlainLeft);
        }

        private void ResolveColors(out Color fill, out Color border, out Color fg, out Color glyph)
        {
            bool on = Enabled;
            bool hot = _hover && on;
            fg = Theme.Text;
            glyph = Theme.Text;
            fill = Color.Transparent;
            border = Color.Transparent;
            switch (Kind)
            {
                case ButtonKind.Primary:
                    fill = !on ? Theme.A(Theme.Accent, 105) : (hot ? Theme.AccentHover : Theme.Accent);
                    border = Color.Transparent;
                    fg = Color.FromArgb(on ? 255 : 150, 255, 255, 255);
                    break;
                case ButtonKind.Danger:
                    if (!on) { fill = Color.Transparent; border = Theme.Border; fg = Theme.Muted2; }
                    else
                    {
                        fill = hot ? Theme.A(Theme.RedFg, Math.Min(255, Theme.RedBg.A + 34)) : Theme.RedBg;
                        border = Theme.RedBd;
                        fg = Theme.RedFg;
                    }
                    break;
                case ButtonKind.Ghost:
                    fill = hot ? Theme.RowHover : Color.Transparent;
                    border = Color.Transparent;
                    fg = !on ? Theme.Muted2 : (hot ? Theme.Text : (IconOnly ? Theme.Muted : Theme.Text2));
                    glyph = AlignLeft ? (!on ? Theme.Muted2 : (hot ? Theme.AccentFg : Theme.Muted)) : fg;
                    if (AlignLeft) fg = !on ? Theme.Muted2 : (hot ? Theme.Text : Theme.Text2);
                    break;
                default:
                    fill = hot ? Theme.RowHover : Theme.Panel;
                    border = !on ? Theme.Border : (hot ? Theme.Muted2 : Theme.Border);
                    fg = !on ? Theme.Muted2 : (hot ? Theme.Text : Theme.Text2);
                    break;
            }
            glyph = on ? glyph : fg;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs mevent) { _down = true; Invalidate(); base.OnMouseDown(mevent); }
        protected override void OnMouseUp(MouseEventArgs mevent) { _down = false; Invalidate(); base.OnMouseUp(mevent); }
        protected override void OnEnabledChanged(EventArgs e)
        {
            _hover = false; _down = false;
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
            base.OnEnabledChanged(e);
        }

        public override string Text
        {
            get { return base.Text; }
            set { base.Text = value; Invalidate(); }
        }
    }

    /// <summary>Поле ввода с иконкой ключа, скруглённой рамкой и кнопкой показа пароля.</summary>
    public class InputBox : ThemedControl
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);
        private const int EM_SETCUEBANNER = 0x1501;

        private readonly TextBox _inner;
        private readonly UiButton _eye;
        private bool _focused;
        private string _placeholder = "";

        public event EventHandler PasswordVisibilityChanged;
        public event EventHandler EnterPressed;

        public InputBox()
        {
            _inner = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = Fonts.MonoSmall,
                ForeColor = Theme.Text,
                BackColor = Theme.Input,
                UseSystemPasswordChar = true
            };
            _inner.TextChanged += (s, e) => { Invalidate(); OnTextChanged(EventArgs.Empty); };
            _inner.GotFocus += (s, e) => { _focused = true; Invalidate(); };
            _inner.LostFocus += (s, e) => { _focused = false; Invalidate(); };
            _inner.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    var h = EnterPressed;
                    if (h != null) h(this, EventArgs.Empty);
                }
            };
            _inner.HandleCreated += (s, e) => ApplyPlaceholder();
            Controls.Add(_inner);

            _eye = new UiButton
            {
                Kind = ButtonKind.Ghost,
                Glyph = Glyph.Eye,
                IconOnly = true,
                GlyphSize = 17,
                Size = new Size(30, 30),
                Radius = 6,
                TabStop = false,
                Surface = Surface.Input
            };
            _eye.Click += (s, e) => TogglePassword();
            Controls.Add(_eye);
            Height = 36;
        }

        public bool Masked { get; private set; } = true;

        public string Placeholder
        {
            get { return _placeholder; }
            set { _placeholder = value ?? ""; ApplyPlaceholder(); }
        }

        public void FocusInput() { _inner.Focus(); }

        private void ApplyPlaceholder()
        {
            if (_inner.IsHandleCreated)
                SendMessage(_inner.Handle, EM_SETCUEBANNER, (IntPtr)1, _placeholder);
        }

        public override string Text
        {
            get { return _inner.Text; }
            set { _inner.Text = value; }
        }

        public void TogglePassword()
        {
            Masked = !Masked;
            _inner.UseSystemPasswordChar = Masked;
            _eye.Glyph = Masked ? Glyph.Eye : Glyph.EyeOff;
            _eye.Invalidate();
            var h = PasswordVisibilityChanged;
            if (h != null) h(this, EventArgs.Empty);
        }

        public void SetInputEnabled(bool enabled)
        {
            _inner.Enabled = enabled;
            _eye.Enabled = enabled;
            Invalidate();
        }

        protected override void OnThemeChanged()
        {
            _inner.ForeColor = Theme.Text;
            _inner.BackColor = Theme.Input;
            _eye.Surface = Surface.Input;
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (_inner == null || _eye == null) return;
            _inner.SetBounds(31, (Height - _inner.Height) / 2, Math.Max(20, Width - 31 - 38), _inner.Height);
            _eye.SetBounds(Width - 33, (Height - 30) / 2, 30, 30);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Ui.DrawRound(g, r, 8f, Theme.Input, _focused ? Theme.Accent : Theme.Border);
            Glyphs.Draw(g, Glyph.Key, new RectangleF(9, (Height - 15) / 2f, 15, 15), _focused ? Theme.AccentFg : Theme.Muted2, 2.0f);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            _inner.Focus();
        }
    }

    /// <summary>Строка поиска со значком лупы и подсказкой-плейсхолдером.</summary>
    public class SearchBox : ThemedControl
    {
        private readonly TextBox _inner;
        private readonly Label _placeholder;
        private string _placeholderText = "";
        private bool _focused;

        public event EventHandler QueryChanged;

        public SearchBox()
        {
            _inner = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = Fonts.Base,
                ForeColor = Theme.Text,
                BackColor = Theme.Panel
            };
            _placeholder = new Label
            {
                AutoSize = false,
                BackColor = Theme.Panel,
                ForeColor = Theme.Muted2,
                Font = Fonts.Base,
                TextAlign = ContentAlignment.MiddleLeft,
                Cursor = Cursors.IBeam,
                UseMnemonic = false
            };
            // рисуем подсказку сами: одной строкой с многоточием (стандартный Label переносит текст),
            // поэтому сам Label остаётся с пустым текстом и только заливает фон
            _placeholder.Paint += (s, e) =>
                TextRenderer.DrawText(e.Graphics, _placeholderText, _placeholder.Font, _placeholder.ClientRectangle,
                    Theme.Muted2, Ui.LeftFlags);
            _inner.TextChanged += (s, e) => { UpdatePlaceholder(); Invalidate(); var h = QueryChanged; if (h != null) h(this, EventArgs.Empty); };
            _inner.GotFocus += (s, e) => { _focused = true; UpdatePlaceholder(); Invalidate(); };
            _inner.LostFocus += (s, e) => { _focused = false; UpdatePlaceholder(); Invalidate(); };
            _inner.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape && _inner.Text.Length > 0)
                {
                    _inner.Text = "";
                    e.SuppressKeyPress = true;
                }
            };
            _placeholder.MouseDown += (s, e) => { _inner.Focus(); };
            Controls.Add(_inner);
            Controls.Add(_placeholder);
            _placeholder.BringToFront();
            Size = new Size(264, 34);
        }

        public string Placeholder
        {
            get { return _placeholderText; }
            set
            {
                _placeholderText = value ?? "";
                _placeholder.Invalidate();
            }
        }

        public string Query
        {
            get { return _inner.Text; }
            set { _inner.Text = value; }
        }

        public void FocusSearch()
        {
            _inner.Focus();
            _inner.SelectAll();
        }

        private void UpdatePlaceholder()
        {
            _placeholder.Visible = _inner.Text.Length == 0 && !_focused;
        }

        protected override void OnThemeChanged()
        {
            _inner.ForeColor = Theme.Text;
            _inner.BackColor = Theme.Panel;
            _placeholder.BackColor = Theme.Panel;
            _placeholder.ForeColor = Theme.Muted2;
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (_inner == null || _placeholder == null) return;
            _inner.SetBounds(33, (Height - _inner.Height) / 2, Math.Max(20, Width - 33 - 10), _inner.Height);
            _placeholder.SetBounds(32, 0, Math.Max(10, Width - 42), Height);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            Ui.DrawRound(g, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 8f, Theme.Panel, _focused ? Theme.Accent : Theme.Border);
            Glyphs.Draw(g, Glyph.Search, new RectangleF(10, (Height - 15) / 2f, 15, 15), _focused ? Theme.AccentFg : Theme.Muted2, 2.0f);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            _inner.Focus();
        }
    }

    /// <summary>Вкладки-фильтр «Все / Отмеченные» со счётчиками.</summary>
    public class SegmentedTabs : ThemedControl
    {
        private readonly List<string> _texts = new List<string>();
        private readonly List<int> _counts = new List<int>();
        private Rectangle[] _rects = new Rectangle[0];
        private int _hover = -1;
        private int _selected;

        public event EventHandler SelectedIndexChanged;

        public SegmentedTabs()
        {
            Height = 36;
            TabStop = false;
        }

        public int SelectedIndex
        {
            get { return _selected; }
            set
            {
                if (value < 0) value = 0;
                if (value >= _texts.Count) value = _texts.Count - 1;
                if (_selected == value) return;
                _selected = value;
                Invalidate();
            }
        }

        public void SetItems(string[] texts, int[] counts)
        {
            _texts.Clear(); _counts.Clear();
            for (int i = 0; i < texts.Length; i++) { _texts.Add(texts[i]); _counts.Add(counts[i]); }
            if (_selected >= _texts.Count) _selected = Math.Max(0, _texts.Count - 1);
            Recalc();
            Invalidate();
        }

        public void SetCount(int index, int count)
        {
            if (index < 0 || index >= _counts.Count) return;
            if (_counts[index] == count) return;
            _counts[index] = count;
            Recalc();
            Invalidate();
        }

        private void Recalc()
        {
            _rects = new Rectangle[_texts.Count];
            int x = 3;
            for (int i = 0; i < _texts.Count; i++)
            {
                int tw = Ui.Measure(_texts[i], Fonts.Btn).Width;
                int cw = Ui.Measure("(" + _counts[i] + ")", Fonts.TinyBold).Width;
                int w = 12 + tw + 6 + cw + 12;
                _rects[i] = new Rectangle(x, 3, w, 30);
                x += w;
            }
            int newWidth = x + 3;
            if (Width != newWidth) Width = newWidth;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            Ui.DrawRound(g, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 10f, Theme.Panel, Theme.Border);
            for (int i = 0; i < _texts.Count; i++)
            {
                bool active = i == _selected;
                Rectangle r = _rects[i];
                if (active)
                    Ui.FillRound(g, new RectangleF(r.X, r.Y, r.Width, r.Height), 7f, Theme.TabActive);
                int tw = Ui.Measure(_texts[i], Fonts.Btn).Width;
                Color tc = active ? Theme.Text : (i == _hover ? Theme.Text : Theme.Muted);
                Ui.Text(g, _texts[i], Fonts.Btn, tc, new RectangleF(r.X + 12, r.Y, tw + 4, r.Height), Ui.PlainLeft);
                string cnt = "(" + _counts[i] + ")";
                Size csz = Ui.Measure(cnt, Fonts.TinyBold);
                Ui.Text(g, cnt, Fonts.TinyBold, active ? Theme.AccentFg : Theme.Muted2,
                    new RectangleF(r.X + 12 + tw + 6, r.Y + 1, csz.Width + 4, r.Height), Ui.PlainLeft);
            }
        }

        private int HitTab(Point p)
        {
            for (int i = 0; i < _rects.Length; i++)
                if (_rects[i].Contains(p)) return i;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int h = HitTab(e.Location);
            if (h != _hover)
            {
                _hover = h;
                Cursor = h >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hover != -1) { _hover = -1; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int h = HitTab(e.Location);
            if (h >= 0 && h != _selected)
            {
                _selected = h;
                Invalidate();
                var handler = SelectedIndexChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>Выпадающий список со своим всплывающим окном (полностью в теме оформления).</summary>
    public class SelectBox : ThemedControl
    {
        private string[] _items = new string[0];
        private int _selectedIndex;
        private bool _hover, _open;

        public event EventHandler SelectedIndexChanged;

        public SelectBox()
        {
            Size = new Size(118, 34);
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        public string[] Items
        {
            get { return _items; }
            set
            {
                _items = value ?? new string[0];
                if (_selectedIndex >= _items.Length) _selectedIndex = 0;
                Invalidate();
            }
        }

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                if (value < 0) value = 0;
                if (value >= _items.Length) value = _items.Length - 1;
                if (_selectedIndex == value) return;
                _selectedIndex = value;
                Invalidate();
                var h = SelectedIndexChanged;
                if (h != null) h(this, EventArgs.Empty);
            }
        }

        public string SelectedItem { get { return _items.Length == 0 ? "" : _items[_selectedIndex]; } }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            Color border = _open ? Theme.Accent : ((_hover && Enabled) ? Theme.Muted2 : Theme.Border);
            Ui.DrawRound(g, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 8f, Theme.Input, border);
            Ui.Text(g, SelectedItem, Fonts.Base, Enabled ? Theme.Text2 : Theme.Muted2, new RectangleF(11, 0, Width - 36, Height), Ui.LeftFlags);
            Glyphs.Draw(g, Glyph.ChevronDown, new RectangleF(Width - 24, (Height - 14) / 2f, 14, 14), Enabled ? Theme.Muted : Theme.Muted2, 2.1f);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnEnabledChanged(EventArgs e)
        {
            _hover = false;
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            _open = false;
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled || _items.Length == 0) return;
            _open = true;
            Invalidate();
            var popup = new DropDownForm(this);
            popup.FormClosed += (s, ev) => { _open = false; Invalidate(); };
            popup.Show(FindForm());
        }

        private class DropDownForm : Form
        {
            private const int ItemH = 32;
            private const int Pad = 4;
            private readonly SelectBox _owner;
            private readonly string[] _items;
            private readonly int _selected;
            private int _hover = -1;

            public DropDownForm(SelectBox owner)
            {
                _owner = owner;
                _items = owner._items;
                _selected = owner._selectedIndex;
                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                StartPosition = FormStartPosition.Manual;
                DoubleBuffered = true;
                BackColor = Theme.Panel;
                AutoScaleMode = AutoScaleMode.None;
                ClientSize = new Size(owner.Width, _items.Length * ItemH + Pad * 2);
                Point p = owner.PointToScreen(new Point(0, owner.Height + 4));
                Rectangle wa = Screen.FromControl(owner).WorkingArea;
                if (p.Y + Height > wa.Bottom) p.Y = owner.PointToScreen(Point.Empty).Y - Height - 4;
                Location = p;
                using (var reg = Ui.RoundRect(new RectangleF(0, 0, Width, Height), 8f))
                    Region = new Region(reg);
                Deactivate += (s, e) => Close();
                KeyPreview = true;
                KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Theme.Panel);
                for (int i = 0; i < _items.Length; i++)
                {
                    var r = new RectangleF(Pad, Pad + i * ItemH, Width - Pad * 2, ItemH);
                    if (i == _hover) Ui.FillRound(g, r, 6f, Theme.RowHover);
                    Ui.Text(g, _items[i], Fonts.Base, i == _selected ? Theme.AccentFg : Theme.Text,
                        new RectangleF(r.X + 9, r.Y, r.Width - 18, r.Height), Ui.LeftFlags);
                }
                using (var pen = new Pen(Theme.Border, 1f))
                using (var path = Ui.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 8f))
                    g.DrawPath(pen, path);
            }

            private int Hit(Point p)
            {
                int i = (p.Y - Pad) / ItemH;
                return (i >= 0 && i < _items.Length) ? i : -1;
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                int h = Hit(e.Location);
                if (h != _hover) { _hover = h; Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                if (_hover != -1) { _hover = -1; Invalidate(); }
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                int h = Hit(e.Location);
                if (h >= 0)
                {
                    _owner.SelectedIndex = h;
                    Close();
                }
            }
        }
    }
}
