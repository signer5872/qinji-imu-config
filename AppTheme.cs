using System;
using System.Globalization;
using Avalonia;
using Avalonia.Media;

namespace QinjiImuLinux
{
    /// <summary>Avalonia 版主题：颜色、字体与绘制辅助，保持与 Windows 版一致的视觉风格。</summary>
    internal static class AppTheme
    {
        public static readonly Color Bg = Color.FromArgb(255, 237, 241, 247);
        public static readonly Color Card = Colors.White;
        public static readonly Color Text = Color.FromArgb(255, 24, 33, 46);
        public static readonly Color TextSecondary = Color.FromArgb(255, 104, 117, 137);
        public static readonly Color TextMuted = Color.FromArgb(255, 150, 162, 180);
        public static readonly Color Border = Color.FromArgb(255, 226, 232, 241);
        public static readonly Color BorderStrong = Color.FromArgb(255, 207, 217, 231);
        public static readonly Color Accent = Color.FromArgb(255, 255, 122, 26);
        public static readonly Color AccentDark = Color.FromArgb(255, 226, 99, 8);
        public static readonly Color Blue = Color.FromArgb(255, 46, 124, 246);
        public static readonly Color Cyan = Color.FromArgb(255, 20, 184, 166);
        public static readonly Color Green = Color.FromArgb(255, 34, 160, 94);
        public static readonly Color Danger = Color.FromArgb(255, 221, 60, 72);
        public static readonly Color SoftBg = Color.FromArgb(255, 247, 249, 252);
        public static readonly Color LogBg = Color.FromArgb(255, 15, 23, 36);

        /// <summary>中文优先的字体回退链：Windows 用雅黑，Linux 用思源/文泉驿。</summary>
        public static readonly FontFamily FontUI = new FontFamily(
            "Microsoft YaHei UI, Noto Sans CJK SC, Source Han Sans SC, Source Han Sans CN, WenQuanYi Micro Hei, Droid Sans Fallback, DejaVu Sans, sans-serif");

        public static readonly FontFamily FontMonoFamily = new FontFamily(
            "Consolas, DejaVu Sans Mono, Noto Sans Mono, monospace");

        // WinForms 的 9pt ≈ 12px，这里统一按像素换算
        public const double FontBody = 12;
        public const double FontSmall = 11;
        public const double FontTiny = 10.3;
        public const double FontSection = 13.3;
        public const double FontTitle = 20;
        public const double FontLogoSub = 11.7;
        public const double FontValue = 13.3;
        public const double FontMetric = 19.3;
        public const double FontNum = 12.7;
        public const double FontMono = 12;

        public static IBrush Brush(Color color)
        {
            return new SolidColorBrush(color);
        }

        public static readonly IBrush BgBrush = new SolidColorBrush(Bg);
        public static readonly IBrush CardBrush = new SolidColorBrush(Card);
        public static readonly IBrush TextBrush = new SolidColorBrush(Text);
        public static readonly IBrush TextSecondaryBrush = new SolidColorBrush(TextSecondary);
        public static readonly IBrush TextMutedBrush = new SolidColorBrush(TextMuted);
        public static readonly IBrush BorderBrush = new SolidColorBrush(Border);
        public static readonly IBrush BorderStrongBrush = new SolidColorBrush(BorderStrong);
        public static readonly IBrush AccentBrush = new SolidColorBrush(Accent);
        public static readonly IBrush BlueBrush = new SolidColorBrush(Blue);
        public static readonly IBrush SoftBgBrush = new SolidColorBrush(SoftBg);
        public static readonly IBrush LogBgBrush = new SolidColorBrush(LogBg);

        public static Color Mix(Color a, Color b, double t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Color.FromArgb(
                (byte)(a.A + (b.A - a.A) * t),
                (byte)(a.R + (b.R - a.R) * t),
                (byte)(a.G + (b.G - a.G) * t),
                (byte)(a.B + (b.B - a.B) * t));
        }

        public static Color Alpha(Color c, int alpha)
        {
            return Color.FromArgb((byte)Math.Max(0, Math.Min(255, alpha)), c.R, c.G, c.B);
        }

        public static string Fmt(double v)
        {
            if (Math.Abs(v) < 0.0000005)
            {
                return "0";
            }

            return v.ToString("0.###", CultureInfo.InvariantCulture);
        }

        public static string Num(double v, int decimals)
        {
            if (Math.Abs(v) < 0.0000005)
            {
                v = 0;
            }

            return v.ToString("F" + decimals, CultureInfo.InvariantCulture);
        }

        /// <summary>圆角矩形半径（自动限制在短边一半以内）。</summary>
        public static double Radius(Rect r, double radius)
        {
            if (r.Width <= 0 || r.Height <= 0)
            {
                return 0;
            }

            return Math.Max(0, Math.Min(radius, Math.Min(r.Width, r.Height) / 2.0));
        }

        public static void FillRounded(DrawingContext ctx, IBrush brush, Rect r, double radius)
        {
            if (brush == null || r.Width <= 0 || r.Height <= 0)
            {
                return;
            }

            double rad = Radius(r, radius);
            ctx.DrawRectangle(brush, null, r, rad, rad);
        }

        public static void FillRounded(DrawingContext ctx, Color color, Rect r, double radius)
        {
            FillRounded(ctx, new SolidColorBrush(color), r, radius);
        }

        public static void StrokeRounded(DrawingContext ctx, IBrush brush, Rect r, double radius, double width = 1)
        {
            if (brush == null || r.Width <= 0 || r.Height <= 0)
            {
                return;
            }

            double rad = Radius(r, radius);
            ctx.DrawRectangle(null, new Pen(brush, width), r, rad, rad);
        }

        public static void StrokeRounded(DrawingContext ctx, Color color, Rect r, double radius, double width = 1)
        {
            StrokeRounded(ctx, new SolidColorBrush(color), r, radius, width);
        }

        public enum HAlign
        {
            Left,
            Center,
            Right
        }

        public enum VAlign
        {
            Top,
            Middle,
            Bottom
        }

        /// <summary>按像素字号绘制单行文本（带省略号），替代 WinForms 的 DrawEllipsis。</summary>
        public static void DrawText(DrawingContext ctx, string text, double size, bool bold, Color color,
            Rect rect, HAlign align = HAlign.Left, bool ellipsis = true, FontFamily family = null)
        {
            if (ctx == null || string.IsNullOrEmpty(text) || rect.Width <= 0 || rect.Height <= 0)
            {
                return;
            }

            var typeface = new Typeface(family ?? FontUI, FontStyle.Normal,
                bold ? FontWeight.Bold : FontWeight.Normal);
            var formatted = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                typeface, size, new SolidColorBrush(color));

            formatted.MaxTextWidth = Math.Max(1, rect.Width);
            if (ellipsis)
            {
                formatted.Trimming = TextTrimming.CharacterEllipsis;
            }

            formatted.TextAlignment = align == HAlign.Right
                ? TextAlignment.Right
                : (align == HAlign.Center ? TextAlignment.Center : TextAlignment.Left);

            double y = rect.Y + (rect.Height - formatted.Height) / 2.0;
            ctx.DrawText(formatted, new Point(rect.X, y));
        }

        public static void DrawTextBrushed(DrawingContext ctx, string text, double size, bool bold, IBrush brush,
            Rect rect, HAlign align = HAlign.Left, bool ellipsis = true)
        {
            if (ctx == null || string.IsNullOrEmpty(text) || rect.Width <= 0 || rect.Height <= 0)
            {
                return;
            }

            var typeface = new Typeface(FontUI, FontStyle.Normal, bold ? FontWeight.Bold : FontWeight.Normal);
            var formatted = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                typeface, size, brush) { MaxTextWidth = Math.Max(1, rect.Width) };
            if (ellipsis)
            {
                formatted.Trimming = TextTrimming.CharacterEllipsis;
            }

            formatted.TextAlignment = align == HAlign.Right
                ? TextAlignment.Right
                : (align == HAlign.Center ? TextAlignment.Center : TextAlignment.Left);

            ctx.DrawText(formatted, new Point(rect.X, rect.Y + (rect.Height - formatted.Height) / 2.0));
        }

        /// <summary>多行文字（用于日志、说明等）。</summary>
        public static FormattedText Wrap(string text, double size, Color color, double maxWidth, bool mono = false)
        {
            var formatted = new FormattedText(text ?? string.Empty, CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                new Typeface(mono ? FontMonoFamily : FontUI, FontStyle.Normal, FontWeight.Normal),
                size, new SolidColorBrush(color));
            if (maxWidth > 0)
            {
                formatted.MaxTextWidth = maxWidth;
            }

            return formatted;
        }
    }
}
