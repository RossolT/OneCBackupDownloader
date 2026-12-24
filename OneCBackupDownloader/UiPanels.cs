using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace OneCBackupDownloader
{
    /// <summary>Карточка со скруглёнными углами и необязательной «шапкой».</summary>
    public class CardPanel : ThemedControl
    {
        public int HeaderHeight { get; set; }
        public int Radius { get; set; } = 12;

        /// <summary>Скругляет нижние углы дочернего контрола (чтобы таблица не вылезала за скругление карточки).</summary>
        protected static void RoundBottomRegion(Control child)
        {
            if (child.Width <= 0 || child.Height <= 0) return;
            using (var p = Ui.RoundRect(new RectangleF(0, 0, child.Width, child.Height), 0, 0, 11, 11))
                child.Region = new Region(p);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            var outer = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = Ui.RoundRect(outer, Radius))
            {
                using (var b = new SolidBrush(Theme.Panel)) g.FillPath(b, path);
                if (HeaderHeight > 0)
                {
                    GraphicsState old = g.Save();
                    g.SetClip(path);
                    using (var hb = new SolidBrush(Theme.PanelHead)) g.FillRectangle(hb, 0, 0, Width, HeaderHeight);
                    g.Restore(old);
                }
                using (var pen = new Pen(Theme.Border, 1f)) g.DrawPath(pen, path);
            }
            if (HeaderHeight > 0)
            {
                using (var pen = new Pen(Theme.BorderSoft, 1f))
                    g.DrawLine(pen, 1, HeaderHeight, Width - 2, HeaderHeight);
                OnPaintHeader(g, new Rectangle(1, 1, Width - 2, HeaderHeight - 1));
            }
        }

        protected virtual void OnPaintHeader(Graphics g, Rectangle header) { }
    }

    /// <summary>Карточка-шаг с номером, заголовком и подзаголовком.</summary>
    public class StepPanel : CardPanel
    {
        public const int PanelHeaderH = 56;

        private int _step;
        private string _title = "";
        private string _titleOrg = "";
        private string _subtitle = "";

        protected int HeaderTextRight { get; set; }

        public string Title { get { return _title; } set { _title = value ?? ""; } }
        public string TitleOrg { get { return _titleOrg; } set { _titleOrg = value ?? ""; } }
        public string Subtitle { get { return _subtitle; } set { _subtitle = value ?? ""; } }

        protected StepPanel()
        {
            HeaderHeight = PanelHeaderH;
            HeaderTextRight = 0;
        }

        public void SetStep(int step, string title, string titleOrg, string subtitle)
        {
            _step = step; _title = title ?? ""; _titleOrg = titleOrg ?? ""; _subtitle = subtitle ?? "";
            Invalidate();
        }

        public void SetTexts(string titleOrg, string subtitle)
        {
            _titleOrg = titleOrg ?? ""; _subtitle = subtitle ?? "";
            Invalidate();
        }

        public void SetHeaderTitle(string titleOrg, string subtitle)
        {
            SetTexts(titleOrg, subtitle);
        }

        protected override void OnPaintHeader(Graphics g, Rectangle header)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            var circle = new RectangleF(header.X + 14, header.Y + (header.Height - 24) / 2f, 24, 24);
            using (var p = Ui.RoundRect(circle, 12f))
            {
                using (var b = new SolidBrush(Theme.AccentSoft)) g.FillPath(b, p);
                using (var pen = new Pen(Theme.AccentBd, 1f)) g.DrawPath(pen, p);
            }
            Ui.Text(g, _step.ToString(), Fonts.SmallBold, Theme.AccentFg, circle, Ui.CenterFlags);

            float x0 = circle.Right + 10;
            float right = HeaderTextRight > 0 ? HeaderTextRight : Width - 20;
            float titleY = header.Y + 9;
            float subY = titleY + 20;

            float x = x0;
            float avail = right - x;
            if (avail > 10)
            {
                Size ts = Ui.Measure(_title, Fonts.Title);
                if (string.IsNullOrEmpty(_titleOrg) || ts.Width + 40 > avail)
                {
                    Ui.Text(g, _title, Fonts.Title, Theme.Text, new RectangleF(x, titleY, avail, 19), Ui.LeftFlags);
                }
                else
                {
                    Ui.Text(g, _title, Fonts.Title, Theme.Text, new RectangleF(x, titleY, ts.Width + 2, 19), Ui.PlainLeft);
                    x += ts.Width + 5;
                    Size ss = Ui.Measure("·", Fonts.TitleRegular);
                    Ui.Text(g, "·", Fonts.TitleRegular, Theme.Muted2, new RectangleF(x, titleY, ss.Width + 2, 19), Ui.PlainLeft);
                    x += ss.Width + 5;
                    Ui.Text(g, _titleOrg, Fonts.TitleRegular, Theme.Muted, new RectangleF(x, titleY, right - x, 19), Ui.LeftFlags);
                }
            }
            Ui.Text(g, _subtitle, Fonts.Small, Theme.Muted, new RectangleF(x0, subY, Math.Max(10, right - x0), 17), Ui.LeftFlags);
        }

        /// <summary>Рисует «шапку» таблицы: отступы и заголовок колонки.</summary>
        protected static void DrawHeaderCell(Graphics g, Rectangle header, string text, float x, float width, bool rightAlign = false, string tooltipHint = null)
        {
            var r = new RectangleF(x + 10, header.Y, width - 20, header.Height);
            Ui.Text(g, text, Fonts.Caps, Theme.Muted2, r, rightAlign ? Ui.RightFlags : Ui.LeftFlags);
        }
    }

    /// <summary>Шаг 1: список баз с фильтром типа копии и кнопкой «Скачать свежие».</summary>
    public class AppsPanel : StepPanel
    {
        public const string TypeLabelText = "Тип копии";
        private const string FullSubtitle = "Галочка — скачать свежую копию · Клик — показать копии · ПКМ — меню";
        private const string ShortSubtitle = "Галочка — свежая копия · Клик — копии · ПКМ — меню";

        public readonly SelectBox TypeFilter = new SelectBox();
        public readonly UiButton DownloadBtn = new UiButton();
        public readonly AppsTable Table = new AppsTable();

        private int _typeLabelX, _typeLabelW;

        public AppsPanel()
        {
            SetStep(1, "Базы", "", "Галочка — скачать свежую копию · Клик — показать копии · ПКМ — меню");

            TypeFilter.Surface = Surface.PanelHead;
            TypeFilter.Items = new[] { "Любой", "Плановая", "Ручная", "Техническая" };
            TypeFilter.SelectedIndex = 0;

            DownloadBtn.Kind = ButtonKind.Primary;
            DownloadBtn.Glyph = Glyph.Download;
            DownloadBtn.GlyphSize = 16;
            DownloadBtn.Surface = Surface.PanelHead;
            DownloadBtn.Text = "Скачать свежие (0)";
            DownloadBtn.Height = 36;

            Table.Surface = Surface.Panel;

            Controls.Add(Table);
            Controls.Add(TypeFilter);
            Controls.Add(DownloadBtn);
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int toolsRight = Width - 1 - 12;
            const int btnH = 36;
            DownloadBtn.FitWidth(14, 0, btnH);
            DownloadBtn.Location = new Point(toolsRight - DownloadBtn.Width, 1 + (PanelHeaderH - 2 - btnH) / 2);
            TypeFilter.SetBounds(DownloadBtn.Left - 8 - TypeFilter.Width, 1 + (PanelHeaderH - 2 - 34) / 2, 118, 34);

            _typeLabelW = Ui.Measure(TypeLabelText, Fonts.Small).Width;
            _typeLabelX = TypeFilter.Left - 7 - _typeLabelW;
            HeaderTextRight = _typeLabelX - 12;

            Table.SetBounds(1, PanelHeaderH + 1, Width - 2, Math.Max(10, Height - PanelHeaderH - 2));
            RoundBottomRegion(Table);

            string wantSub = Width < 1000 ? ShortSubtitle : FullSubtitle;
            if (Subtitle != wantSub) SetTexts("", wantSub);
        }

        protected override void OnPaintHeader(Graphics g, Rectangle header)
        {
            base.OnPaintHeader(g, header);
            Ui.Text(g, TypeLabelText, Fonts.Small, Theme.Muted, new RectangleF(_typeLabelX, TypeFilter.Top, _typeLabelW + 4, TypeFilter.Height), Ui.PlainLeft);
        }
    }

    /// <summary>Шаг 2: резервные копии выбранной базы.</summary>
    public class BackupsPanel : StepPanel
    {
        public readonly UiButton ClearBtn = new UiButton();
        public readonly UiButton ReloadBtn = new UiButton();
        public readonly UiButton DownloadBtn = new UiButton();
        public readonly BackupsTable Table = new BackupsTable();

        private enum HeadMode { NoApp, Loading, Loaded, Error }
        private HeadMode _mode = HeadMode.NoApp;
        private string _headOrg = "";
        private int _cntTotal, _cntReady, _cntHere;

        public BackupsPanel()
        {
            SetStep(2, "Резервные копии", "выберите базу в таблице выше",
                "Кликните по строке базы, чтобы загрузить список её резервных копий");

            ClearBtn.Kind = ButtonKind.Ghost;
            ClearBtn.Glyph = Glyph.Trash;
            ClearBtn.GlyphSize = 17;
            ClearBtn.IconOnly = true;
            ClearBtn.Size = new Size(34, 34);
            ClearBtn.Surface = Surface.PanelHead;

            ReloadBtn.Kind = ButtonKind.Secondary;
            ReloadBtn.Glyph = Glyph.Refresh;
            ReloadBtn.GlyphSize = 14;
            ReloadBtn.Font = Fonts.BtnSmall;
            ReloadBtn.Text = "Обновить список";
            ReloadBtn.Height = 34;
            ReloadBtn.Surface = Surface.PanelHead;

            DownloadBtn.Kind = ButtonKind.Primary;
            DownloadBtn.Glyph = Glyph.Download;
            DownloadBtn.GlyphSize = 16;
            DownloadBtn.Text = "Скачать отмеченные (0)";
            DownloadBtn.Height = 36;
            DownloadBtn.Surface = Surface.PanelHead;

            Table.Surface = Surface.Panel;

            Controls.Add(Table);
            Controls.Add(ClearBtn);
            Controls.Add(ReloadBtn);
            Controls.Add(DownloadBtn);
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int toolsRight = Width - 1 - 12;
            const int areaH = PanelHeaderH - 2;
            DownloadBtn.FitWidth(14, 0, 36);
            DownloadBtn.Location = new Point(toolsRight - DownloadBtn.Width, 1 + (areaH - 36) / 2);
            ReloadBtn.FitWidth(10, 0, 34);
            ReloadBtn.Location = new Point(DownloadBtn.Left - 8 - ReloadBtn.Width, 1 + (areaH - 34) / 2);
            ClearBtn.SetBounds(ReloadBtn.Left - 8 - 34, 1 + (areaH - 34) / 2, 34, 34);

            HeaderTextRight = ClearBtn.Left - 12;

            Table.SetBounds(1, PanelHeaderH + 1, Width - 2, Math.Max(10, Height - PanelHeaderH - 2));
            RoundBottomRegion(Table);
            UpdateHeader();
        }

        public static string OrgTitle(AppInfo app)
        {
            if (app == null) return "";
            string name = app.Name ?? "";
            return string.IsNullOrEmpty(app.CustomerName) ? name : app.CustomerName + " / " + name;
        }

        public void ShowNoAppHeader()
        {
            _mode = HeadMode.NoApp;
            UpdateHeader();
        }

        public void ShowLoadingHeader(AppInfo app)
        {
            _mode = HeadMode.Loading;
            _headOrg = OrgTitle(app);
            UpdateHeader();
        }

        public void ShowLoadedHeader(AppInfo app, int total, int ready, int here)
        {
            _mode = HeadMode.Loaded;
            _headOrg = OrgTitle(app);
            _cntTotal = total; _cntReady = ready; _cntHere = here;
            UpdateHeader();
        }

        public void ShowErrorHeader(AppInfo app)
        {
            _mode = HeadMode.Error;
            _headOrg = OrgTitle(app);
            UpdateHeader();
        }

        private void UpdateHeader()
        {
            string titleOrg, sub;
            switch (_mode)
            {
                case HeadMode.Loading:
                    titleOrg = _headOrg;
                    sub = "Загрузка списка копий…";
                    break;
                case HeadMode.Error:
                    titleOrg = _headOrg;
                    sub = "Не удалось загрузить список копий — нажмите «Обновить список»";
                    break;
                case HeadMode.Loaded:
                    titleOrg = _headOrg;
                    sub = Width < 1000
                        ? $"Копий: {_cntTotal} · готовых: {_cntReady} · отмечено у базы: {_cntHere}"
                        : $"Копий: {_cntTotal} · готовых: {_cntReady} · отмечено у базы: {_cntHere} · выбор сохраняется";
                    break;
                default:
                    titleOrg = "выберите базу в таблице выше";
                    sub = "Кликните по строке базы, чтобы загрузить список её резервных копий";
                    break;
            }
            if (TitleOrg != titleOrg || Subtitle != sub) SetTexts(titleOrg, sub);
        }
    }

    /// <summary>Боковая панель: бренд, токен, сервисные ссылки и карточка папки загрузок.</summary>
    public class SidebarPanel : ThemedControl
    {
        public const int SidebarWidth = 258;
        private const int PadX = 14;
        private const int InnerPad = 18;
        private const string HintText = "Токен API 1С:ГРМ хранится локально в зашифрованном виде (DPAPI).";

        public readonly InputBox TokenBox = new InputBox();
        public readonly UiButton LoadAppsBtn = new UiButton();
        public readonly UiButton OpenFolderLink = new UiButton();
        public readonly UiButton ToggleLogLink = new UiButton();
        public readonly UiButton ThemeBtn = new UiButton();
        public readonly UiButton ChangeFolderBtn = new UiButton();
        public readonly UiButton OpenFolderBtn = new UiButton();

        private string _folderPath = "";
        private bool _tokenSaved;
        private int _appsCount, _checkedCount, _backupsCount;
        private Rectangle _pathRect;
        private string _lastTip;

        public UiToolTip ToolTip { get; set; }

        public SidebarPanel()
        {
            Surface = Surface.Sidebar;

            TokenBox.Surface = Surface.Sidebar;
            TokenBox.Placeholder = "Вставьте Bearer-токен";
            TokenBox.PasswordVisibilityChanged += (s, e) => UpdatePathTooltip(PointToClient(MousePosition));

            SetupButton(LoadAppsBtn, ButtonKind.Primary, Glyph.Refresh, 16, "Обновить список баз", Fonts.Btn, 36, Surface.Sidebar);
            SetupButton(OpenFolderLink, ButtonKind.Ghost, Glyph.Folder, 18, "Открыть папку загрузок", Fonts.Base, 36, Surface.Sidebar);
            SetupButton(ToggleLogLink, ButtonKind.Ghost, Glyph.Log, 18, "Журнал событий", Fonts.Base, 36, Surface.Sidebar);
            SetupButton(ThemeBtn, ButtonKind.Ghost, Glyph.Sun, 18, "Светлая тема", Fonts.Base, 36, Surface.Sidebar);
            SetupButton(ChangeFolderBtn, ButtonKind.Secondary, Glyph.Pencil, 13, "Изменить", Fonts.BtnSmall, 30, Surface.Panel);
            SetupButton(OpenFolderBtn, ButtonKind.Secondary, Glyph.External, 13, "Открыть", Fonts.BtnSmall, 30, Surface.Panel);

            OpenFolderLink.AlignLeft = true;
            ToggleLogLink.AlignLeft = true;
            ToggleLogLink.HintText = "Ctrl+L";
            ThemeBtn.AlignLeft = true;
            ToggleLogLink.TextPadding = 10;

            Controls.Add(TokenBox);
            Controls.Add(LoadAppsBtn);
            Controls.Add(OpenFolderLink);
            Controls.Add(ToggleLogLink);
            Controls.Add(ThemeBtn);
            Controls.Add(ChangeFolderBtn);
            Controls.Add(OpenFolderBtn);

            UpdateThemeLink();
        }

        private static void SetupButton(UiButton b, ButtonKind kind, Glyph glyph, int glyphSize, string text, Font font, int height, Surface surface)
        {
            b.Kind = kind;
            b.Glyph = glyph;
            b.GlyphSize = glyphSize;
            b.Text = text;
            b.Font = font;
            b.Height = height;
            b.Surface = surface;
        }

        public string FolderPath
        {
            get { return _folderPath; }
            set { _folderPath = value ?? ""; Invalidate(); }
        }

        public bool TokenSaved
        {
            get { return _tokenSaved; }
            set { if (_tokenSaved != value) { _tokenSaved = value; Invalidate(); } }
        }

        public void SetStats(int apps, int checkedApps, int backups)
        {
            if (_appsCount == apps && _checkedCount == checkedApps && _backupsCount == backups) return;
            _appsCount = apps; _checkedCount = checkedApps; _backupsCount = backups;
            Invalidate();
        }

        public void UpdateThemeLink()
        {
            bool dark = Theme.Kind == ThemeKind.Dark;
            ThemeBtn.Glyph = dark ? Glyph.Sun : Glyph.Moon;
            ThemeBtn.Text = dark ? "Светлая тема" : "Тёмная тема";
            var tip = ToolTip;
            if (tip != null) tip.SetToolTip(ThemeBtn, dark ? "Переключить на светлую тему" : "Переключить на тёмную тему");
        }

        public void UpdateTokenTooltip()
        {
            var tip = ToolTip;
            if (tip != null && TokenBox.IsHandleCreated)
                tip.SetToolTip(TokenBox, TokenBox.Masked ? "Показать токен" : "Скрыть токен");
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int w = Width - PadX * 2;
            TokenBox.SetBounds(PadX, 101, w, 36);
            LoadAppsBtn.SetBounds(PadX, 145, w, 36);
            OpenFolderLink.SetBounds(PadX, 255, w, 36);
            ToggleLogLink.SetBounds(PadX, 293, w, 36);
            ThemeBtn.SetBounds(PadX, 331, w, 36);

            Rectangle card = FolderCardRect;
            int bw = (w - 24 - 6) / 2;
            ChangeFolderBtn.SetBounds(card.X + 12, card.Y + 75, bw, 30);
            OpenFolderBtn.SetBounds(card.X + 12 + bw + 6, card.Y + 75, bw, 30);
        }

        private Rectangle FolderCardRect
        {
            get { return new Rectangle(PadX, Height - 157, Width - PadX * 2, 143); }
        }

        private void UpdatePathTooltip(Point p)
        {
            var tip = ToolTip;
            if (tip == null) return;
            string t = _pathRect.Contains(p) && !string.IsNullOrEmpty(_folderPath) ? _folderPath : null;
            if (t != _lastTip)
            {
                _lastTip = t;
                tip.SetToolTip(this, t);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            UpdatePathTooltip(e.Location);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            UpdatePathTooltip(new Point(-1, -1));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (var pen = new Pen(Theme.BorderSoft, 1f)) g.DrawLine(pen, Width - 1, 0, Width - 1, Height);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            // --- Бренд ---
            Glyphs.DrawAppTile(g, new RectangleF(InnerPad, 18, 42, 42));
            Ui.Text(g, "1C Backup", Fonts.Brand, Theme.Text, new RectangleF(71, 18, Width - 71 - 8, 22), Ui.PlainLeft);
            if (!string.IsNullOrEmpty(AppVersion.Display))
                Ui.Text(g, AppVersion.Display, Fonts.TinyBold, Theme.Muted2, new RectangleF(71, 20, Width - 71 - InnerPad, 18), Ui.RightFlags);
            Ui.Text(g, "Скачивание резервных копий", Fonts.Small, Theme.Muted, new RectangleF(71, 40, Width - 71 - 6, 18), Ui.LeftFlags);

            // --- Подключение ---
            Ui.Text(g, "ПОДКЛЮЧЕНИЕ", Fonts.Caps, Theme.Muted2, new RectangleF(InnerPad, 78, 140, 16), Ui.PlainLeft);
            string stateText = _tokenSaved ? "Токен сохранён" : "Токен не сохранён";
            Size sts = Ui.Measure(stateText, Fonts.TinyBold);
            float sx = Width - InnerPad - (sts.Width + 11);
            Color stateColor = _tokenSaved ? Theme.GreenFg : Theme.Muted2;
            using (var b = new SolidBrush(stateColor)) g.FillEllipse(b, sx, 83.5f, 6, 6);
            Ui.Text(g, stateText, Fonts.TinyBold, stateColor, new RectangleF(sx + 11, 78, sts.Width + 4, 16), Ui.PlainLeft);

            // --- Подсказка под кнопкой ---
            float hintY = 189;
            var hintLines = Ui.Wrap(HintText, Fonts.Tiny, Width - PadX * 2 - 8);
            for (int i = 0; i < hintLines.Count && i < 2; i++)
                Ui.Text(g, hintLines[i], Fonts.Tiny, Theme.Muted2, new RectangleF(InnerPad, hintY + i * 15, Width - PadX * 2 - 8, 15), Ui.PlainLeft);

            // --- Сервис ---
            Ui.Text(g, "СЕРВИС", Fonts.Caps, Theme.Muted2, new RectangleF(InnerPad, 233, 140, 15), Ui.PlainLeft);

            // --- Карточка папки ---
            Rectangle card = FolderCardRect;
            Ui.DrawRound(g, new RectangleF(card.X + 0.5f, card.Y + 0.5f, card.Width - 1f, card.Height - 1f), 12f, Theme.Panel, Theme.Border);
            Glyphs.Draw(g, Glyph.Folder, new RectangleF(card.X + 12, card.Y + 13, 13, 13), Theme.AccentFg, 2.0f);
            Ui.Text(g, "ПАПКА ЗАГРУЗОК", Fonts.Caps, Theme.Muted2, new RectangleF(card.X + 12 + 19, card.Y + 12, card.Width - 24 - 19, 15), Ui.PlainLeft);

            int pathX = card.X + 12, pathY = card.Y + 35, pathW = card.Width - 24;
            _pathRect = new Rectangle(card.X + 6, pathY - 4, card.Width - 12, 40);
            string path = string.IsNullOrEmpty(_folderPath) ? "Не задана" : _folderPath;
            List<string> lines = Ui.Wrap(path, Fonts.MonoSmall, pathW);
            if (lines.Count > 2)
            {
                string rest = string.Join(" ", lines.GetRange(1, lines.Count - 1).ToArray());
                lines.RemoveRange(1, lines.Count - 1);
                lines.Add(Ui.Clamp(rest, Fonts.MonoSmall, pathW));
            }
            for (int i = 0; i < lines.Count; i++)
                Ui.Text(g, lines[i], Fonts.MonoSmall, string.IsNullOrEmpty(_folderPath) ? Theme.Muted2 : Theme.Text2,
                    new RectangleF(pathX, pathY + i * 16, pathW + 2, 16), Ui.PlainLeft);

            // --- Статистика ---
            float statY = card.Y + 111;
            float sx2 = card.X + 12;
            sx2 = DrawStat(g, sx2, statY, "Баз:", _appsCount.ToString());
            sx2 = DrawStat(g, sx2, statY, "·", null);
            sx2 = DrawStat(g, sx2, statY, "Отмечено:", _checkedCount.ToString());
            DrawStat(g, card.X + 12, statY + 15, "Отмечено копий:", _backupsCount.ToString());
        }

        private static float DrawStat(Graphics g, float x, float y, string caption, string value)
        {
            if (value == null)
            {
                Size ds = Ui.Measure(caption, Fonts.Tiny);
                Ui.Text(g, caption, Fonts.Tiny, Theme.Muted2, new RectangleF(x, y, ds.Width + 2, 16), Ui.PlainLeft);
                return x + ds.Width + 4;
            }
            Size cs = Ui.Measure(caption, Fonts.Tiny);
            Ui.Text(g, caption, Fonts.Tiny, Theme.Muted, new RectangleF(x, y, cs.Width + 2, 16), Ui.PlainLeft);
            x += cs.Width + 3;
            Size vs = Ui.Measure(value, Fonts.TinyBold);
            Ui.Text(g, value, Fonts.TinyBold, Theme.Text2, new RectangleF(x, y, vs.Width + 2, 16), Ui.PlainLeft);
            return x + vs.Width + 4;
        }
    }

    /// <summary>Надпись «Обновлено: чч:мм:сс» в правой части верхней панели.</summary>
    public class UpdatedLabel : ThemedControl
    {
        private string _value = "—";

        public string Value
        {
            get { return _value; }
            set { if (_value != value) { _value = value ?? ""; Invalidate(); } }
        }

        public int PreferredWidth
        {
            get { return Ui.Measure("Обновлено: ", Fonts.Small).Width + Ui.Measure(_value, Fonts.MonoSmall).Width + 4; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            const string caption = "Обновлено: ";
            Size cs = Ui.Measure(caption, Fonts.Small);
            Size vs = Ui.Measure(_value, Fonts.MonoSmall);
            float total = cs.Width + vs.Width;
            float x = Width - total - 2;
            Ui.Text(g, caption, Fonts.Small, Theme.Muted, new RectangleF(x, 0, cs.Width + 4, Height), Ui.PlainLeft);
            Ui.Text(g, _value, Fonts.MonoSmall, Theme.Text2, new RectangleF(x + cs.Width, 0, vs.Width + 4, Height), Ui.PlainLeft);
        }
    }

    public enum ProgressState { Idle, Active, Done, Stopped }

    /// <summary>Карточка прогресса загрузки: текущий файл, процент, полоса, кнопка «Прервать».</summary>
    public class ProgressCard : ThemedControl
    {
        public const int PreferredHeight = 70;

        public readonly UiButton CancelBtn = new UiButton();

        private ProgressState _state = ProgressState.Idle;
        private string _count = "", _title = "", _org = "", _sub = "", _pctText = "—";
        private float _target, _shown;
        private bool _marquee;
        private int _marqueePhase;
        private readonly Timer _timer;

        public ProgressCard()
        {
            CancelBtn.Kind = ButtonKind.Danger;
            CancelBtn.Glyph = Glyph.X;
            CancelBtn.GlyphSize = 13;
            CancelBtn.Font = Fonts.BtnSmall;
            CancelBtn.Surface = Surface.Panel;
            CancelBtn.Text = "Прервать";
            CancelBtn.Enabled = false;
            CancelBtn.FitWidth(10, 0, 34);
            Controls.Add(CancelBtn);

            _timer = new Timer { Interval = 30 };
            _timer.Tick += (s, e) => OnTick();
        }

        public ProgressState State { get { return _state; } }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _timer.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            CancelBtn.FitWidth(10, 0, 34);
            CancelBtn.Location = new Point(Math.Max(10, Width - 12 - CancelBtn.Width), 11);
        }

        private void EnsureTimer()
        {
            if (!_timer.Enabled) _timer.Start();
        }

        public void ShowIdle(string title, string sub)
        {
            _state = ProgressState.Idle; _count = ""; _title = title ?? ""; _org = ""; _sub = sub ?? ""; _pctText = "—";
            _target = 0f; _shown = 0f; _marquee = false; _timer.Stop();
            Invalidate();
        }

        public void ShowActive(string count, string title, string org, string sub, int percent, bool marquee = false)
        {
            _state = ProgressState.Active; _count = count ?? ""; _title = title ?? ""; _org = org ?? ""; _sub = sub ?? "";
            _marquee = marquee;
            if (marquee)
            {
                _pctText = "…";
            }
            else
            {
                int p = Math.Max(0, Math.Min(100, percent));
                _target = p / 100f;
                _pctText = p + "%";
            }
            EnsureTimer();
            Invalidate();
        }

        public void SetSub(string sub)
        {
            _sub = sub ?? "";
            Invalidate();
        }

        /// <summary>percent &lt; 0 — размер файла неизвестен, показываем «бегущую» полосу.</summary>
        public void UpdateProgress(int percent, string sub = null)
        {
            if (sub != null) _sub = sub;
            if (percent < 0)
            {
                _marquee = true;
                _pctText = "…";
            }
            else
            {
                int p = Math.Max(0, Math.Min(100, percent));
                _marquee = false;
                _target = p / 100f;
                _pctText = p + "%";
            }
            EnsureTimer();
            Invalidate();
        }

        public void ShowDone(string title, string sub)
        {
            _state = ProgressState.Done; _count = ""; _title = title ?? ""; _org = ""; _sub = sub ?? ""; _pctText = "100%";
            _marquee = false;
            if (_shown < _target) _target = Math.Max(_target, _shown);
            _target = 1f;
            EnsureTimer();
            Invalidate();
        }

        public void ShowStopped(string title, string sub)
        {
            _state = ProgressState.Stopped; _count = ""; _title = title ?? ""; _org = ""; _sub = sub ?? ""; _pctText = "—";
            if (_marquee) _target = 0.35f;
            _marquee = false;
            _shown = _target;
            _timer.Stop();
            Invalidate();
        }

        private void OnTick()
        {
            if (_marquee)
            {
                _marqueePhase = (_marqueePhase + 2) % 100;
                Invalidate();
                return;
            }
            float diff = _target - _shown;
            if (Math.Abs(diff) > 0.002f)
            {
                _shown += diff * 0.28f;
                if (Math.Abs(_target - _shown) <= 0.004f) _shown = _target;
                Invalidate();
            }
            if (Math.Abs(_target - _shown) <= 0.004f)
            {
                _shown = _target;
                _timer.Stop();
                Invalidate();
            }
        }

        protected override void OnThemeChanged()
        {
            CancelBtn.Surface = Surface.Panel;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            var outer = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = Ui.RoundRect(outer, 12f))
            {
                using (var b = new SolidBrush(Theme.Panel)) g.FillPath(b, path);
                if (_state == ProgressState.Active)
                    using (var pen = new Pen(Theme.A(Theme.Accent, 150), 1.5f)) g.DrawPath(pen, path);
                else
                    using (var pen = new Pen(Theme.Border, 1f)) g.DrawPath(pen, path);
            }

            Color iconFg, iconBg, pctColor;
            Glyph icon;
            switch (_state)
            {
                case ProgressState.Active: iconFg = Theme.AccentFg; iconBg = Theme.AccentSoft; pctColor = Theme.AccentFg; icon = Glyph.Download; break;
                case ProgressState.Done: iconFg = Theme.GreenFg; iconBg = Theme.GreenBg; pctColor = Theme.GreenFg; icon = Glyph.Check; break;
                case ProgressState.Stopped: iconFg = Theme.AmberFg; iconBg = Theme.AmberBg; pctColor = Theme.AmberFg; icon = Glyph.X; break;
                default: iconFg = Theme.AccentFg; iconBg = Theme.AccentSoft; pctColor = Theme.Muted2; icon = Glyph.Download; break;
            }

            // Иконка состояния
            var iconRect = new RectangleF(14, 13, 30, 30);
            Ui.FillRound(g, iconRect, 8f, iconBg);
            Glyphs.Draw(g, icon, new RectangleF(iconRect.X + 6.5f, iconRect.Y + 6.5f, 17, 17), iconFg, 2.2f);

            // Процент
            var pctRect = new RectangleF(CancelBtn.Left - 10 - 58, 11, 58, 34);
            Ui.Text(g, _pctText, Fonts.BaseBold, pctColor, pctRect, Ui.RightFlags);

            // Заголовок
            float textX = 54;
            if (textX > Width - 60) textX = Width - 60;
            float textRight = pctRect.Left - 6;
            float x = textX;
            if (!string.IsNullOrEmpty(_count))
            {
                Size cs = Ui.Measure(_count, Fonts.BaseBold);
                Ui.Text(g, _count, Fonts.BaseBold, _state == ProgressState.Active ? Theme.AccentFg : Theme.Text2,
                    new RectangleF(x, 11, cs.Width + 4, 18), Ui.PlainLeft);
                x += cs.Width + 5;
            }
            float avail = textRight - x;
            if (avail > 8)
            {
                Size ts = Ui.Measure(_title, Fonts.BaseBold);
                if (string.IsNullOrEmpty(_org) || ts.Width + 50 > avail)
                {
                    Ui.Text(g, _title, Fonts.BaseBold, Theme.Text, new RectangleF(x, 11, avail, 18), Ui.LeftFlags);
                }
                else
                {
                    Ui.Text(g, _title, Fonts.BaseBold, Theme.Text, new RectangleF(x, 11, ts.Width + 2, 18), Ui.PlainLeft);
                    x += ts.Width;
                    const string sep = "  — ";
                    Size ss = Ui.Measure(sep, Fonts.Base);
                    Ui.Text(g, sep, Fonts.Base, Theme.Muted2, new RectangleF(x, 11, ss.Width + 2, 18), Ui.PlainLeft);
                    x += ss.Width;
                    Ui.Text(g, _org, Fonts.Base, Theme.Muted, new RectangleF(x, 11, textRight - x, 18), Ui.LeftFlags);
                }
                Ui.Text(g, _sub, Fonts.Small, Theme.Muted, new RectangleF(textX, 29, Math.Max(10, textRight - textX), 17), Ui.LeftFlags);
            }

            // Полоса прогресса
            var track = new RectangleF(14, 52, Math.Max(10, Width - 14 - 12), 6);
            Ui.DrawRound(g, track, 3f, Theme.Input, Theme.BorderSoft);
            var inner = new RectangleF(track.X + 1, track.Y + 1, track.Width - 2, track.Height - 2);
            if (inner.Width <= 2) return;

            Color c1, c2;
            if (_state == ProgressState.Done) { c1 = Color.FromArgb(46, 160, 67); c2 = Color.FromArgb(63, 185, 80); }
            else if (_state == ProgressState.Stopped) { c1 = Color.FromArgb(176, 136, 0); c2 = Color.FromArgb(227, 160, 8); }
            else { c1 = Color.FromArgb(47, 129, 247); c2 = Color.FromArgb(56, 189, 248); }

            GraphicsState st = g.Save();
            using (var clip = Ui.RoundRect(inner, 2.5f)) g.SetClip(clip, CombineMode.Intersect);
            if (_marquee && _state == ProgressState.Active)
            {
                float bw = Math.Max(40f, inner.Width * 0.3f);
                float t = (_marqueePhase % 100) / 100f;
                float bx = inner.X - bw + t * (inner.Width + bw);
                FillGradient(g, new RectangleF(bx, inner.Y, bw, inner.Height), c1, c2);
            }
            else if (_shown > 0.001f)
            {
                float fw = Math.Max(inner.Height, inner.Width * _shown);
                if (fw > inner.Width) fw = inner.Width;
                FillGradient(g, new RectangleF(inner.X, inner.Y, fw, inner.Height), c1, c2);
            }
            g.Restore(st);
        }

        private static void FillGradient(Graphics g, RectangleF r, Color c1, Color c2)
        {
            if (r.Width <= 0) return;
            using (var lg = new LinearGradientBrush(new RectangleF(r.X, r.Y, r.Width + 1, r.Height), c1, c2, 0f))
                g.FillRectangle(lg, r);
        }
    }

    public enum LogLevel { Info, Ok, Warn, Error, Head }

    /// <summary>Панель журнала: сворачиваемая «шапка», цветные строки с переносом и своим скроллбаром.</summary>
    public class LogPanel : ThemedControl
    {
        public const int HeaderH = 36;
        public const int HeightExpanded = 126;
        public const int HeightCompact = 88;
        public const int HeightCollapsed = 36;
        private const int PadX = 14, PadTop = 6, PadBottom = 6, ScrollW = 10, LineH = 18;

        private struct Entry { public DateTime Time; public string Text; public LogLevel Level; }
        private class WLine { public int EntryIndex; public bool First; public string Text; }

        private readonly List<Entry> _entries = new List<Entry>();
        private readonly List<WLine> _wrapped = new List<WLine>();
        private int _wrappedEntries;
        private int _wrapWidth = -1;
        private int _scrollY, _maxScroll, _contentH;
        private bool _needScrollbar, _atBottom = true;
        private bool _collapsed;
        private bool _thumbHover;
        private bool _thumbDrag;
        private int _dragOffset;
        private readonly int _timeWidth;

        public readonly UiButton ClearBtn = new UiButton();
        public readonly UiButton CollapseBtn = new UiButton();

        public event EventHandler CollapseToggled;

        public LogPanel()
        {
            _timeWidth = Ui.Measure("00:00:00", Fonts.Log).Width;

            ClearBtn.Kind = ButtonKind.Ghost;
            ClearBtn.Glyph = Glyph.Trash;
            ClearBtn.GlyphSize = 13;
            ClearBtn.Font = Fonts.BtnSmall;
            ClearBtn.Text = "Очистить";
            ClearBtn.Surface = Surface.PanelHead;
            ClearBtn.Height = 28;
            ClearBtn.Click += (s, e) => Clear();
            ClearBtn.TabIndex = 0;

            CollapseBtn.Kind = ButtonKind.Ghost;
            CollapseBtn.Glyph = Glyph.ChevronDown;
            CollapseBtn.GlyphSize = 15;
            CollapseBtn.IconOnly = true;
            CollapseBtn.Size = new Size(28, 28);
            CollapseBtn.Surface = Surface.PanelHead;
            CollapseBtn.Click += (s, e) => ToggleCollapsed();
            CollapseBtn.TabIndex = 0;

            Controls.Add(ClearBtn);
            Controls.Add(CollapseBtn);
        }

        public int Count { get { return _entries.Count; } }

        public bool Collapsed
        {
            get { return _collapsed; }
            set
            {
                if (_collapsed == value) return;
                _collapsed = value;
                CollapseBtn.Glyph = _collapsed ? Glyph.ChevronUp : Glyph.ChevronDown;
                CollapseBtn.Invalidate();
                var tip = _tip;
                if (tip != null) tip.SetToolTip(CollapseBtn, _collapsed ? "Развернуть журнал" : "Свернуть журнал");
                Invalidate();
            }
        }

        private UiToolTip _tip;
        public UiToolTip ToolTip
        {
            get { return _tip; }
            set
            {
                _tip = value;
                if (value != null) value.SetToolTip(CollapseBtn, _collapsed ? "Развернуть журнал" : "Свернуть журнал");
            }
        }

        public void ToggleCollapsed()
        {
            Collapsed = !Collapsed;
            var h = CollapseToggled;
            if (h != null) h(this, EventArgs.Empty);
        }

        public void Append(string msg, LogLevel level = LogLevel.Info)
        {
            _entries.Add(new Entry { Time = DateTime.Now, Text = msg ?? "", Level = level });
            if (_entries.Count > 4000)
            {
                _entries.RemoveRange(0, _entries.Count - 4000);
                _wrapped.Clear();
                _wrappedEntries = 0;
                _wrapWidth = -1;
            }
            _atBottom = true;
            Invalidate();
        }

        public void Clear()
        {
            _entries.Clear();
            _wrapped.Clear();
            _wrappedEntries = 0;
            _wrapWidth = -1;
            _scrollY = 0; _maxScroll = 0; _contentH = 0;
            _atBottom = true;
            Invalidate();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            CollapseBtn.SetBounds(Width - 6 - 28, (HeaderH - 1 - 28) / 2, 28, 28);
            ClearBtn.FitWidth(10, 0, 28);
            ClearBtn.Location = new Point(CollapseBtn.Left - 2 - ClearBtn.Width, (HeaderH - 1 - 28) / 2);
        }

        private static Font FontFor(LogLevel level)
        {
            return level == LogLevel.Head ? Fonts.LogBold : Fonts.Log;
        }

        private static Color ColorFor(LogLevel level)
        {
            switch (level)
            {
                case LogLevel.Ok: return Theme.GreenFg;
                case LogLevel.Warn: return Theme.AmberFg;
                case LogLevel.Error: return Theme.RedFg;
                case LogLevel.Head: return Theme.AccentFg;
                default: return Theme.Text2;
            }
        }

        private void EnsureWrapped(int msgWidth)
        {
            if (_wrapWidth != msgWidth)
            {
                _wrapWidth = msgWidth;
                _wrapped.Clear();
                _wrappedEntries = 0;
            }
            for (int i = _wrappedEntries; i < _entries.Count; i++)
            {
                Entry en = _entries[i];
                List<string> lines = Ui.Wrap(en.Text, FontFor(en.Level), msgWidth);
                for (int k = 0; k < lines.Count; k++)
                    _wrapped.Add(new WLine { EntryIndex = i, First = k == 0, Text = lines[k] });
            }
            _wrappedEntries = _entries.Count;
        }

        private void Reflow(int viewW, int viewH)
        {
            int msgWidth = Math.Max(40, viewW - PadX * 2 - ScrollW - _timeWidth - 8);
            EnsureWrapped(msgWidth);
            _contentH = PadTop + _wrapped.Count * LineH + PadBottom;
            _needScrollbar = _contentH > viewH;
            _maxScroll = Math.Max(0, _contentH - viewH);
            if (_atBottom) _scrollY = _maxScroll;
            _scrollY = Math.Max(0, Math.Min(_maxScroll, _scrollY));
        }

        private int ViewHeight { get { return Math.Max(0, Height - HeaderH - 1); } }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            var outer = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = Ui.RoundRect(outer, 12f))
            {
                using (var b = new SolidBrush(Theme.Panel)) g.FillPath(b, path);
                GraphicsState old = g.Save();
                g.SetClip(path);
                using (var hb = new SolidBrush(Theme.PanelHead)) g.FillRectangle(hb, 0, 0, Width, HeaderH);
                g.Restore(old);
                if (_entries.Count > 0 && Height > HeaderH + 2)
                {
                    GraphicsState clip = g.Save();
                    g.SetClip(new RectangleF(1, HeaderH + 1, Width - 2, Height - HeaderH - 2), CombineMode.Intersect);
                    PaintBody(g, new Rectangle(1, HeaderH + 1, Width - 2, Height - HeaderH - 2));
                    g.Restore(clip);
                }
                using (var pen = new Pen(Theme.Border, 1f)) g.DrawPath(pen, path);
            }
            using (var pen = new Pen(Theme.BorderSoft, 1f)) g.DrawLine(pen, 1, HeaderH, Width - 2, HeaderH);

            // Шапка
            float cy = (HeaderH - 1) / 2f;
            Glyphs.Draw(g, Glyph.Log, new RectangleF(14, cy - 7.5f, 15, 15), Theme.Muted, 1.9f);
            const string title = "Журнал";
            Size ts = Ui.Measure(title, Fonts.SmallBold);
            Ui.Text(g, title, Fonts.SmallBold, Theme.Text2, new RectangleF(36, 0, ts.Width + 4, HeaderH - 1), Ui.PlainLeft);
            string countText = _entries.Count + " " + Plural(_entries.Count, "строка", "строки", "строк");
            Ui.Text(g, countText, Fonts.Tiny, Theme.Muted2, new RectangleF(36 + ts.Width + 7, 0, 120, HeaderH - 1), Ui.PlainLeft);
        }

        private void PaintBody(Graphics g, Rectangle body)
        {
            Reflow(body.Width, body.Height);
            if (_wrapped.Count == 0) return;

            int msgOffset = PadX + _timeWidth + 8;
            int first = Math.Max(0, (_scrollY - PadTop) / LineH);

            // TextRenderer (GDI) не учитывает GDI+-обрезку Graphics.SetClip и рисует текст
            // поверх шапки/нижней границы, если строка видна частично. Поэтому выводим
            // только строки, которые целиком помещаются в тело журнала.
            for (int i = first; i < _wrapped.Count; i++)
            {
                float y = body.Top + PadTop + i * LineH - _scrollY;
                if (y + LineH > body.Bottom) break;
                if (y < body.Top) continue;
                WLine wl = _wrapped[i];
                Entry en = _entries[wl.EntryIndex];
                if (wl.First)
                    Ui.Text(g, en.Time.ToString("HH:mm:ss"), Fonts.Log, Theme.Muted2, new RectangleF(body.X + PadX, y, _timeWidth + 4, LineH), Ui.PlainLeft);
                Ui.Text(g, wl.Text, FontFor(en.Level), ColorFor(en.Level), new RectangleF(body.X + msgOffset, y, body.Width - msgOffset - PadX - ScrollW, LineH), Ui.PlainLeft);
            }

            if (_needScrollbar && _maxScroll > 0)
            {
                float trackTop = body.Top + 4, trackH = body.Height - 8;
                float thumbH = Math.Max(28f, trackH * body.Height / Math.Max(1, _contentH));
                float thumbY = trackTop + (trackH - thumbH) * _scrollY / _maxScroll;
                float x = Width - 8;
                using (var b = new SolidBrush(_thumbHover || _thumbDrag ? Theme.Muted2 : Theme.Border))
                using (var path = Ui.RoundRect(new RectangleF(x - 3, thumbY, 6, thumbH), 3f))
                    g.FillPath(b, path);
            }
        }

        private Rectangle ThumbRect()
        {
            int viewH = ViewHeight;
            if (!_needScrollbar || _maxScroll <= 0 || viewH <= 20) return Rectangle.Empty;
            float trackTop = HeaderH + 1 + 4, trackH = viewH - 8;
            float thumbH = Math.Max(28f, trackH * viewH / Math.Max(1, _contentH));
            float thumbY = trackTop + (trackH - thumbH) * _scrollY / _maxScroll;
            return new Rectangle(Width - 14, (int)thumbY, 12, (int)thumbH);
        }

        private void SetScroll(int value)
        {
            int v = Math.Max(0, Math.Min(_maxScroll, value));
            if (v == _scrollY) return;
            _scrollY = v;
            _atBottom = _scrollY >= _maxScroll - 1;
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (Collapsed || _maxScroll <= 0) return;
            int lines = SystemInformation.MouseWheelScrollLines;
            if (lines <= 0) lines = 3;
            SetScroll(_scrollY - Math.Sign(e.Delta) * lines * LineH);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || Collapsed || !_needScrollbar) return;
            Rectangle thumb = ThumbRect();
            if (thumb.Contains(e.Location))
            {
                _thumbDrag = true;
                _dragOffset = e.Y - thumb.Y;
                Capture = true;
            }
            else if (e.X >= Width - ScrollW && e.Y > HeaderH + 1)
            {
                // клик по дорожке — перемещаем ползунок центром в точку клика
                int viewH = ViewHeight;
                float trackTop = HeaderH + 5, trackH = viewH - 8;
                float thumbH = Math.Max(28f, trackH * viewH / Math.Max(1, _contentH));
                float rel = (e.Y - thumbH / 2f - trackTop) / Math.Max(1f, trackH - thumbH);
                SetScroll((int)(rel * _maxScroll));
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_thumbDrag)
            {
                int viewH = ViewHeight;
                float trackTop = HeaderH + 5, trackH = viewH - 8;
                float thumbH = Math.Max(28f, trackH * viewH / Math.Max(1, _contentH));
                float rel = (e.Y - _dragOffset - trackTop) / Math.Max(1f, trackH - thumbH);
                SetScroll((int)(rel * _maxScroll));
                return;
            }
            bool h = _needScrollbar && ThumbRect().Contains(e.Location);
            if (h != _thumbHover)
            {
                _thumbHover = h;
                Cursor = h ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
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

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_thumbHover)
            {
                _thumbHover = false;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        public static string Plural(int n, string one, string few, string many)
        {
            int m = Math.Abs(n) % 100;
            int m1 = m % 10;
            if (m > 10 && m < 20) return many;
            if (m1 > 1 && m1 < 5) return few;
            if (m1 == 1) return one;
            return many;
        }
    }
}
