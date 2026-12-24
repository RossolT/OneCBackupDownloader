using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace OneCBackupDownloader
{
    public enum LocalState { None, Ok, Warn }

    /// <summary>Базовый класс таблиц: «липкая» шапка, строки 38px, наведение/выделение, прокрутка, пустое состояние, подсказки.</summary>
    public abstract class TableBase : ThemedControl
    {
        protected const int HeaderH = 34;
        protected const int RowH = 38;
        protected const int ScrollW = 10;
        protected const int PadX = 10;
        protected const int CheckSize = 16;

        protected int _scrollY;
        protected int _hover = -1;
        protected int _rowCount;
        protected bool _needScroll;
        protected bool _thumbHover, _thumbDrag;
        protected int _dragOffset;
        protected readonly UiToolTip Tip = new UiToolTip();
        private string _tipFor;
        private string _emptyText = "Ничего не найдено";
        private Glyph _emptyGlyph = Glyph.Search;

        public string EmptyText
        {
            get { return _emptyText; }
            set { if (_emptyText != value) { _emptyText = value ?? ""; Invalidate(); } }
        }

        public Glyph EmptyGlyph
        {
            get { return _emptyGlyph; }
            set { _emptyGlyph = value; }
        }

        protected TableBase()
        {
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
            Surface = Surface.Panel;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) Tip.Dispose();
            base.Dispose(disposing);
        }

        protected int ViewH { get { return Math.Max(0, Height - HeaderH); } }
        protected int ContentH { get { return _rowCount * RowH; } }
        protected int MaxScroll { get { return Math.Max(0, ContentH - ViewH); } }

        protected void ClampScroll()
        {
            if (_scrollY > MaxScroll) _scrollY = MaxScroll;
            if (_scrollY < 0) _scrollY = 0;
            _needScroll = ContentH > ViewH;
        }

        protected void ResetView()
        {
            _scrollY = 0;
            _hover = -1;
            _needScroll = ContentH > ViewH;
        }

        public void ScrollToRow(int row)
        {
            if (row < 0) return;
            int top = row * RowH;
            int bottom = top + RowH;
            if (top < _scrollY) _scrollY = top;
            else if (bottom > _scrollY + ViewH) _scrollY = bottom - ViewH;
            ClampScroll();
            Invalidate();
        }

        protected int RowAt(int y)
        {
            if (y < HeaderH) return -1;
            int idx = (y - HeaderH + _scrollY) / RowH;
            return (idx >= 0 && idx < _rowCount) ? idx : -1;
        }

        protected Rectangle RowRect(int index)
        {
            return new Rectangle(0, HeaderH + index * RowH - _scrollY, Width, RowH);
        }

        protected Rectangle ThumbRect()
        {
            if (!_needScroll || ViewH <= 12) return Rectangle.Empty;
            if (_scrollY > MaxScroll) _scrollY = MaxScroll;
            int trackTop = HeaderH + 4, trackH = ViewH - 8;
            int thumbH = Math.Max(28, (int)Math.Round(trackH * (double)ViewH / Math.Max(1, ContentH)));
            if (thumbH > trackH) thumbH = trackH;
            int max = MaxScroll;
            int thumbY = trackTop + (max <= 0 ? 0 : (int)Math.Round((trackH - thumbH) * (double)_scrollY / max));
            return new Rectangle(Width - ScrollW - 1, thumbY, ScrollW, thumbH);
        }

        private void SetScroll(int value)
        {
            int v = Math.Max(0, Math.Min(MaxScroll, value));
            if (v == _scrollY) return;
            _scrollY = v;
            Invalidate();
        }

        protected bool InScrollbar(Point p)
        {
            return _needScroll && p.X >= Width - ScrollW - 2;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (MaxScroll <= 0) return;
            int lines = SystemInformation.MouseWheelScrollLines;
            if (lines <= 0) lines = 3;
            SetScroll(_scrollY - Math.Sign(e.Delta) * lines * RowH);
            UpdateHover(e.Location);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button != MouseButtons.Left) return;

            if (InScrollbar(e.Location))
            {
                if (!_needScroll) return;
                Rectangle thumb = ThumbRect();
                if (thumb.Contains(e.Location))
                {
                    _thumbDrag = true;
                    _dragOffset = e.Y - thumb.Y;
                    Capture = true;
                }
                else
                {
                    int trackTop = HeaderH + 4, trackH = Math.Max(1, ViewH - 8);
                    int thumbH = thumb.Height;
                    float rel = (e.Y - trackTop - thumbH / 2f) / Math.Max(1f, trackH - thumbH);
                    SetScroll((int)Math.Round(rel * MaxScroll));
                }
                return;
            }

            int row = RowAt(e.Y);
            if (row >= 0) OnRowClick(row, e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_thumbDrag)
            {
                _thumbDrag = false;
                Capture = false;
                Invalidate();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_thumbDrag)
            {
                int trackTop = HeaderH + 4, trackH = Math.Max(1, ViewH - 8);
                Rectangle thumb = ThumbRect();
                float rel = (e.Y - _dragOffset - trackTop) / Math.Max(1f, trackH - thumb.Height);
                SetScroll((int)Math.Round(rel * MaxScroll));
            }
            UpdateHover(e.Location);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            bool needInvalidate = _hover != -1 || _thumbHover || _extraHover;
            _hover = -1;
            _thumbHover = false;
            _extraHover = false;
            OnHoverCleared();
            SetTip(null);
            Cursor = Cursors.Default;
            if (needInvalidate) Invalidate();
        }

        protected bool _extraHover;

        protected virtual void OnHoverCleared() { }
        protected virtual void UpdateHover(Point p)
        {
            bool inv = false;
            bool thumbHot = _needScroll && ThumbRect().Contains(p);
            if (thumbHot != _thumbHover) { _thumbHover = thumbHot; inv = true; }
            int row = InScrollbar(p) ? -1 : RowAt(p.Y);
            if (row != _hover)
            {
                _hover = row;
                inv = true;
                Cursor = thumbHot ? Cursors.Hand : Cursors.Default;
                OnHoverChanged(p);
            }
            else if (row >= 0)
            {
                OnHoverSameRow(p);
            }
            else
            {
                Cursor = thumbHot ? Cursors.Hand : Cursors.Default;
            }
            SetTip(GetTip(p, row));
            if (inv) Invalidate();
        }

        protected virtual void OnHoverChanged(Point p) { }
        protected virtual void OnHoverSameRow(Point p) { }

        protected void SetTip(string text)
        {
            if (text == _tipFor) return;
            _tipFor = text;
            Tip.SetToolTip(this, text);
        }

        protected override void OnMouseClick(MouseEventArgs e) { base.OnMouseClick(e); }

        protected abstract void OnRowClick(int row, MouseEventArgs e);
        protected abstract void PaintHeaderCells(Graphics g, float contentW);
        protected abstract void PaintRowContent(Graphics g, int row, RectangleF rect, float[] cols);
        protected virtual string GetTip(Point p, int row) { return null; }
        protected virtual void PaintRowOverlay(Graphics g, int row, RectangleF rect, float[] cols) { }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Panel);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            _needScroll = ContentH > ViewH;
            if (_scrollY > MaxScroll) _scrollY = MaxScroll;
            float contentW = Width - (_needScroll ? ScrollW : 0);

            if (_rowCount == 0)
            {
                PaintEmpty(g);
            }
            else
            {
                float[] cols = ComputeColumns(contentW);
                int first = Math.Max(0, (_scrollY) / RowH);
                for (int i = first; i < _rowCount; i++)
                {
                    Rectangle rr = RowRect(i);
                    if (rr.Y >= Height) break;
                    if (rr.Bottom <= HeaderH) continue;
                    bool hot = i == _hover && !_thumbDrag;
                    bool selected = IsRowSelected(i);
                    RectangleF rect = new RectangleF(0, rr.Y, contentW, RowH);

                    if (selected || hot)
                    {
                        using (var b = new SolidBrush(selected ? Theme.RowSelected : Theme.RowHover))
                            g.FillRectangle(b, rect);
                    }
                    PaintRowContent(g, i, rect, cols);
                    PaintRowOverlay(g, i, rect, cols);
                    if (selected)
                    {
                        using (var b = new SolidBrush(Theme.Accent))
                            g.FillRectangle(b, 0, rr.Y, 3, RowH);
                    }
                    using (var pen = new Pen(Theme.BorderSoft, 1f))
                        g.DrawLine(pen, 0, rr.Bottom - 1, contentW, rr.Bottom - 1);
                }
            }

            // Шапка
            using (var b = new SolidBrush(Theme.Panel)) g.FillRectangle(b, 0, 0, Width, HeaderH - 1);
            PaintHeaderCells(g, contentW);
            using (var pen = new Pen(Theme.Border, 1f))
                g.DrawLine(pen, 0, HeaderH - 1, Width, HeaderH - 1);

            // Полоса прокрутки
            if (_needScroll && MaxScroll > 0)
            {
                Rectangle thumb = ThumbRect();
                if (!thumb.IsEmpty && thumb.Height > 4)
                {
                    // во время прокрутки колесом просто подсвечиваем ползунок
                    Color c = (_thumbHover || _thumbDrag) ? Theme.Muted2 : Theme.Mix(Theme.Border, Theme.Panel, 0.25);
                    using (var b = new SolidBrush(c))
                    using (var p = Ui.RoundRect(new RectangleF(thumb.X + 2, thumb.Y, thumb.Width - 4, thumb.Height), 3f))
                        g.FillPath(b, p);
                }
            }
        }

        private void PaintEmpty(Graphics g)
        {
            Rectangle area = new Rectangle(0, HeaderH, Width, Math.Max(0, Height - HeaderH));
            int w = Math.Max(60, Math.Min(area.Width - 40, 420));
            List<string> lines = Ui.Wrap(string.IsNullOrEmpty(_emptyText) ? " " : _emptyText, Fonts.Base, w);
            int lineH = 19;
            int total = 30 + 9 + lines.Count * lineH;
            int y = area.Y + Math.Max(4, (area.Height - total) / 2);
            Glyphs.Draw(g, _emptyGlyph, new RectangleF(area.X + (area.Width - 30) / 2f, y, 30, 30), Theme.Muted2, 1.6f);
            y += 39;
            for (int i = 0; i < lines.Count; i++)
            {
                var r = new RectangleF(area.X + (area.Width - w) / 2f, y + i * lineH, w, lineH);
                Ui.Text(g, lines[i], Fonts.Base, Theme.Muted, r,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }
        }

        protected virtual bool IsRowSelected(int row) { return false; }

        protected abstract float[] ComputeColumns(float contentW);

        // ===== Общие помощники отрисовки ячеек =====

        protected static RectangleF CellRect(float x, float w, RectangleF row, int inset = 0)
        {
            return new RectangleF(x + PadX + inset, row.Y, Math.Max(4, w - PadX * 2 - inset), row.Height);
        }

        protected static RectangleF CheckCellRect(float x, float w, RectangleF row)
        {
            return new RectangleF(x + (w - CheckSize) / 2f, row.Y + (RowH - CheckSize) / 2f, CheckSize, CheckSize);
        }

        protected static RectangleF HeaderCheckCellRect(float x, float w)
        {
            return new RectangleF(x + (w - CheckSize) / 2f, (HeaderH - 1 - CheckSize) / 2f, CheckSize, CheckSize);
        }

        protected static void HeaderCell(Graphics g, string text, float x, float w, bool right = false)
        {
            Ui.Text(g, text, Fonts.Caps, Theme.Muted2, new RectangleF(x + PadX, 0, Math.Max(4, w - PadX * 2), HeaderH - 1),
                right ? Ui.RightFlags : Ui.LeftFlags);
        }

        protected static bool HitCheck(float x, float y, RectangleF checkRect)
        {
            // немного расширяем зону попадания вокруг чекбокса
            var hit = new RectangleF(checkRect.X - 4, checkRect.Y - 4, checkRect.Width + 8, checkRect.Height + 8);
            return hit.Contains(x, y);
        }

        // ===== Прокрутка с клавиатуры =====

        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Up: case Keys.Down: case Keys.PageUp: case Keys.PageDown: case Keys.Home: case Keys.End:
                    return true;
            }
            return base.IsInputKey(keyData);
        }
    }

    /// <summary>Таблица баз (шаг 1).</summary>
    public class AppsTable : TableBase
    {
        private readonly List<AppInfo> _items = new List<AppInfo>();
        private string _selectedId;
        private bool _checkHover, _headerCheckHover;
        private int _flashRow = -1;
        private DateTime _flashStart;
        private readonly Timer _flashTimer;

        public Func<AppInfo, bool> CheckedProvider { get; set; }
        public event Action<AppInfo, bool> CheckToggled;
        public event Action<AppInfo> AppSelected;
        public event Action<bool> HeaderCheckToggled;
        /// <summary>Запрос контекстного меню для строки базы (аргументы: база и точка экрана для меню).</summary>
        public event Action<AppInfo, Point> ContextRequested;

        private bool _busy;
        public bool Busy
        {
            get { return _busy; }
            set { if (_busy != value) { _busy = value; Invalidate(); } }
        }

        public AppsTable()
        {
            _flashTimer = new Timer { Interval = 30 };
            _flashTimer.Tick += (s, e) =>
            {
                if ((DateTime.Now - _flashStart).TotalMilliseconds > 1200)
                {
                    _flashTimer.Stop();
                    _flashRow = -1;
                }
                Invalidate();
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _flashTimer.Dispose();
            base.Dispose(disposing);
        }

        public AppInfo SelectedApp
        {
            get
            {
                for (int i = 0; i < _items.Count; i++)
                    if (_items[i].Id == _selectedId) return _items[i];
                return null;
            }
        }

        public List<AppInfo> Items { get { return _items; } }

        public void SetItems(List<AppInfo> items, bool preserveScroll = false)
        {
            int keep = _scrollY;
            _items.Clear();
            if (items != null) _items.AddRange(items);
            _rowCount = _items.Count;
            _hover = -1;
            _scrollY = preserveScroll ? keep : 0;
            ClampScroll();
            _needScroll = ContentH > ViewH;
            Invalidate();
        }

        public void SetSelected(string appId)
        {
            _selectedId = appId;
            Invalidate();
        }

        private int SelectedRow
        {
            get
            {
                if (string.IsNullOrEmpty(_selectedId)) return -1;
                for (int i = 0; i < _items.Count; i++)
                    if (_items[i].Id == _selectedId) return i;
                return -1;
            }
        }

        protected override bool IsRowSelected(int row)
        {
            return _items[row].Id == _selectedId;
        }

        protected override float[] ComputeColumns(float contentW)
        {
            // Колонки ID нет; статус — по ширине самого длинного бейджа («На паузе»), всё остальное отдаём названию базы.
            float c0 = 38, c1 = 34, c3 = 108, c6 = 112;
            bool narrow = contentW < 950;
            float pOrg = contentW * (narrow ? 0.23f : 0.25f), p5 = contentW * (narrow ? 0.15f : 0.20f);
            float rest = contentW - (c0 + c1 + c3 + c6 + pOrg + p5);
            if (rest < 110)
            {
                float over = 110 - rest;
                rest = 110;
                // немного сжимаем процентные колонки, чтобы таблица помещалась
                float k = Math.Max(0.6f, (pOrg + p5 - over) / (pOrg + p5));
                pOrg *= k; p5 *= k;
            }
            return new[] { c0, c1, pOrg, c3, rest, p5, c6 };
        }

        private bool? HeaderCheckState()
        {
            if (_items.Count == 0) return false;
            int on = 0;
            for (int i = 0; i < _items.Count; i++)
                if (CheckedProvider != null && CheckedProvider(_items[i])) on++;
            if (on == 0) return false;
            if (on == _items.Count) return true;
            return null;
        }

        protected override void PaintHeaderCells(Graphics g, float contentW)
        {
            float[] c = ComputeColumns(contentW);
            float x = 0;
            var hcb = HeaderCheckCellRect(x, c[0]);
            bool hOn = !_busy && _items.Count > 0;
            Ui.Check(g, hcb, HeaderCheckState(), hOn, _headerCheckHover && hOn);
            x += c[0];
            HeaderCell(g, "#", x, c[1], true); x += c[1];
            HeaderCell(g, "ОРГАНИЗАЦИЯ", x, c[2]); x += c[2];
            HeaderCell(g, "ИНН", x, c[3]); x += c[3];
            HeaderCell(g, "НАЗВАНИЕ БАЗЫ", x, c[4]); x += c[4];
            HeaderCell(g, FitHeader("КОНФИГУРАЦИЯ", "КОНФИГ.", c[5]), x, c[5]); x += c[5];
            HeaderCell(g, "СТАТУС", x, c[6]);
        }

        private static string FitHeader(string full, string shortText, float colW)
        {
            return Ui.Measure(full, Fonts.Caps).Width + PadX * 2 <= colW ? full : shortText;
        }

        protected override void PaintRowContent(Graphics g, int row, RectangleF rect, float[] c)
        {
            AppInfo a = _items[row];
            float x = 0;

            bool? chk = CheckedProvider != null && CheckedProvider(a);
            var cb = CheckCellRect(x, c[0], rect);
            Ui.Check(g, cb, chk, true, row == _hover && _checkHover);
            x += c[0];

            // #
            Ui.Text(g, (row + 1).ToString(), Fonts.Small, Theme.Muted2, CellRect(x, c[1], rect), Ui.LeftFlags);
            x += c[1];

            // Организация
            string org = a.CustomerName ?? "";
            Ui.Text(g, org.Length == 0 ? "—" : org, Fonts.SemiBold, org.Length == 0 ? Theme.Muted2 : Theme.Text, CellRect(x, c[2], rect), Ui.LeftFlags);
            x += c[2];

            // ИНН
            string inn = a.CustomerInn ?? "";
            Ui.Text(g, inn.Length == 0 ? "—" : inn, Fonts.MonoSmall, inn.Length == 0 ? Theme.Muted2 : Theme.Text2, CellRect(x, c[3], rect), Ui.LeftFlags);
            x += c[3];

            // Название базы
            Ui.Text(g, a.Name ?? "", Fonts.Base, Theme.Text, CellRect(x, c[4], rect), Ui.LeftFlags);
            x += c[4];

            // Конфигурация
            string cfg = a.ConfigurationName ?? "";
            Ui.Text(g, cfg.Length == 0 ? "—" : cfg, Fonts.Base, cfg.Length == 0 ? Theme.Muted2 : Theme.Muted, CellRect(x, c[5], rect), Ui.LeftFlags);
            x += c[5];

            // Статус
            float bx = x + PadX;
            string st = a.Status ?? "";
            float cy = rect.Y + RowH / 2f;
            if (string.Equals(st, "active", StringComparison.OrdinalIgnoreCase))
                Ui.Badge(g, bx, cy, "Активна", BadgeTone.Green, true);
            else if (string.Equals(st, "suspended", StringComparison.OrdinalIgnoreCase))
                Ui.Badge(g, bx, cy, "На паузе", BadgeTone.Amber, true);
            else if (st.Length > 0)
                Ui.Badge(g, bx, cy, st, BadgeTone.Gray, false);
            else
                Ui.Text(g, "—", Fonts.Base, Theme.Muted2, CellRect(x, c[6], rect), Ui.LeftFlags);
        }

        protected override void PaintRowOverlay(Graphics g, int row, RectangleF rect, float[] cols)
        {
            if (row != _flashRow) return;
            double t = (DateTime.Now - _flashStart).TotalMilliseconds / 1200.0;
            if (t < 0) t = 0;
            if (t > 1) t = 1;
            int alpha = (int)Math.Round(72 * (1 - t));
            if (alpha <= 0) return;
            using (var b = new SolidBrush(Color.FromArgb(alpha, 47, 129, 247)))
                g.FillRectangle(b, rect);
        }

        private RectangleF HeaderCheckRect()
        {
            float[] c = ComputeColumns(Width - (_needScroll ? ScrollW : 0));
            return HeaderCheckCellRect(0, c[0]);
        }

        protected override void OnHoverCleared()
        {
            if (_checkHover) _checkHover = false;
            if (_headerCheckHover) _headerCheckHover = false;
        }

        protected override void UpdateHover(Point p)
        {
            // Шапка: отдельно обрабатываем наведение на чекбокс «отметить все»
            if (p.Y < HeaderH)
            {
                bool hh = !_busy && _items.Count > 0 && HitCheck(p.X, p.Y, HeaderCheckRect());
                bool inv = hh != _headerCheckHover || _hover != -1 || _checkHover || _thumbHover;
                _headerCheckHover = hh;
                _checkHover = false;
                _hover = -1;
                _thumbHover = false;
                Cursor = hh ? Cursors.Hand : Cursors.Default;
                SetTip(null);
                if (inv) Invalidate();
                _extraHover = hh;
                return;
            }
            if (_extraHover) { _extraHover = false; _headerCheckHover = false; }
            base.UpdateHover(p);
        }

        protected override void OnHoverChanged(Point p)
        {
            _checkHover = false;
            if (_hover < 0) { Cursor = Cursors.Default; return; }
            Cursor = Cursors.Hand;
            UpdateCheckHover(p);
        }

        protected override void OnHoverSameRow(Point p)
        {
            if (_hover < 0) return;
            Cursor = Cursors.Hand;
            bool old = _checkHover;
            UpdateCheckHover(p);
            if (old != _checkHover) Invalidate();
        }

        private void UpdateCheckHover(Point p)
        {
            if (_hover < 0) { _checkHover = false; return; }
            float[] c = ComputeColumns(Width - (_needScroll ? ScrollW : 0));
            var cb = CheckCellRect(0, c[0], RowRect(_hover));
            _checkHover = HitCheck(p.X, p.Y, cb);
        }

        protected override void OnRowClick(int row, MouseEventArgs e)
        {
            float[] c = ComputeColumns(Width - (_needScroll ? ScrollW : 0));
            var cb = CheckCellRect(0, c[0], RowRect(row));
            if (HitCheck(e.X, e.Y, cb))
            {
                AppInfo a = _items[row];
                bool now = CheckedProvider != null && CheckedProvider(a);
                var h = CheckToggled;
                if (h != null) h(a, !now);
                return;
            }

            AppInfo app = _items[row];
            if (app.Id != _selectedId)
            {
                _selectedId = app.Id;
                Invalidate();
                var h = AppSelected;
                if (h != null) h(app);
            }
            else
            {
                _flashRow = row;
                _flashStart = DateTime.Now;
                _flashTimer.Start();
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            // Правый клик по строке — контекстное меню (строку не выделяем, чтобы не менять выбранную базу)
            if (e.Button == MouseButtons.Right)
            {
                if (!InScrollbar(e.Location))
                {
                    int ctxRow = RowAt(e.Y);
                    if (ctxRow >= 0 && ctxRow < _items.Count)
                    {
                        Focus();
                        if (_hover != ctxRow) { _hover = ctxRow; Invalidate(); }
                        var ctx = ContextRequested;
                        if (ctx != null) ctx(_items[ctxRow], PointToScreen(e.Location));
                        return;
                    }
                }
                base.OnMouseDown(e);
                return;
            }

            // Клик по чекбоксу в шапке
            if (e.Button == MouseButtons.Left && e.Y < HeaderH && !InScrollbar(e.Location))
            {
                var cb = HeaderCheckRect();
                var hit = new RectangleF(cb.X - 4, 0, cb.Width + 8, HeaderH);
                if (hit.Contains(e.Location))
                {
                    Focus();
                    if (!_busy && _items.Count > 0)
                    {
                        bool on = HeaderCheckState() != true;
                        var h = HeaderCheckToggled;
                        if (h != null) h(on);
                    }
                    return;
                }
            }
            base.OnMouseDown(e);
        }

        protected override string GetTip(Point p, int row)
        {
            if (row < 0 || row >= _items.Count) return null;
            float[] c = ComputeColumns(Width - (_needScroll ? ScrollW : 0));
            float x = c[0] + c[1];
            AppInfo a = _items[row];
            if (p.X >= x && p.X < x + c[2]) return string.IsNullOrEmpty(a.CustomerName) ? null : a.CustomerName;
            x += c[2] + c[3];
            if (p.X >= x && p.X < x + c[4]) return string.IsNullOrEmpty(a.Name) ? null : a.Name;
            x += c[4];
            if (p.X >= x && p.X < x + c[5]) return string.IsNullOrEmpty(a.ConfigurationName) ? null : a.ConfigurationName;
            x += c[5];
            if (p.X >= x && p.X < x + c[6])
                return string.Equals(a.Status, "suspended", StringComparison.OrdinalIgnoreCase) ? "Приостановлена" : null;
            return null;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            int cur = SelectedRow;
            if ((e.KeyCode == Keys.Apps || (e.KeyCode == Keys.F10 && e.Shift)) && cur >= 0)
            {
                ScrollToRow(cur);
                if (_hover != cur) { _hover = cur; Invalidate(); }
                var ctx = ContextRequested;
                if (ctx != null)
                {
                    Rectangle rr = RowRect(cur);
                    int anchorY = Math.Min(Height - 4, Math.Max(HeaderH + 4, rr.Y + RowH - 2));
                    ctx(_items[cur], PointToScreen(new Point(48, anchorY)));
                }
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Down)
            {
                int next = Math.Min(_items.Count - 1, cur + 1);
                if (next >= 0 && next != cur) SelectByKeyboard(next);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Up)
            {
                int next = Math.Max(0, cur - 1);
                if (_items.Count > 0 && next != cur) SelectByKeyboard(next);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.PageDown)
            {
                int step = Math.Max(1, ViewH / RowH - 1);
                int next = Math.Min(_items.Count - 1, (cur < 0 ? 0 : cur) + step);
                if (next >= 0 && next != cur) SelectByKeyboard(next);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.PageUp)
            {
                int step = Math.Max(1, ViewH / RowH - 1);
                int next = Math.Max(0, (cur < 0 ? 0 : cur) - step);
                if (_items.Count > 0 && next != cur) SelectByKeyboard(next);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Home && _items.Count > 0)
            {
                if (cur != 0) SelectByKeyboard(0);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.End && _items.Count > 0)
            {
                int last = _items.Count - 1;
                if (cur != last) SelectByKeyboard(last);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Space && cur >= 0)
            {
                AppInfo a = _items[cur];
                bool now = CheckedProvider != null && CheckedProvider(a);
                var h = CheckToggled;
                if (h != null) h(a, !now);
                e.Handled = true;
            }
        }

        private void SelectByKeyboard(int row)
        {
            ScrollToRow(row);
            AppInfo app = _items[row];
            _selectedId = app.Id;
            Invalidate();
            var h = AppSelected;
            if (h != null) h(app);
        }
    }

    /// <summary>Таблица резервных копий выбранной базы (шаг 2).</summary>
    public class BackupsTable : TableBase
    {
        private readonly List<BackupInfo> _items = new List<BackupInfo>();
        private bool _checkHover, _headerCheckHover;

        public Func<BackupInfo, bool> CheckedProvider { get; set; }
        public Func<BackupInfo, LocalState> LocalProvider { get; set; }
        public event Action<BackupInfo, bool> CheckToggled;
        public event Action<bool> HeaderCheckToggled;

        private bool _busy;
        public bool Busy
        {
            get { return _busy; }
            set { if (_busy != value) { _busy = value; Invalidate(); } }
        }

        public BackupsTable()
        {
            EmptyGlyph = Glyph.Folder;
        }

        public List<BackupInfo> Items { get { return _items; } }

        public void SetItems(List<BackupInfo> items, bool preserveScroll = false)
        {
            int keep = _scrollY;
            _items.Clear();
            if (items != null) _items.AddRange(items);
            _rowCount = _items.Count;
            _hover = -1;
            _scrollY = preserveScroll ? keep : 0;
            ClampScroll();
            _needScroll = ContentH > ViewH;
            Invalidate();
        }

        private static bool IsReady(BackupInfo b)
        {
            return string.Equals(b.Status, "ready", StringComparison.OrdinalIgnoreCase);
        }

        protected override float[] ComputeColumns(float contentW)
        {
            float c0 = 38, c1 = 150, c2 = 126, c3 = 92, c4 = 118, c5 = 150;
            float rest = contentW - (c0 + c1 + c2 + c3 + c4 + c5);
            if (rest < 90)
            {
                float over = 90 - rest;
                rest = 90;
                float free = c1 + c2 + c3 + c4 + c5;
                float k = Math.Max(0.65f, (free - over) / free);
                c1 *= k; c2 *= k; c3 *= k; c4 *= k; c5 *= k;
            }
            return new[] { c0, c1, c2, c3, c4, c5, rest };
        }

        private int ReadyCount()
        {
            int n = 0;
            for (int i = 0; i < _items.Count; i++) if (IsReady(_items[i])) n++;
            return n;
        }

        private int CheckedReadyCount()
        {
            int n = 0;
            for (int i = 0; i < _items.Count; i++)
                if (IsReady(_items[i]) && CheckedProvider != null && CheckedProvider(_items[i])) n++;
            return n;
        }

        private bool? HeaderCheckState()
        {
            int ready = ReadyCount();
            if (ready == 0) return false;
            int on = CheckedReadyCount();
            if (on == 0) return false;
            if (on == ready) return true;
            return null;
        }

        private bool HeaderEnabled { get { return !_busy && ReadyCount() > 0; } }

        protected override void PaintHeaderCells(Graphics g, float contentW)
        {
            float[] c = ComputeColumns(contentW);
            float x = 0;
            var hcb = HeaderCheckCellRect(x, c[0]);
            bool en = HeaderEnabled;
            Ui.Check(g, hcb, HeaderCheckState(), en, _headerCheckHover && en);
            x += c[0];
            HeaderCell(g, "ДАТА КОПИИ", x, c[1]); x += c[1];
            HeaderCell(g, "ТИП", x, c[2]); x += c[2];
            HeaderCell(g, "РАЗМЕР", x, c[3], true); x += c[3];
            HeaderCell(g, "СТАТУС", x, c[4]); x += c[4];
            HeaderCell(g, "ЛОКАЛЬНО", x, c[5]); x += c[5];
            HeaderCell(g, "ХЕШ (SHA-256)", x, c[6]);
        }

        protected override void PaintRowContent(Graphics g, int row, RectangleF rect, float[] c)
        {
            BackupInfo b = _items[row];
            bool ready = IsReady(b);
            Color mainColor = ready ? Theme.Text : Theme.Muted2;
            Color dimColor = ready ? Theme.Muted : Theme.Muted2;
            float cy = rect.Y + RowH / 2f;
            float x = 0;

            bool? chk = CheckedProvider != null && CheckedProvider(b);
            var cb = CheckCellRect(x, c[0], rect);
            Ui.Check(g, cb, chk, ready, row == _hover && _checkHover && ready);
            x += c[0];

            // Дата
            string date = b.Date == DateTime.MinValue ? "—" : b.Date.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
            Ui.Text(g, date, Fonts.SemiBold, mainColor, CellRect(x, c[1], rect), Ui.LeftFlags);
            x += c[1];

            // Тип
            string type = b.BackupType ?? "";
            float bx = x + PadX;
            if (string.Equals(type, "regular", StringComparison.OrdinalIgnoreCase))
                Ui.Badge(g, bx, cy, "Плановая", BadgeTone.Blue, false);
            else if (string.Equals(type, "manual", StringComparison.OrdinalIgnoreCase))
                Ui.Badge(g, bx, cy, "Ручная", BadgeTone.Violet, false);
            else if (string.Equals(type, "technical", StringComparison.OrdinalIgnoreCase))
                Ui.Badge(g, bx, cy, "Техническая", BadgeTone.Cyan, false);
            else if (type.Length > 0)
                Ui.Badge(g, bx, cy, type, BadgeTone.Gray, false);
            else
                Ui.Text(g, "—", Fonts.Base, Theme.Muted2, CellRect(x, c[2], rect), Ui.LeftFlags);
            x += c[2];

            // Размер
            Ui.Text(g, FormatSize(b.Size), Fonts.Base, mainColor, CellRect(x, c[3], rect), Ui.RightFlags);
            x += c[3];

            // Статус
            string st = b.Status ?? "";
            if (ready)
                Ui.Badge(g, x + PadX, cy, "Готова", BadgeTone.Green, true);
            else if (string.Equals(st, "creating", StringComparison.OrdinalIgnoreCase))
                Ui.Badge(g, x + PadX, cy, "Создаётся", BadgeTone.Amber, true);
            else if (st.Length > 0)
                Ui.Badge(g, x + PadX, cy, st, BadgeTone.Gray, false);
            else
                Ui.Text(g, "—", Fonts.Base, Theme.Muted2, CellRect(x, c[4], rect), Ui.LeftFlags);
            x += c[4];

            // Локально
            LocalState loc = LocalProvider != null ? LocalProvider(b) : LocalState.None;
            float lx = x + PadX;
            float ly = cy - 7f;
            if (loc == LocalState.Ok)
            {
                Glyphs.Draw(g, Glyph.Check, new RectangleF(lx, ly, 14, 14), Theme.GreenFg, 2.6f);
                Ui.Text(g, "Скачана", Fonts.SemiBoldSmall, Theme.GreenFg, new RectangleF(lx + 18, rect.Y, Math.Max(10, c[5] - PadX - 18 - PadX), RowH), Ui.LeftFlags);
            }
            else if (loc == LocalState.Warn)
            {
                Glyphs.Draw(g, Glyph.Warn, new RectangleF(lx, ly, 14, 14), Theme.AmberFg, 2.2f);
                Ui.Text(g, "Размер ≠", Fonts.SemiBoldSmall, Theme.AmberFg, new RectangleF(lx + 18, rect.Y, Math.Max(10, c[5] - PadX - 18 - PadX), RowH), Ui.LeftFlags);
            }
            else
            {
                Glyphs.Draw(g, Glyph.Minus, new RectangleF(lx, ly, 14, 14), Theme.Muted2, 2.4f);
                Ui.Text(g, "Нет", Fonts.SemiBoldSmall, Theme.Muted2, new RectangleF(lx + 18, rect.Y, Math.Max(10, c[5] - PadX - 18 - PadX), RowH), Ui.LeftFlags);
            }
            x += c[5];

            // Хеш
            string hash = b.HashSum ?? "";
            string shown = hash.Length == 0 ? "—" : (hash.Length > 16 ? hash.Substring(0, 16) + "…" : hash);
            Ui.Text(g, shown, Fonts.MonoSmall, Theme.Muted, CellRect(x, c[6], rect), Ui.LeftFlags);
        }

        protected override string GetTip(Point p, int row)
        {
            if (row < 0 || row >= _items.Count) return null;
            BackupInfo b = _items[row];
            float[] c = ComputeColumns(Width - (_needScroll ? ScrollW : 0));
            float x = Width - c[6] - (_needScroll ? ScrollW : 0);
            if (p.X >= x)
            {
                if (string.IsNullOrEmpty(b.HashSum)) return "Хеш появится после создания копии";
                return b.HashSum;
            }
            if (!IsReady(b)) return "Копия ещё создаётся — скачать её пока нельзя";
            return null;
        }

        private float[] Cols()
        {
            return ComputeColumns(Width - (_needScroll ? ScrollW : 0));
        }

        private RectangleF HeaderCheckRect()
        {
            float[] c = Cols();
            return HeaderCheckCellRect(0, c[0]);
        }

        protected override void OnHoverCleared()
        {
            _checkHover = false;
            _headerCheckHover = false;
        }

        protected override void UpdateHover(Point p)
        {
            if (p.Y < HeaderH)
            {
                bool hh = HeaderEnabled && HitCheck(p.X, p.Y, HeaderCheckRect());
                bool inv = hh != _headerCheckHover || _hover != -1 || _checkHover || _thumbHover;
                _headerCheckHover = hh;
                _checkHover = false;
                _hover = -1;
                _thumbHover = false;
                Cursor = hh ? Cursors.Hand : Cursors.Default;
                SetTip(null);
                if (inv) Invalidate();
                _extraHover = hh;
                return;
            }
            if (_extraHover) { _extraHover = false; _headerCheckHover = false; }
            base.UpdateHover(p);
        }

        protected override void OnHoverChanged(Point p)
        {
            _checkHover = false;
            UpdateCheckHover(p);
            Cursor = _checkHover ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnHoverSameRow(Point p)
        {
            bool old = _checkHover;
            UpdateCheckHover(p);
            if (old != _checkHover)
            {
                Cursor = _checkHover ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        private void UpdateCheckHover(Point p)
        {
            if (_hover < 0 || !IsReady(_items[_hover])) { _checkHover = false; return; }
            float[] c = Cols();
            var cb = CheckCellRect(0, c[0], RowRect(_hover));
            _checkHover = HitCheck(p.X, p.Y, cb);
        }

        protected override void OnRowClick(int row, MouseEventArgs e)
        {
            BackupInfo b = _items[row];
            if (!IsReady(b)) return;
            float[] c = Cols();
            var cb = CheckCellRect(0, c[0], RowRect(row));
            if (HitCheck(e.X, e.Y, cb))
            {
                bool now = CheckedProvider != null && CheckedProvider(b);
                var h = CheckToggled;
                if (h != null) h(b, !now);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && e.Y < HeaderH && !InScrollbar(e.Location))
            {
                var cb = HeaderCheckRect();
                var hit = new RectangleF(cb.X - 4, 0, cb.Width + 8, HeaderH);
                if (hit.Contains(e.Location))
                {
                    Focus();
                    if (HeaderEnabled)
                    {
                        bool on = HeaderCheckState() != true;
                        var h = HeaderCheckToggled;
                        if (h != null) h(on);
                    }
                    return;
                }
            }
            base.OnMouseDown(e);
        }

        // ===== Форматирование размера =====

        public static string FormatSize(long n)
        {
            string[] units = { "Б", "КБ", "МБ", "ГБ", "ТБ" };
            double d = n;
            int u = 0;
            while (d >= 1024 && u < units.Length - 1) { d /= 1024; u++; }
            if (u == 0) return ((long)d).ToString() + " " + units[u];
            string fmt = d >= 100 ? "0" : (d >= 10 ? "0.#" : "0.00");
            return d.ToString(fmt, System.Globalization.CultureInfo.GetCultureInfo("ru-RU")) + " " + units[u];
        }
    }
}
