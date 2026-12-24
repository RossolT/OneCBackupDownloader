using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace OneCBackupDownloader
{
    public enum ThemeKind { Dark, Light }

    /// <summary>Тип поверхности, на которой лежит контрол (для заливки фона).</summary>
    public enum Surface { Bg, Sidebar, Panel, PanelHead, Input }

    /// <summary>Палитра оформления (тёмная / светлая) и подписка на её смену.</summary>
    public static class Theme
    {
        public static ThemeKind Kind { get; private set; } = ThemeKind.Dark;
        public static event Action Changed;

        public static Color Bg, Sidebar, Panel, PanelHead, Input, RowHover, RowSelected, Border, BorderSoft;
        public static Color Text, Text2, Muted, Muted2, Accent, AccentHover, AccentSoft, AccentBd, AccentFg, TabActive;
        public static Color GreenFg, GreenBg, GreenBd, AmberFg, AmberBg, AmberBd;
        public static Color RedFg, RedBg, RedBd, VioletFg, VioletBg, VioletBd;
        public static Color CyanFg, CyanBg, CyanBd, GrayFg, GrayBg, GrayBd;

        static Theme() { Apply(ThemeKind.Dark, false); }

        public static void Set(ThemeKind kind)
        {
            if (Kind == kind) return;
            Apply(kind, true);
        }

        private static void Apply(ThemeKind kind, bool notify)
        {
            Kind = kind;
            if (kind == ThemeKind.Dark)
            {
                Bg = C(10, 17, 32); Sidebar = C(13, 23, 41); Panel = C(15, 27, 47); PanelHead = C(18, 32, 58);
                Input = C(10, 20, 37); RowHover = C(21, 37, 63); RowSelected = C(24, 44, 80);
                Border = C(30, 48, 80); BorderSoft = C(24, 39, 63);
                Text = C(232, 238, 248); Text2 = C(185, 200, 221); Muted = C(130, 152, 184); Muted2 = C(97, 120, 151);
                Accent = C(47, 129, 247); AccentHover = C(74, 147, 255); AccentSoft = A(Accent, 41); AccentBd = A(Accent, 102); AccentFg = C(108, 178, 255);
                TabActive = C(28, 47, 82);
                GreenFg = C(86, 211, 100); GreenBg = A(C(63, 185, 80), 36); GreenBd = A(C(63, 185, 80), 89);
                AmberFg = C(227, 179, 65); AmberBg = A(C(227, 160, 8), 36); AmberBd = A(C(227, 160, 8), 89);
                RedFg = C(255, 123, 114); RedBg = A(C(248, 81, 73), 31); RedBd = A(C(248, 81, 73), 102);
                VioletFg = C(196, 181, 253); VioletBg = A(C(167, 139, 250), 36); VioletBd = A(C(167, 139, 250), 89);
                CyanFg = C(125, 211, 252); CyanBg = A(C(56, 189, 248), 33); CyanBd = A(C(56, 189, 248), 89);
                GrayFg = Muted; GrayBg = A(C(130, 152, 184), 31); GrayBd = A(C(130, 152, 184), 77);
            }
            else
            {
                Bg = C(238, 242, 248); Sidebar = C(255, 255, 255); Panel = C(255, 255, 255); PanelHead = C(245, 248, 252);
                Input = C(245, 248, 252); RowHover = C(241, 245, 251); RowSelected = C(228, 239, 255);
                Border = C(215, 224, 237); BorderSoft = C(232, 237, 245);
                Text = C(21, 35, 58); Text2 = C(51, 70, 95); Muted = C(94, 115, 145); Muted2 = C(133, 151, 178);
                Accent = C(31, 111, 235); AccentHover = C(24, 95, 208); AccentSoft = A(Accent, 26); AccentBd = A(Accent, 89); AccentFg = C(31, 111, 235);
                TabActive = C(228, 239, 255);
                GreenFg = C(26, 127, 55); GreenBg = A(GreenFg, 26); GreenBd = A(GreenFg, 77);
                AmberFg = C(154, 103, 0); AmberBg = A(AmberFg, 26); AmberBd = A(AmberFg, 77);
                RedFg = C(207, 34, 46); RedBg = A(RedFg, 20); RedBd = A(RedFg, 77);
                VioletFg = C(109, 79, 216); VioletBg = A(VioletFg, 26); VioletBd = A(VioletFg, 77);
                CyanFg = C(11, 127, 179); CyanBg = A(CyanFg, 26); CyanBd = A(CyanFg, 77);
                GrayFg = Muted; GrayBg = A(Muted, 26); GrayBd = A(Muted, 71);
            }
            if (notify) Changed?.Invoke();
        }

        public static Color SurfaceColor(Surface surface)
        {
            switch (surface)
            {
                case Surface.Sidebar: return Sidebar;
                case Surface.Panel: return Panel;
                case Surface.PanelHead: return PanelHead;
                case Surface.Input: return Input;
                default: return Bg;
            }
        }

        private static Color C(int r, int g, int b) => Color.FromArgb(255, r, g, b);
        public static Color A(Color c, int alpha) => Color.FromArgb(alpha, c.R, c.G, c.B);

        public static Color Mix(Color a, Color b, double t)
        {
            return Color.FromArgb(
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t));
        }
    }

    /// <summary>Версия приложения из метаданных сборки.</summary>
    public static class AppVersion
    {
        public static readonly string Display = BuildDisplay();

        private static string BuildDisplay()
        {
            Version v = typeof(AppVersion).Assembly.GetName().Version;
            if (v == null) return "";
            string text = v.Revision > 0
                ? v.ToString()
                : (v.Build > 0 ? v.Major + "." + v.Minor + "." + v.Build : v.Major + "." + v.Minor);
            return "v" + text;
        }
    }

    /// <summary>Шрифты интерфейса (px → pt: pt = px * 0.75).</summary>
    public static class Fonts
    {
        public static readonly Font Base = new Font("Segoe UI", 9.75F);
        public static readonly Font BaseBold = new Font("Segoe UI", 9.75F, FontStyle.Bold);
        public static readonly Font SemiBold = MakeSemi(9.75F);
        public static readonly Font SemiBoldSmall = MakeSemi(9F);
        public static readonly Font Small = new Font("Segoe UI", 9F);
        public static readonly Font SmallBold = new Font("Segoe UI", 9F, FontStyle.Bold);
        public static readonly Font Tiny = new Font("Segoe UI", 8.25F);
        public static readonly Font TinyBold = new Font("Segoe UI", 8.25F, FontStyle.Bold);
        public static readonly Font Caps = new Font("Segoe UI", 8F, FontStyle.Bold);
        public static readonly Font Title = new Font("Segoe UI", 10.5F, FontStyle.Bold);
        public static readonly Font TitleRegular = new Font("Segoe UI", 10.5F);
        public static readonly Font Brand = new Font("Segoe UI", 12F, FontStyle.Bold);
        public static readonly Font Btn = new Font("Segoe UI", 9.75F, FontStyle.Bold);
        public static readonly Font BtnSmall = new Font("Segoe UI", 9F, FontStyle.Bold);
        public static readonly Font Mono = new Font("Consolas", 9F);
        public static readonly Font MonoSmall = new Font("Consolas", 8.5F);
        public static readonly Font MonoBold = new Font("Consolas", 8.5F, FontStyle.Bold);
        public static readonly Font Log = new Font("Consolas", 8.75F);
        public static readonly Font LogBold = new Font("Consolas", 8.75F, FontStyle.Bold);

        private static Font MakeSemi(float pt)
        {
            try { return new Font(new FontFamily("Segoe UI Semibold"), pt); }
            catch { return new Font("Segoe UI", pt, FontStyle.Bold); }
        }
    }

    public enum Glyph
    {
        None, Download, Refresh, Eye, EyeOff, Key, Folder, External, Pencil, Log,
        Sun, Moon, Search, ChevronDown, ChevronUp, ChevronRight, Trash, X, Check, Warn, Minus,
        Info, Copy
    }

    /// <summary>Векторные иконки (сетка 24×24), рисуются кодом без внешних ресурсов.</summary>
    public static class Glyphs
    {
        public static void Draw(Graphics g, Glyph glyph, RectangleF r, Color color, float stroke = 2.0f)
        {
            if (glyph == Glyph.None) return;
            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float s = Math.Min(r.Width, r.Height) / 24f;
            g.TranslateTransform(r.X + (r.Width - 24f * s) / 2f, r.Y + (r.Height - 24f * s) / 2f);
            g.ScaleTransform(s, s);

            using (var pen = new Pen(color, stroke) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            using (var path = new GraphicsPath())
            {
                switch (glyph)
                {
                    case Glyph.Download:
                        g.DrawLine(pen, 12, 3.5f, 12, 14.5f);
                        g.DrawLines(pen, new[] { new PointF(7, 10), new PointF(12, 15), new PointF(17, 10) });
                        g.DrawLine(pen, 4.5f, 19.5f, 19.5f, 19.5f);
                        break;
                    case Glyph.Refresh:
                        path.AddArc(4, 4, 16, 16, -62, 300);
                        g.DrawPath(pen, path);
                        g.DrawLines(pen, new[] { new PointF(20, 4.5f), new PointF(20, 10.5f), new PointF(14, 10.5f) });
                        break;
                    case Glyph.Eye:
                    case Glyph.EyeOff:
                        path.AddBezier(2.5f, 12, 6, 6.5f, 9, 5.5f, 12, 5.5f);
                        path.AddBezier(12, 5.5f, 15, 5.5f, 18, 6.5f, 21.5f, 12);
                        path.AddBezier(21.5f, 12, 18, 17.5f, 15, 18.5f, 12, 18.5f);
                        path.AddBezier(12, 18.5f, 9, 18.5f, 6, 17.5f, 2.5f, 12);
                        path.AddEllipse(9, 9, 6, 6);
                        g.DrawPath(pen, path);
                        if (glyph == Glyph.EyeOff) g.DrawLine(pen, 4, 4, 20, 20);
                        break;
                    case Glyph.Key:
                        path.AddEllipse(4, 11, 8, 8);
                        g.DrawPath(pen, path);
                        g.DrawLine(pen, 9.6f, 12.6f, 20, 3);
                        g.DrawLines(pen, new[] { new PointF(17, 3), new PointF(20, 3), new PointF(20, 6) });
                        g.DrawLine(pen, 14, 9.5f, 16, 11.5f);
                        break;
                    case Glyph.Folder:
                        path.AddLines(new[]
                        {
                            new PointF(3, 19), new PointF(3, 6), new PointF(9, 6), new PointF(11, 8),
                            new PointF(21, 8), new PointF(21, 19), new PointF(3, 19)
                        });
                        g.DrawPath(pen, path);
                        break;
                    case Glyph.External:
                        g.DrawLines(pen, new[] { new PointF(14, 4), new PointF(20, 4), new PointF(20, 10) });
                        g.DrawLine(pen, 20, 4, 11, 13);
                        g.DrawLines(pen, new[] { new PointF(18, 14), new PointF(18, 19), new PointF(5, 19), new PointF(5, 6), new PointF(10, 6) });
                        break;
                    case Glyph.Pencil:
                        path.AddLines(new[]
                        {
                            new PointF(4, 20), new PointF(4, 16), new PointF(15.5f, 4.5f), new PointF(19.5f, 8.5f),
                            new PointF(8, 20), new PointF(4, 20)
                        });
                        g.DrawPath(pen, path);
                        g.DrawLine(pen, 13.5f, 6.5f, 17.5f, 10.5f);
                        break;
                    case Glyph.Log:
                        g.DrawLine(pen, 4, 6, 20, 6);
                        g.DrawLine(pen, 4, 12, 20, 12);
                        g.DrawLine(pen, 4, 18, 14, 18);
                        break;
                    case Glyph.Sun:
                        path.AddEllipse(8, 8, 8, 8);
                        g.DrawPath(pen, path);
                        g.DrawLine(pen, 12, 2, 12, 4); g.DrawLine(pen, 12, 20, 12, 22);
                        g.DrawLine(pen, 4.9f, 4.9f, 6.3f, 6.3f); g.DrawLine(pen, 17.7f, 17.7f, 19.1f, 19.1f);
                        g.DrawLine(pen, 2, 12, 4, 12); g.DrawLine(pen, 20, 12, 22, 12);
                        g.DrawLine(pen, 4.9f, 19.1f, 6.3f, 17.7f); g.DrawLine(pen, 17.7f, 6.3f, 19.1f, 4.9f);
                        break;
                    case Glyph.Moon:
                        // Серп: внешняя дуга (слева направо через верх) и внутренняя дуга, вырезающая правую часть.
                        path.AddArc(4, 4, 16, 16, 250, 220);
                        path.AddArc(6.29f, 1f, 22, 22, 223f, -86f);
                        path.CloseFigure();
                        g.DrawPath(pen, path);
                        break;
                    case Glyph.Search:
                        path.AddEllipse(4, 4, 14, 14);
                        g.DrawPath(pen, path);
                        g.DrawLine(pen, 20, 20, 16.5f, 16.5f);
                        break;
                    case Glyph.ChevronDown:
                        g.DrawLines(pen, new[] { new PointF(6, 9), new PointF(12, 15), new PointF(18, 9) });
                        break;
                    case Glyph.ChevronUp:
                        g.DrawLines(pen, new[] { new PointF(6, 15), new PointF(12, 9), new PointF(18, 15) });
                        break;
                    case Glyph.ChevronRight:
                        g.DrawLines(pen, new[] { new PointF(9, 6), new PointF(15, 12), new PointF(9, 18) });
                        break;
                    case Glyph.Info:
                        path.AddEllipse(3, 3, 18, 18);
                        g.DrawPath(pen, path);
                        g.DrawLine(pen, 12, 11, 12, 17);
                        using (var b = new SolidBrush(color)) g.FillEllipse(b, 10.9f, 6.6f, 2.2f, 2.2f);
                        break;
                    case Glyph.Copy:
                        path.AddLines(new[]
                        {
                            new PointF(9, 9), new PointF(20, 9), new PointF(20, 20), new PointF(9, 20), new PointF(9, 9)
                        });
                        g.DrawPath(pen, path);
                        g.DrawLines(pen, new[] { new PointF(15, 5), new PointF(4, 5), new PointF(4, 16), new PointF(5, 16) });
                        break;
                    case Glyph.Trash:
                        g.DrawLine(pen, 4, 7, 20, 7);
                        g.DrawLines(pen, new[] { new PointF(9, 7), new PointF(9, 5), new PointF(15, 5), new PointF(15, 7) });
                        g.DrawLines(pen, new[] { new PointF(6, 7), new PointF(7, 19), new PointF(17, 19), new PointF(18, 7) });
                        g.DrawLine(pen, 10, 11, 10, 16);
                        g.DrawLine(pen, 14, 11, 14, 16);
                        break;
                    case Glyph.X:
                        g.DrawLine(pen, 6, 6, 18, 18);
                        g.DrawLine(pen, 18, 6, 6, 18);
                        break;
                    case Glyph.Check:
                        g.DrawLines(pen, new[] { new PointF(5, 12.5f), new PointF(9.5f, 17), new PointF(19, 7.5f) });
                        break;
                    case Glyph.Warn:
                        path.AddLines(new[] { new PointF(12, 4), new PointF(21.5f, 20), new PointF(2.5f, 20), new PointF(12, 4) });
                        g.DrawPath(pen, path);
                        g.DrawLine(pen, 12, 10, 12, 14);
                        using (var b = new SolidBrush(color)) g.FillEllipse(b, 11, 16.2f, 2, 2);
                        break;
                    case Glyph.Minus:
                        g.DrawLine(pen, 6, 12, 18, 12);
                        break;
                }
            }
            g.Restore(state);
        }

        /// <summary>Иконка приложения в боковой панели: тёмная плитка, красный знак «1С» и голубые буквы «ГРМ» поверх него.</summary>
        public static void DrawAppTile(Graphics g, RectangleF r)
        {
            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float scale = r.Width / 256f;
            g.TranslateTransform(r.X, r.Y);
            g.ScaleTransform(scale, scale);

            // Тёмная плитка с тонким ободком
            using (var tile = Ui.RoundRect(new RectangleF(8, 8, 240, 240), 55))
            {
                using (var lg = new LinearGradientBrush(new RectangleF(0, 0, 256, 256),
                           Color.FromArgb(255, 32, 42, 64), Color.FromArgb(255, 5, 10, 20), 55f))
                {
                    var blend = new ColorBlend(3)
                    {
                        Colors = new[] { Color.FromArgb(255, 32, 42, 64), Color.FromArgb(255, 11, 19, 34), Color.FromArgb(255, 5, 10, 20) },
                        Positions = new[] { 0f, 0.55f, 1f }
                    };
                    lg.InterpolationColors = blend;
                    g.FillPath(lg, tile);
                }
                using (var border = new Pen(Color.FromArgb(170, 140, 172, 235), 5f))
                    g.DrawPath(border, Ui.RoundRect(new RectangleF(10, 10, 236, 236), 53f));
            }

            // Красный знак «1С»
            using (var one = CenteredTextPath("1" + (char)0x0421, 114f, 108f, 104f))
            {
                RectangleF tb = one.GetBounds();
                using (var brush = new LinearGradientBrush(
                           new RectangleF(tb.X, tb.Y - 1, tb.Width, tb.Height + 2),
                           Color.FromArgb(255, 255, 96, 80), Color.FromArgb(255, 190, 24, 26), 90f))
                {
                    var blend = new ColorBlend(3)
                    {
                        Colors = new[] { Color.FromArgb(255, 255, 96, 80), Color.FromArgb(255, 240, 52, 44), Color.FromArgb(255, 190, 24, 26) },
                        Positions = new[] { 0f, 0.5f, 1f }
                    };
                    brush.InterpolationColors = blend;
                    g.FillPath(brush, one);
                }
            }

            // Голубые буквы «ГРМ» поверх «1С»
            using (var grm = CenteredTextPath("ГРМ", 72f, 148f, 167f))
            {
                using (var outline = new Pen(Color.FromArgb(255, 7, 11, 21), 11f) { LineJoin = LineJoin.Round })
                    g.DrawPath(outline, grm);
                RectangleF gb = grm.GetBounds();
                using (var brush = new LinearGradientBrush(
                           new RectangleF(gb.X, gb.Y - 1, gb.Width, gb.Height + 2),
                           Color.FromArgb(255, 178, 243, 255), Color.FromArgb(255, 38, 132, 255), 90f))
                {
                    var blend = new ColorBlend(3)
                    {
                        Colors = new[] { Color.FromArgb(255, 178, 243, 255), Color.FromArgb(255, 84, 200, 255), Color.FromArgb(255, 38, 132, 255) },
                        Positions = new[] { 0f, 0.5f, 1f }
                    };
                    brush.InterpolationColors = blend;
                    g.FillPath(brush, grm);
                }
            }
            g.Restore(state);
        }

        private static GraphicsPath CenteredTextPath(string text, float emSize, float cx, float cy)
        {
            var path = new GraphicsPath();
            using (var family = new FontFamily("Segoe UI"))
                path.AddString(text, family, (int)FontStyle.Bold, emSize, new PointF(0, 0), StringFormat.GenericTypographic);
            RectangleF b = path.GetBounds();
            using (var m = new Matrix())
            {
                m.Translate(cx - (b.X + b.Width / 2f), cy - (b.Y + b.Height / 2f));
                path.Transform(m);
            }
            return path;
        }
    }

    public enum BadgeTone { Green, Amber, Red, Blue, Violet, Cyan, Gray }

    /// <summary>Общие примитивы отрисовки: скругления, чекбоксы, бейджи, текст с многоточием.</summary>
    public static class Ui
    {
        public const TextFormatFlags LeftFlags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
        public const TextFormatFlags RightFlags = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
        public const TextFormatFlags CenterFlags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
        public const TextFormatFlags PlainLeft = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

        public static GraphicsPath RoundRect(RectangleF r, float radius) => RoundRect(r, radius, radius, radius, radius);

        public static GraphicsPath RoundRect(RectangleF r, float tl, float tr, float br, float bl)
        {
            var p = new GraphicsPath();
            float max = Math.Max(0f, Math.Min(r.Width, r.Height) / 2f);
            tl = Math.Max(0f, Math.Min(tl, max));
            tr = Math.Max(0f, Math.Min(tr, max));
            br = Math.Max(0f, Math.Min(br, max));
            bl = Math.Max(0f, Math.Min(bl, max));

            float x = r.X, y = r.Y, w = r.Width, h = r.Height;
            // дуги соединяются прямыми; при нулевом радиусе угол остаётся прямым
            p.AddLine(x + tl, y, x + w - tr, y);
            if (tr > 0) p.AddArc(x + w - tr * 2, y, tr * 2, tr * 2, 270, 90);
            p.AddLine(x + w, y + tr, x + w, y + h - br);
            if (br > 0) p.AddArc(x + w - br * 2, y + h - br * 2, br * 2, br * 2, 0, 90);
            p.AddLine(x + w - br, y + h, x + bl, y + h);
            if (bl > 0) p.AddArc(x, y + h - bl * 2, bl * 2, bl * 2, 90, 90);
            p.AddLine(x, y + h - bl, x, y + tl);
            if (tl > 0) p.AddArc(x, y, tl * 2, tl * 2, 180, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRound(Graphics g, RectangleF r, float radius, Color color)
        {
            using (var p = RoundRect(r, radius))
            using (var b = new SolidBrush(color))
                g.FillPath(b, p);
        }

        public static void DrawRound(Graphics g, RectangleF r, float radius, Color fill, Color border)
        {
            using (var p = RoundRect(r, radius))
            {
                if (fill.A > 0) using (var b = new SolidBrush(fill)) g.FillPath(b, p);
                if (border.A > 0) using (var pen = new Pen(border, 1f)) g.DrawPath(pen, p);
            }
        }

        public static Size Measure(string text, Font font)
        {
            return TextRenderer.MeasureText(text ?? "", font, new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }

        public static void Text(Graphics g, string text, Font font, Color color, RectangleF rect, TextFormatFlags flags = LeftFlags)
        {
            if (string.IsNullOrEmpty(text) || rect.Width <= 1) return;
            TextRenderer.DrawText(g, text, font, Rectangle.Round(rect), color, flags);
        }

        /// <summary>Чекбокс 16×16: state = true / false / null (неопределённое состояние).</summary>
        public static void Check(Graphics g, RectangleF r, bool? state, bool enabled, bool hover)
        {
            float dim = enabled ? 1f : 0.4f;
            bool on = state == true;
            bool ind = state == null;
            Color accent = enabled ? Theme.Accent : Theme.Mix(Theme.Accent, Theme.Panel, 0.55);
            Color baseBorder = enabled ? (hover ? Theme.AccentFg : Theme.Muted2) : Theme.Muted2;
            Color border = (on || ind) ? accent : Theme.Mix(baseBorder, Theme.Panel, 1 - dim);

            using (var path = RoundRect(r, 4f))
            {
                if (on || ind)
                {
                    using (var b = new SolidBrush(accent)) g.FillPath(b, path);
                }
                using (var pen = new Pen(border, 1.5f)) g.DrawPath(pen, path);
            }
            if (on)
            {
                var old = g.Save();
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var pen = new Pen(Color.FromArgb(enabled ? 255 : 140, 255, 255, 255), 2.1f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                {
                    g.DrawLines(pen, new[]
                    {
                        new PointF(r.X + r.Width * 0.24f, r.Y + r.Height * 0.52f),
                        new PointF(r.X + r.Width * 0.43f, r.Y + r.Height * 0.71f),
                        new PointF(r.X + r.Width * 0.78f, r.Y + r.Height * 0.31f)
                    });
                }
                g.Restore(old);
            }
            else if (ind)
            {
                var old = g.Save();
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var b = new SolidBrush(Color.FromArgb(enabled ? 255 : 140, 255, 255, 255)))
                    g.FillRectangle(b, r.X + r.Width * 0.22f, r.Y + r.Height * 0.44f, r.Width * 0.56f, r.Height * 0.13f);
                g.Restore(old);
            }
        }

        public static void Tone(BadgeTone tone, out Color fg, out Color bg, out Color bd)
        {
            switch (tone)
            {
                case BadgeTone.Green: fg = Theme.GreenFg; bg = Theme.GreenBg; bd = Theme.GreenBd; break;
                case BadgeTone.Amber: fg = Theme.AmberFg; bg = Theme.AmberBg; bd = Theme.AmberBd; break;
                case BadgeTone.Red: fg = Theme.RedFg; bg = Theme.RedBg; bd = Theme.RedBd; break;
                case BadgeTone.Blue: fg = Theme.AccentFg; bg = Theme.AccentSoft; bd = Theme.AccentBd; break;
                case BadgeTone.Violet: fg = Theme.VioletFg; bg = Theme.VioletBg; bd = Theme.VioletBd; break;
                case BadgeTone.Cyan: fg = Theme.CyanFg; bg = Theme.CyanBg; bd = Theme.CyanBd; break;
                default: fg = Theme.GrayFg; bg = Theme.GrayBg; bd = Theme.GrayBd; break;
            }
        }

        /// <summary>Ширина бейджа-«пилюли» с данным текстом.</summary>
        public static float BadgeWidth(string text, bool dot)
        {
            Size ts = Measure(text, Fonts.SmallBold);
            return ts.Width + 18 + (dot ? 12 : 0);
        }

        /// <summary>Бейдж-«пилюля». Возвращает ширину нарисованного бейджа.</summary>
        public static float Badge(Graphics g, float x, float yCenter, string text, BadgeTone tone, bool dot)
        {
            Color fg, bg, bd;
            Tone(tone, out fg, out bg, out bd);
            Size ts = Measure(text, Fonts.SmallBold);
            float w = ts.Width + 18 + (dot ? 12 : 0);
            float h = 22;
            var rect = new RectangleF(x, yCenter - h / 2f, w, h);
            using (var p = RoundRect(rect, 11f))
            {
                using (var b = new SolidBrush(bg)) g.FillPath(b, p);
                using (var pen = new Pen(bd, 1f)) g.DrawPath(pen, p);
            }
            float tx = x + 9;
            var old = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (dot)
            {
                using (var b = new SolidBrush(fg)) g.FillEllipse(b, tx + 0.5f, yCenter - 3f, 6, 6);
                tx += 12;
            }
            g.Restore(old);
            Text(g, text, Fonts.SmallBold, fg, new RectangleF(tx, yCenter - 9, ts.Width + 4, 18), PlainLeft);
            return w;
        }

        /// <summary>Разбивает текст на строки по ширине (по словам, слишком длинные слова — по символам).</summary>
        public static List<string> Wrap(string text, Font font, int maxWidth)
        {
            var lines = new List<string>();
            if (text == null) text = "";
            if (maxWidth < 10) maxWidth = 10;
            int start = 0;
            while (true)
            {
                if (start >= text.Length)
                {
                    if (lines.Count == 0) lines.Add("");
                    break;
                }
                int fit = 0, lastSpace = -1;
                for (int i = start; i < text.Length; i++)
                {
                    int w = Measure(text.Substring(start, i - start + 1), font).Width;
                    if (w > maxWidth) break;
                    fit = i - start + 1;
                    if (text[i] == ' ') lastSpace = i;
                }
                if (start + fit >= text.Length)
                {
                    lines.Add(text.Substring(start));
                    break;
                }
                if (fit == 0)
                {
                    lines.Add(text.Substring(start, 1));
                    start += 1;
                    continue;
                }
                if (lastSpace > start)
                {
                    lines.Add(text.Substring(start, lastSpace - start));
                    start = lastSpace + 1;
                }
                else
                {
                    lines.Add(text.Substring(start, fit));
                    start += fit;
                }
            }
            return lines;
        }

        /// <summary>Обрезает строку с многоточием по ширине (если не помещается).</summary>
        public static string Clamp(string text, Font font, int maxWidth)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (Measure(text, font).Width <= maxWidth) return text;
            int lo = 0, hi = text.Length;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (Measure(text.Substring(0, mid).TrimEnd() + "…", font).Width <= maxWidth) lo = mid;
                else hi = mid - 1;
            }
            return lo <= 0 ? "…" : text.Substring(0, lo).TrimEnd() + "…";
        }
    }
}
