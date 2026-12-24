using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace OneCBackupDownloader
{
    /// <summary>Модальное окно «Информация о базе»: данные приложения, организации и резервных копий из API.</summary>
    public class AppInfoDialog : Form
    {
        private class Row
        {
            public string Caption;
            public string Value;
            public bool Mono;
        }

        private const int DialogW = 590;
        private const int RowH = 42;
        private const int PadX = 22;

        private readonly List<Row> _rows = new List<Row>();
        private readonly List<int> _rowTops = new List<int>();
        private readonly List<int> _sepYs = new List<int>();

        private readonly string _appName;
        private readonly string _orgName;
        private readonly string _statusText;
        private readonly BadgeTone _statusTone;
        private readonly bool _statusDot;
        private int _footerY;

        private readonly UiButton _closeBtn = new UiButton();
        private readonly UiButton _copyBtn = new UiButton();
        private readonly UiButton _okBtn = new UiButton();
        private readonly Timer _copiedTimer = new Timer { Interval = 1600 };
        private bool _copied;

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
                return cp;
            }
        }

        public AppInfoDialog(AppInfo app, CustomerInfo customer,
            BackupInfo lastBackup, int backupTotal, int backupReady, bool backupsLoaded,
            Action copyAction)
        {
            _appName = string.IsNullOrWhiteSpace(app.Name) ? "Без названия" : app.Name;
            _orgName = !string.IsNullOrWhiteSpace(app.CustomerName)
                ? app.CustomerName
                : (!string.IsNullOrWhiteSpace(customer != null ? customer.Name : null) ? customer.Name : "—");

            string st = app.Status ?? "";
            if (string.Equals(st, "active", StringComparison.OrdinalIgnoreCase))
            {
                _statusText = "Активна"; _statusTone = BadgeTone.Green; _statusDot = true;
            }
            else if (string.Equals(st, "suspended", StringComparison.OrdinalIgnoreCase))
            {
                _statusText = "Приостановлена"; _statusTone = BadgeTone.Amber; _statusDot = true;
            }
            else
            {
                _statusText = st;
                _statusTone = BadgeTone.Gray;
                _statusDot = false;
            }

            string inn = !string.IsNullOrWhiteSpace(app.CustomerInn)
                ? app.CustomerInn
                : (customer != null ? customer.Inn : "");
            string kpp = customer != null ? customer.Kpp : "";
            string innKpp = (inn ?? "").Trim();
            if (!string.IsNullOrWhiteSpace(kpp)) innKpp += (innKpp.Length > 0 ? " / " : "") + kpp.Trim();
            if (innKpp.Length == 0) innKpp = "—";

            var contacts = new List<string>();
            if (customer != null && !string.IsNullOrWhiteSpace(customer.Email)) contacts.Add(customer.Email.Trim());
            if (customer != null && !string.IsNullOrWhiteSpace(customer.Phone)) contacts.Add(customer.Phone.Trim());
            string contactsText = contacts.Count > 0 ? string.Join("  ·  ", contacts) : "—";

            string lastText = "—";
            if (backupsLoaded && lastBackup != null)
            {
                lastText = $"{lastBackup.Date.ToLocalTime():dd.MM.yyyy HH:mm} · " +
                           $"{MainForm.BackupTypeLabel(lastBackup.BackupType)} · " +
                           $"{BackupsTable.FormatSize(lastBackup.Size)}";
            }

            BuildLayout(innKpp, contactsText,
                string.IsNullOrWhiteSpace(app.ConfigurationName) ? "—" : app.ConfigurationName,
                string.IsNullOrWhiteSpace(app.Id) ? "—" : app.Id,
                string.IsNullOrWhiteSpace(app.CustomerId) ? "—" : app.CustomerId,
                backupsLoaded ? $"Всего: {backupTotal} · готовых: {backupReady}" : "Список копий ещё не загружен",
                lastText);

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            DoubleBuffered = true;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Theme.Panel;
            KeyPreview = true;
            ClientSize = new Size(DialogW, _footerY + 62);
            using (var reg = Ui.RoundRect(new RectangleF(0, 0, Width, Height), 14f))
                Region = new Region(reg);

            _closeBtn.Kind = ButtonKind.Ghost;
            _closeBtn.IconOnly = true;
            _closeBtn.Glyph = Glyph.X;
            _closeBtn.GlyphSize = 14;
            _closeBtn.Surface = Surface.Panel;
            _closeBtn.TabStop = false;
            _closeBtn.SetBounds(DialogW - 42, 9, 30, 30);
            _closeBtn.Click += (s, e) => Close();

            _copyBtn.Kind = ButtonKind.Secondary;
            _copyBtn.Glyph = Glyph.Copy;
            _copyBtn.GlyphSize = 14;
            _copyBtn.Font = Fonts.BtnSmall;
            _copyBtn.Surface = Surface.Panel;
            _copyBtn.Text = "Копировать реквизиты";
            _copyBtn.FitWidth(13, 0, 34);
            _copyBtn.Location = new Point(0, _footerY + 15);

            _okBtn.Kind = ButtonKind.Primary;
            _okBtn.Font = Fonts.BtnSmall;
            _okBtn.Surface = Surface.Panel;
            _okBtn.Text = "Закрыть";
            _okBtn.FitWidth(18, 88, 34);
            _okBtn.Location = new Point(DialogW - 18 - _okBtn.Width, _footerY + 15);
            _copyBtn.Location = new Point(_okBtn.Left - 8 - _copyBtn.Width, _footerY + 15);

            _copyBtn.Click += (s, e) =>
            {
                if (copyAction == null) return;
                copyAction();
                _copied = true;
                _copiedTimer.Stop();
                _copiedTimer.Start();
                Invalidate();
            };
            _okBtn.Click += (s, e) => Close();
            _copiedTimer.Tick += (s, e) =>
            {
                _copiedTimer.Stop();
                _copied = false;
                Invalidate();
            };

            Controls.Add(_closeBtn);
            Controls.Add(_copyBtn);
            Controls.Add(_okBtn);
        }

        private void BuildLayout(string innKpp, string contacts, string config, string appId, string customerId,
            string backupsSummary, string lastBackupText)
        {
            int y = 138;
            AddRow("ОРГАНИЗАЦИЯ", _orgName, false, ref y);
            AddRow("ИНН / КПП", innKpp, false, ref y);
            AddRow("КОНТАКТЫ", contacts, false, ref y);
            AddRow("КОНФИГУРАЦИЯ", config, false, ref y);

            y += 4; _sepYs.Add(y + 5); y += 16;

            AddRow("ID БАЗЫ", appId, true, ref y);
            AddRow("ID ОРГАНИЗАЦИИ", customerId, true, ref y);

            y += 4; _sepYs.Add(y + 5); y += 16;

            AddRow("РЕЗЕРВНЫЕ КОПИИ", backupsSummary, false, ref y);
            AddRow("ПОСЛЕДНЯЯ КОПИЯ", lastBackupText, false, ref y);

            _footerY = y + 8;
        }

        private void AddRow(string caption, string value, bool mono, ref int y)
        {
            _rows.Add(new Row { Caption = caption, Value = value ?? "—", Mono = mono });
            _rowTops.Add(y);
            y += RowH;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Theme.Panel);

            // Заголовок
            Ui.Text(g, "Информация о базе", Fonts.Title, Theme.Text,
                new RectangleF(PadX, 13, DialogW - 80, 22), Ui.PlainLeft);

            // Карточка базы: название, организация, статус
            var hero = new RectangleF(18, 50, DialogW - 36, 76);
            Ui.DrawRound(g, hero, 12f, Theme.PanelHead, Theme.BorderSoft);
            float badgeW = string.IsNullOrEmpty(_statusText) ? 0 : Ui.BadgeWidth(_statusText, _statusDot);
            float badgeBlock = badgeW > 0 ? badgeW + 14 : 0;
            Ui.Text(g, _appName, Fonts.Brand, Theme.Text,
                new RectangleF(hero.X + 16, hero.Y + 11, hero.Width - 32 - badgeBlock, 24), Ui.LeftFlags);
            Ui.Text(g, _orgName, Fonts.Base, Theme.Muted,
                new RectangleF(hero.X + 16, hero.Y + 41, hero.Width - 32, 20), Ui.LeftFlags);
            if (badgeW > 0)
                Ui.Badge(g, hero.Right - 16 - badgeW, hero.Y + hero.Height / 2f, _statusText, _statusTone, _statusDot);

            // Строки с данными
            for (int i = 0; i < _rows.Count; i++)
            {
                Row r = _rows[i];
                int top = _rowTops[i];
                Ui.Text(g, r.Caption, Fonts.Caps, Theme.Muted2,
                    new RectangleF(PadX, top, DialogW - PadX * 2, 15), Ui.PlainLeft);
                Ui.Text(g, r.Value, r.Mono ? Fonts.MonoSmall : Fonts.SemiBold, r.Mono ? Theme.Text2 : Theme.Text,
                    new RectangleF(PadX, top + 16, DialogW - PadX * 2, 20), Ui.LeftFlags);
            }

            using (var pen = new Pen(Theme.BorderSoft, 1f))
            {
                foreach (int sy in _sepYs) g.DrawLine(pen, PadX, sy, DialogW - PadX, sy);
                g.DrawLine(pen, 0, _footerY, DialogW, _footerY);
            }

            // Нижняя строка: подсказка или подтверждение копирования
            var hintRect = new RectangleF(PadX, _footerY + 15, Math.Max(40, _copyBtn.Left - PadX - 10), 34);
            if (_copied)
            {
                Glyphs.Draw(g, Glyph.Check, new RectangleF(hintRect.X, hintRect.Y + (34 - 14) / 2f, 14, 14), Theme.GreenFg, 2.2f);
                Ui.Text(g, "Скопировано", Fonts.Small, Theme.GreenFg,
                    new RectangleF(hintRect.X + 20, hintRect.Y, hintRect.Width - 20, 34), Ui.PlainLeft);
            }
            else
            {
                Ui.Text(g, "Esc — закрыть", Fonts.Small, Theme.Muted2, hintRect, Ui.PlainLeft);
            }

            using (var pen = new Pen(Theme.Border, 1f))
            using (var path = Ui.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 14f))
                g.DrawPath(pen, path);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && e.Y < 46)
            {
                ReleaseCapture();
                SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero); // WM_NCLBUTTONDOWN / HTCAPTION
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
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _copiedTimer.Stop();
            _copiedTimer.Dispose();
            base.OnFormClosed(e);
        }
    }
}
