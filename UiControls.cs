using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace KeyboardLayoutSwitcher;

internal static class GraphicsHelper
{
    public static GraphicsPath CreateRoundedRect(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        var r = Math.Max(0.5f, Math.Min(radius, Math.Min(bounds.Width, bounds.Height) / 2f));
        var d = r * 2f;

        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void ConfigureHighQuality(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
    }

    public static void DrawKeyboardGlyph(Graphics g, RectangleF rect, Color strokeColor, bool withBluetoothBadge, float penWidth)
    {
        using var pen = new Pen(strokeColor, penWidth) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var keyBrush = new SolidBrush(strokeColor);

        var bodyRect = new RectangleF(rect.X, rect.Y + rect.Height * 0.12f, rect.Width, rect.Height * 0.72f);
        using (var path = CreateRoundedRect(bodyRect, rect.Height * 0.14f))
        {
            g.DrawPath(pen, path);
        }

        // Top row of mini keys
        var keyW = bodyRect.Width * 0.11f;
        var keyH = bodyRect.Height * 0.14f;
        var gapX = (bodyRect.Width - bodyRect.Width * 0.22f - keyW * 4) / 3f;
        var startX = bodyRect.X + bodyRect.Width * 0.11f;
        var row1Y = bodyRect.Y + bodyRect.Height * 0.22f;
        var row2Y = bodyRect.Y + bodyRect.Height * 0.46f;

        for (var i = 0; i < 4; i++)
        {
            g.FillRectangle(keyBrush, startX + i * (keyW + gapX), row1Y, keyW, keyH);
            if (!withBluetoothBadge || i < 3)
            {
                g.FillRectangle(keyBrush, startX + i * (keyW + gapX), row2Y, keyW, keyH);
            }
        }

        // Space bar
        var spaceW = withBluetoothBadge ? bodyRect.Width * 0.36f : bodyRect.Width * 0.48f;
        var spaceX = withBluetoothBadge ? startX : bodyRect.X + (bodyRect.Width - spaceW) / 2f;
        var spaceY = bodyRect.Y + bodyRect.Height * 0.71f;
        g.FillRectangle(keyBrush, spaceX, spaceY, spaceW, keyH * 0.9f);

        if (withBluetoothBadge)
        {
            var btRect = new RectangleF(
                bodyRect.Right - bodyRect.Width * 0.30f,
                bodyRect.Bottom - bodyRect.Height * 0.42f,
                bodyRect.Width * 0.36f,
                bodyRect.Height * 0.62f);
            DrawBluetoothSymbol(g, btRect, strokeColor, penWidth);
        }
    }

    public static void DrawBluetoothSymbol(Graphics g, RectangleF rect, Color color, float penWidth)
    {
        using var pen = new Pen(color, penWidth)
        {
            LineJoin = LineJoin.Round,
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };

        var cx = rect.X + rect.Width * 0.50f;
        var top = rect.Y + rect.Height * 0.08f;
        var bottom = rect.Bottom - rect.Height * 0.08f;
        var midY = rect.Y + rect.Height * 0.50f;
        var q1Y = rect.Y + rect.Height * 0.29f;
        var q3Y = rect.Y + rect.Height * 0.71f;
        var leftX = rect.X + rect.Width * 0.22f;
        var rightX = rect.Right - rect.Width * 0.20f;

        // Spine + upper and lower triangles
        var points = new[]
        {
            new PointF(leftX, q1Y),
            new PointF(rightX, q3Y),
            new PointF(cx, bottom),
            new PointF(cx, top),
            new PointF(rightX, q1Y),
            new PointF(leftX, q3Y)
        };
        g.DrawLines(pen, points);
    }

    public static void DrawLaptopGlyph(Graphics g, RectangleF rect, Color color, float penWidth)
    {
        using var pen = new Pen(color, penWidth)
        {
            LineJoin = LineJoin.Round,
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };

        var screenW = rect.Width * 0.76f;
        var screenH = rect.Height * 0.56f;
        var screenX = rect.X + (rect.Width - screenW) / 2f;
        var screenY = rect.Y + rect.Height * 0.16f;
        var screenRect = new RectangleF(screenX, screenY, screenW, screenH);
        using (var path = CreateRoundedRect(screenRect, rect.Height * 0.09f))
        {
            g.DrawPath(pen, path);
        }

        // Base line
        var baseY = screenRect.Bottom + rect.Height * 0.12f;
        g.DrawLine(pen, rect.X + rect.Width * 0.06f, baseY, rect.Right - rect.Width * 0.06f, baseY);
    }
}

internal sealed class RoundedCardPanel : Panel
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color FillColor { get; set; } = Color.White;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color BorderColor { get; set; } = Color.LightGray;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float CornerRadius { get; set; } = 10f;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool DashedBorder { get; set; }

    public RoundedCardPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var parentBack = Parent?.BackColor ?? BackColor;
        using var bgBrush = new SolidBrush(parentBack);
        e.Graphics.FillRectangle(bgBrush, ClientRectangle);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        GraphicsHelper.ConfigureHighQuality(g);
        var scale = DeviceDpi / 96f;
        var radius = CornerRadius * scale;
        var bounds = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);

        using var path = GraphicsHelper.CreateRoundedRect(bounds, radius);
        using (var fillBrush = new SolidBrush(FillColor))
        {
            g.FillPath(fillBrush, path);
        }

        using var borderPen = new Pen(BorderColor, Math.Max(1f, 1f * scale));
        if (DashedBorder)
        {
            borderPen.DashPattern = new[] { 4f, 3f };
        }
        g.DrawPath(borderPen, path);
    }
}

internal sealed class DetectWatermarkBox : Control
{
    private ThemePalette _palette = ThemePalette.Dark;

    public DetectWatermarkBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette;
        BackColor = palette.DetectCardBack;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        GraphicsHelper.ConfigureHighQuality(g);
        var scale = DeviceDpi / 96f;

        using (var bg = new SolidBrush(Parent?.BackColor ?? _palette.DetectCardBack))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        var wmW = 54f * scale;
        var wmH = 36f * scale;
        var state = g.Save();
        g.TranslateTransform(Width / 2f, Height / 2f);
        g.RotateTransform(12f);
        GraphicsHelper.DrawKeyboardGlyph(
            g,
            new RectangleF(-wmW / 2f, -wmH / 2f, wmW, wmH),
            Color.FromArgb(140, _palette.DetectIconColor),
            withBluetoothBadge: false,
            penWidth: 1.7f * scale);
        g.Restore(state);
    }
}

internal sealed class StatusBadgeControl : Control
{
    private ThemePalette _palette = ThemePalette.Light;
    private bool _isActive = true;

    public StatusBadgeControl()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        AutoSize = false;
    }

    public void UpdateState(bool isActive, string text, ThemePalette palette)
    {
        _isActive = isActive;
        _palette = palette;
        Text = text;
        BackColor = palette.WindowBack;
        RecalculateSize();
        Invalidate();
    }

    private void RecalculateSize()
    {
        var scale = DeviceDpi / 96f;
        using var boldFont = new Font(Font.FontFamily, 10f, FontStyle.Bold);
        var textSize = TextRenderer.MeasureText(Text, boldFont);
        var horizontalPad = _palette.StatusHeaderHasPill ? 14f * scale : 4f * scale;
        var dotSpace = 18f * scale;
        var w = (int)Math.Ceiling(horizontalPad * 2 + dotSpace + textSize.Width);
        var h = (int)Math.Ceiling(32f * scale);
        Size = new Size(Math.Max(w, (int)(76 * scale)), h);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        GraphicsHelper.ConfigureHighQuality(g);
        var scale = DeviceDpi / 96f;

        using (var bgBrush = new SolidBrush(Parent?.BackColor ?? _palette.WindowBack))
        {
            g.FillRectangle(bgBrush, ClientRectangle);
        }

        var pillBack = _isActive ? _palette.StatusActiveBack : _palette.StatusPausedBack;
        var dotColor = _isActive ? _palette.StatusActiveDot : _palette.StatusPausedDot;
        var textColor = _isActive ? _palette.StatusActiveText : _palette.StatusPausedText;

        if (_palette.StatusHeaderHasPill)
        {
            var pillRect = new RectangleF(0.5f, 1.5f * scale, Width - 1.5f, Height - 3f * scale);
            using var pillPath = GraphicsHelper.CreateRoundedRect(pillRect, pillRect.Height / 2f);
            using var pillBrush = new SolidBrush(pillBack);
            g.FillPath(pillBrush, pillPath);
        }

        var dotSize = (_palette.StatusHeaderHasPill ? 8f : 10f) * scale;
        var dotX = _palette.StatusHeaderHasPill ? 12f * scale : 6f * scale;
        var dotY = (Height - dotSize) / 2f;

        if (_palette.StatusHeaderGlow)
        {
            var haloSize = dotSize * 2.1f;
            var haloRect = new RectangleF(dotX - (haloSize - dotSize) / 2f, dotY - (haloSize - dotSize) / 2f, haloSize, haloSize);
            using var haloPath = new GraphicsPath();
            haloPath.AddEllipse(haloRect);
            using var haloBrush = new PathGradientBrush(haloPath)
            {
                CenterColor = Color.FromArgb(135, dotColor),
                SurroundColors = new[] { Color.FromArgb(0, dotColor) }
            };
            g.FillEllipse(haloBrush, haloRect);
        }

        using (var dotBrush = new SolidBrush(dotColor))
        {
            g.FillEllipse(dotBrush, dotX, dotY, dotSize, dotSize);
        }

        using var boldFont = new Font(Font.FontFamily, _palette.StatusHeaderHasPill ? 9.5f : 10.5f, FontStyle.Bold);
        var textX = (int)Math.Ceiling(dotX + dotSize + 8f * scale);
        var textRect = new Rectangle(textX, 0, Width - textX, Height);
        TextRenderer.DrawText(g, Text, boldFont, textRect, textColor, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
    }
}

internal enum BadgeTone
{
    Connected,
    Typing,
    Disconnected
}

internal sealed class InlinePillBadge : Control
{
    private ThemePalette _palette = ThemePalette.Light;
    private BadgeTone _tone = BadgeTone.Connected;

    public InlinePillBadge()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    public void UpdateBadge(string text, BadgeTone tone, ThemePalette palette)
    {
        Text = text;
        _tone = tone;
        _palette = palette;
        RecalculateSize();
        Invalidate();
    }

    private void RecalculateSize()
    {
        var scale = DeviceDpi / 96f;
        using var font = new Font(Font.FontFamily, 8.25f, FontStyle.Regular);
        var textSize = TextRenderer.MeasureText(Text, font, Size.Empty, TextFormatFlags.NoPadding);
        var showDot = _tone == BadgeTone.Typing || (_tone == BadgeTone.Connected && _palette.ConnectedBadgeShowsDot);
        var dotExtra = showDot ? 11f * scale : 0f;
        var w = (int)Math.Ceiling(textSize.Width + 18f * scale + dotExtra);
        var h = (int)Math.Ceiling(22f * scale);
        Size = new Size(w, h);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        GraphicsHelper.ConfigureHighQuality(g);
        var scale = DeviceDpi / 96f;

        using (var bg = new SolidBrush(Parent?.BackColor ?? _palette.CardBack))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        var (back, border, dot, fg) = _tone switch
        {
            BadgeTone.Typing => (_palette.BadgeTypingBack, _palette.BadgeTypingBorder, _palette.BadgeTypingDot, _palette.BadgeTypingText),
            BadgeTone.Connected => (_palette.BadgeConnectedBack, _palette.BadgeConnectedBorder, _palette.BadgeConnectedDot, _palette.BadgeConnectedText),
            _ => (_palette.BadgeDisconnectedBack, _palette.BadgeDisconnectedBorder, _palette.BadgeDisconnectedText, _palette.BadgeDisconnectedText)
        };

        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = GraphicsHelper.CreateRoundedRect(rect, rect.Height / 2f);
        using (var fill = new SolidBrush(back))
        {
            g.FillPath(fill, path);
        }
        using (var pen = new Pen(border, 1f))
        {
            g.DrawPath(pen, path);
        }

        var showDot = _tone == BadgeTone.Typing || (_tone == BadgeTone.Connected && _palette.ConnectedBadgeShowsDot);
        var textLeft = (int)Math.Ceiling(8f * scale);
        if (showDot)
        {
            var dotSize = 6f * scale;
            var dotX = 8f * scale;
            var dotY = (Height - dotSize) / 2f;
            using var dotBrush = new SolidBrush(dot);
            g.FillEllipse(dotBrush, dotX, dotY, dotSize, dotSize);
            textLeft = (int)Math.Ceiling(dotX + dotSize + 5f * scale);
        }

        using var font = new Font(Font.FontFamily, 8.25f, FontStyle.Regular);
        var textRect = new Rectangle(textLeft, 0, Width - textLeft - (int)(4 * scale), Height);
        TextRenderer.DrawText(g, Text, font, textRect, fg, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
    }
}

internal sealed class DeviceIconBox : Control
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public KeyboardKind Kind { get; set; } = KeyboardKind.External;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsDetectIcon { get; set; }
    private ThemePalette _palette = ThemePalette.Light;

    public DeviceIconBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        GraphicsHelper.ConfigureHighQuality(g);
        var scale = DeviceDpi / 96f;

        using (var bg = new SolidBrush(Parent?.BackColor ?? _palette.CardBack))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        var iconSize = Math.Min(Width, Height) * 0.78f;
        var rect = new RectangleF((Width - iconSize) / 2f, (Height - iconSize) / 2f, iconSize, iconSize);
        var penWidth = 1.65f * scale;

        if (IsDetectIcon)
        {
            GraphicsHelper.DrawKeyboardGlyph(g, rect, _palette.DetectIconColor, withBluetoothBadge: false, penWidth);
            return;
        }

        switch (Kind)
        {
            case KeyboardKind.Bluetooth:
                if (_palette.IsDark)
                {
                    GraphicsHelper.DrawBluetoothSymbol(g, rect, _palette.IconBluetooth, 1.9f * scale);
                }
                else
                {
                    GraphicsHelper.DrawKeyboardGlyph(g, rect, _palette.IconBluetooth, withBluetoothBadge: true, penWidth);
                }
                break;

            case KeyboardKind.Internal:
                GraphicsHelper.DrawLaptopGlyph(g, rect, _palette.IconInternal, penWidth);
                break;

            default:
                GraphicsHelper.DrawKeyboardGlyph(g, rect, _palette.IconExternal, withBluetoothBadge: false, penWidth);
                break;
        }
    }
}

internal sealed class FluentActionButton : Control
{
    private ThemePalette _palette = ThemePalette.Light;
    private bool _isHovered;
    private bool _isPressed;
    private bool _showPauseIcon = true;
    private bool _showIcon = true;

    public FluentActionButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
        TabStop = true;
    }

    public void Configure(string text, bool showPauseIcon, ThemePalette palette, bool showIcon = true)
    {
        Text = text;
        _showPauseIcon = showPauseIcon;
        _showIcon = showIcon;
        _palette = palette;
        RecalculateSize();
        Invalidate();
    }

    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette;
        Invalidate();
    }

    private void RecalculateSize()
    {
        var scale = DeviceDpi / 96f;
        var textSize = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPadding);
        var iconSpace = _showIcon ? 21f * scale : 0f;
        var w = (int)Math.Ceiling(textSize.Width + iconSpace + 28f * scale);
        var h = (int)Math.Ceiling(34f * scale);
        Size = new Size(Math.Max(w, (int)(84 * scale)), h);
    }

    protected override void OnMouseEnter(EventArgs e) { _isHovered = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _isHovered = false; _isPressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _isPressed = true; Invalidate(); } base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _isPressed = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Space or Keys.Enter)
        {
            OnClick(EventArgs.Empty);
            e.Handled = true;
        }
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        GraphicsHelper.ConfigureHighQuality(g);
        var scale = DeviceDpi / 96f;

        using (var bg = new SolidBrush(Parent?.BackColor ?? _palette.WindowBack))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        var fill = _isPressed ? _palette.ButtonPressedBack : _isHovered ? _palette.ButtonHoverBack : _palette.ButtonBack;
        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = GraphicsHelper.CreateRoundedRect(rect, 8f * scale);
        using (var fillBrush = new SolidBrush(fill))
        {
            g.FillPath(fillBrush, path);
        }
        using (var borderPen = new Pen(_palette.ButtonBorder, 1f))
        {
            g.DrawPath(borderPen, path);
        }

        var textSize = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPadding);
        var iconSize = _showIcon ? 14f * scale : 0f;
        var gap = _showIcon ? 7f * scale : 0f;
        var contentW = iconSize + gap + textSize.Width;
        var startX = (Width - contentW) / 2f;

        if (_showIcon)
        {
            var iconRect = new RectangleF(startX, (Height - iconSize) / 2f, iconSize, iconSize);
            if (_showPauseIcon)
            {
                using var pen = new Pen(_palette.ButtonIcon, 1.5f * scale) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
                var barW = 3.2f * scale;
                var barH = 10.5f * scale;
                var y = iconRect.Y + (iconRect.Height - barH) / 2f;
                var x1 = iconRect.X + 2f * scale;
                var x2 = iconRect.Right - 2f * scale - barW;
                using var p1 = GraphicsHelper.CreateRoundedRect(new RectangleF(x1, y, barW, barH), 1.2f * scale);
                using var p2 = GraphicsHelper.CreateRoundedRect(new RectangleF(x2, y, barW, barH), 1.2f * scale);
                g.DrawPath(pen, p1);
                g.DrawPath(pen, p2);
            }
            else
            {
                using var brush = new SolidBrush(_palette.ButtonIcon);
                var tri = new[]
                {
                    new PointF(iconRect.X + 3f * scale, iconRect.Y + 2f * scale),
                    new PointF(iconRect.Right - 2f * scale, iconRect.Y + iconRect.Height / 2f),
                    new PointF(iconRect.X + 3f * scale, iconRect.Bottom - 2f * scale)
                };
                g.FillPolygon(brush, tri);
            }
        }

        var textRect = new Rectangle((int)Math.Round(startX + iconSize + gap), 0, textSize.Width + 4, Height);
        TextRenderer.DrawText(g, Text, Font, textRect, _palette.ButtonText, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
    }
}

internal sealed class ThemeToggleButton : Control
{
    private ThemePalette _palette = ThemePalette.Light;
    private ThemeMode _mode = ThemeMode.System;
    private bool _isHovered;
    private bool _isPressed;

    public ThemeToggleButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
        TabStop = true;
    }

    public void UpdateState(ThemeMode mode, ThemePalette palette)
    {
        _mode = mode;
        _palette = palette;
        var scale = DeviceDpi / 96f;
        var size = (int)Math.Ceiling(34f * scale);
        Size = new Size(size, size);
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e) { _isHovered = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _isHovered = false; _isPressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _isPressed = true; Invalidate(); } base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _isPressed = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Space or Keys.Enter)
        {
            OnClick(EventArgs.Empty);
            e.Handled = true;
        }
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        GraphicsHelper.ConfigureHighQuality(g);
        var scale = DeviceDpi / 96f;

        using (var bg = new SolidBrush(Parent?.BackColor ?? _palette.WindowBack))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        var fill = _isPressed ? _palette.ButtonPressedBack : _isHovered ? _palette.ButtonHoverBack : _palette.ButtonBack;
        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = GraphicsHelper.CreateRoundedRect(rect, 8f * scale);
        using (var fillBrush = new SolidBrush(fill))
        {
            g.FillPath(fillBrush, path);
        }
        using (var borderPen = new Pen(_palette.ButtonBorder, 1f))
        {
            g.DrawPath(borderPen, path);
        }

        var cx = Width / 2f;
        var cy = Height / 2f;
        var penW = 1.6f * scale;
        using var pen = new Pen(_palette.ButtonIcon, penW) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        using var brush = new SolidBrush(_palette.ButtonIcon);

        switch (_mode)
        {
            case ThemeMode.Light:
                // Sun icon
                var sunR = 3.8f * scale;
                g.DrawEllipse(pen, cx - sunR, cy - sunR, sunR * 2, sunR * 2);
                var innerR = 6.2f * scale;
                var outerR = 7.8f * scale;
                for (var i = 0; i < 8; i++)
                {
                    var angle = i * Math.PI / 4.0;
                    var cos = (float)Math.Cos(angle);
                    var sin = (float)Math.Sin(angle);
                    g.DrawLine(pen, cx + cos * innerR, cy + sin * innerR, cx + cos * outerR, cy + sin * outerR);
                }
                break;

            case ThemeMode.Dark:
                // Crescent moon icon
                var moonR = 6.5f * scale;
                using (var moonPath = new GraphicsPath())
                {
                    moonPath.AddArc(cx - moonR, cy - moonR, moonR * 2, moonR * 2, -65, 255);
                    moonPath.AddArc(cx - moonR * 0.35f, cy - moonR * 1.15f, moonR * 1.65f, moonR * 1.65f, 165, -145);
                    moonPath.CloseFigure();
                    g.DrawPath(pen, moonPath);
                }
                break;

            default:
                // System (half-filled contrast circle)
                var sysR = 6.6f * scale;
                var circleRect = new RectangleF(cx - sysR, cy - sysR, sysR * 2, sysR * 2);
                g.DrawEllipse(pen, circleRect);
                g.FillPie(brush, circleRect.X, circleRect.Y, circleRect.Width, circleRect.Height, 90, 180);
                break;
        }
    }
}

internal sealed class RefreshIconButton : Control
{
    private ThemePalette _palette = ThemePalette.Light;
    private bool _isHovered;
    private bool _isPressed;

    public RefreshIconButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
        TabStop = true;
    }

    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette;
        var scale = DeviceDpi / 96f;
        var size = (int)Math.Ceiling(34f * scale);
        Size = new Size(size, size);
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e) { _isHovered = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _isHovered = false; _isPressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _isPressed = true; Invalidate(); } base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _isPressed = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Space or Keys.Enter)
        {
            OnClick(EventArgs.Empty);
            e.Handled = true;
        }
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        GraphicsHelper.ConfigureHighQuality(g);
        var scale = DeviceDpi / 96f;

        using (var bg = new SolidBrush(Parent?.BackColor ?? _palette.WindowBack))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        var fill = _isPressed ? _palette.ButtonPressedBack : _isHovered ? _palette.ButtonHoverBack : _palette.ButtonBack;
        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = GraphicsHelper.CreateRoundedRect(rect, 8f * scale);
        using (var fillBrush = new SolidBrush(fill))
        {
            g.FillPath(fillBrush, path);
        }
        using (var borderPen = new Pen(_palette.ButtonBorder, 1f))
        {
            g.DrawPath(borderPen, path);
        }

        var cx = Width / 2f;
        var cy = Height / 2f;
        var r = 6.2f * scale;
        using var pen = new Pen(_palette.ButtonIcon, 1.6f * scale)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };

        // Circular refresh arc (290 degrees)
        g.DrawArc(pen, cx - r, cy - r, r * 2f, r * 2f, -45f, 290f);

        // Arrowhead at top-right of arc
        var tipX = cx + r * 0.72f;
        var tipY = cy - r * 0.68f;
        var arrowSize = 3.2f * scale;
        g.DrawLine(pen, tipX, tipY, tipX - arrowSize, tipY - arrowSize * 0.25f);
        g.DrawLine(pen, tipX, tipY, tipX + arrowSize * 0.2f, tipY - arrowSize);
    }
}

internal enum CircularIconKind
{
    Edit,
    Delete
}

internal sealed class CircularIconButton : Control
{
    private readonly CircularIconKind _kind;
    private ThemePalette _palette = ThemePalette.Light;
    private bool _isHovered;
    private bool _isPressed;

    public CircularIconButton(CircularIconKind kind)
    {
        _kind = kind;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
        TabStop = true;
    }

    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette;
        var scale = DeviceDpi / 96f;
        var s = (int)Math.Ceiling(32f * scale);
        Size = new Size(s, s);
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e) { _isHovered = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _isHovered = false; _isPressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _isPressed = true; Invalidate(); } base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _isPressed = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Space or Keys.Enter)
        {
            OnClick(EventArgs.Empty);
            e.Handled = true;
        }
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        GraphicsHelper.ConfigureHighQuality(g);
        var scale = DeviceDpi / 96f;

        using (var bg = new SolidBrush(Parent?.BackColor ?? _palette.CardBack))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        var rect = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
        var fill = _isPressed ? _palette.IconButtonPressedBack : _isHovered ? _palette.IconButtonHoverBack : _palette.IconButtonBack;
        if (fill.A > 0)
        {
            using var fillBrush = new SolidBrush(fill);
            g.FillEllipse(fillBrush, rect);
        }

        if (_palette.IconButtonHasBorder)
        {
            using var borderPen = new Pen(_palette.IconButtonBorder, 1f);
            g.DrawEllipse(borderPen, rect);
        }

        var iconColor = _isHovered ? _palette.IconButtonHoverIcon : _palette.IconButtonIcon;
        using var pen = new Pen(iconColor, 1.55f * scale)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };

        var cx = Width / 2f;
        var cy = Height / 2f;

        if (_kind == CircularIconKind.Delete)
        {
            var r = 4.6f * scale;
            g.DrawLine(pen, cx - r, cy - r, cx + r, cy + r);
            g.DrawLine(pen, cx + r, cy - r, cx - r, cy + r);
        }
        else
        {
            // Clean diagonal pencil vector
            var s = 5.4f * scale;
            var pts = new[]
            {
                new PointF(cx - s, cy + s),
                new PointF(cx - s * 0.65f, cy + s * 0.1f),
                new PointF(cx + s * 0.45f, cy - s),
                new PointF(cx + s, cy - s * 0.45f),
                new PointF(cx - s * 0.1f, cy + s * 0.65f),
                new PointF(cx - s, cy + s)
            };
            g.DrawPolygon(pen, pts);
        }
    }
}

internal sealed class FluentToggleSwitch : Control
{
    private ThemePalette _palette = ThemePalette.Light;
    private bool _checked;
    private bool _isHovered;

    public event EventHandler? CheckedChanged;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value)
            {
                return;
            }

            _checked = value;
            Invalidate();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public FluentToggleSwitch()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
        TabStop = true;
    }

    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette;
        RecalculateSize();
        Invalidate();
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        RecalculateSize();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        RecalculateSize();
    }

    private void RecalculateSize()
    {
        var scale = DeviceDpi / 96f;
        var trackW = 40f * scale;
        var gap = 10f * scale;
        var textSize = TextRenderer.MeasureText(Text, Font);
        Size = new Size((int)Math.Ceiling(trackW + gap + textSize.Width + 6f * scale), (int)Math.Ceiling(26f * scale));
    }

    protected override void OnMouseEnter(EventArgs e) { _isHovered = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _isHovered = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnClick(EventArgs e)
    {
        Checked = !Checked;
        base.OnClick(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Space or Keys.Enter)
        {
            Checked = !Checked;
            e.Handled = true;
        }
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        GraphicsHelper.ConfigureHighQuality(g);
        var scale = DeviceDpi / 96f;

        using (var bg = new SolidBrush(Parent?.BackColor ?? _palette.WindowBack))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        var trackW = 40f * scale;
        var trackH = 20f * scale;
        var trackY = (Height - trackH) / 2f;
        var trackRect = new RectangleF(0.5f, trackY, trackW, trackH);

        using var trackPath = GraphicsHelper.CreateRoundedRect(trackRect, trackH / 2f);
        if (_checked)
        {
            using var onBrush = new SolidBrush(_isHovered ? _palette.ToggleOnHoverTrack : _palette.ToggleOnTrack);
            g.FillPath(onBrush, trackPath);
        }
        else
        {
            using var offBrush = new SolidBrush(_palette.ToggleOffTrack);
            g.FillPath(offBrush, trackPath);
            using var borderPen = new Pen(_palette.ToggleOffBorder, 1.3f * scale);
            g.DrawPath(borderPen, trackPath);
        }

        var thumbSize = 13f * scale;
        var thumbPad = (trackH - thumbSize) / 2f;
        var thumbX = _checked ? trackRect.Right - thumbPad - thumbSize : trackRect.X + thumbPad;
        var thumbY = trackRect.Y + thumbPad;

        using (var thumbBrush = new SolidBrush(_checked ? _palette.ToggleThumbOn : _palette.ToggleThumbOff))
        {
            g.FillEllipse(thumbBrush, thumbX, thumbY, thumbSize, thumbSize);
        }

        var textX = (int)Math.Ceiling(trackW + 10f * scale);
        var textRect = new Rectangle(textX, 0, Width - textX, Height);
        TextRenderer.DrawText(g, Text, Font, textRect, _palette.TextPrimary, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
    }
}

internal sealed class FluentComboBox : Control
{
    private readonly List<object> _items = new();
    private ThemePalette _palette = ThemePalette.Light;
    private int _selectedIndex = -1;
    private bool _isHovered;
    private bool _droppedDown;
    private ToolStripDropDown? _activeDropDown;

    public event EventHandler? SelectedIndexChanged;

    public IList<object> Items => _items;

    public bool DroppedDown => _droppedDown;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            if (value < -1 || value >= _items.Count)
            {
                return;
            }

            if (_selectedIndex == value)
            {
                return;
            }

            _selectedIndex = value;
            Invalidate();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public object? SelectedItem => _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex] : null;

    public FluentComboBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
        TabStop = true;
        Height = 32;
    }

    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette;
        var scale = DeviceDpi / 96f;
        Height = (int)Math.Ceiling(32f * scale);
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e) { _isHovered = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _isHovered = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        Focus();
        if (_droppedDown)
        {
            _activeDropDown?.Close();
        }
        else
        {
            ShowPopup();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Space or Keys.Enter or Keys.Down && !_droppedDown)
        {
            ShowPopup();
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Up && _selectedIndex > 0)
        {
            SelectedIndex--;
            e.Handled = true;
        }
        base.OnKeyDown(e);
    }

    private void ShowPopup()
    {
        if (_items.Count == 0)
        {
            return;
        }

        var scale = DeviceDpi / 96f;
        var itemHeight = (int)Math.Ceiling(30f * scale);
        var visibleCount = Math.Min(_items.Count, 8);
        var popupWidth = Math.Max(Width, (int)(220 * scale));
        var popupHeight = visibleCount * itemHeight + 4;

        var listBox = new ThemedPopupListBox(_palette, _items, _selectedIndex, itemHeight)
        {
            Font = Font,
            Size = new Size(popupWidth, popupHeight)
        };

        var host = new ToolStripControlHost(listBox)
        {
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            AutoSize = false,
            Size = new Size(popupWidth, popupHeight)
        };

        var dropDown = new ToolStripDropDown
        {
            Padding = new Padding(1),
            BackColor = _palette.ComboPopupBorder,
            AutoClose = true
        };
        dropDown.Items.Add(host);

        listBox.ItemCommitted += index =>
        {
            dropDown.Close();
            SelectedIndex = index;
        };

        dropDown.Closed += (_, _) =>
        {
            _droppedDown = false;
            _activeDropDown = null;
            Invalidate();
            dropDown.Dispose();
        };

        _activeDropDown = dropDown;
        _droppedDown = true;
        Invalidate();
        dropDown.Show(this, new Point(0, Height + (int)(2 * scale)));
        listBox.Focus();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        GraphicsHelper.ConfigureHighQuality(g);
        var scale = DeviceDpi / 96f;

        using (var bg = new SolidBrush(Parent?.BackColor ?? _palette.CardBack))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        var fill = (_isHovered || _droppedDown) ? _palette.ComboHoverBack : _palette.ComboBack;
        var border = (_isHovered || _droppedDown || Focused) ? _palette.ComboHoverBorder : _palette.ComboBorder;

        using var path = GraphicsHelper.CreateRoundedRect(rect, 7f * scale);
        using (var fillBrush = new SolidBrush(fill))
        {
            g.FillPath(fillBrush, path);
        }
        using (var borderPen = new Pen(border, 1f))
        {
            g.DrawPath(borderPen, path);
        }

        // Draw chevron
        var chevW = 8f * scale;
        var chevH = 4.2f * scale;
        var chevX = Width - 16f * scale - chevW / 2f;
        var chevY = (Height - chevH) / 2f;
        using (var chevPen = new Pen(_palette.ComboChevron, 1.45f * scale) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
        {
            g.DrawLines(chevPen, new[]
            {
                new PointF(chevX, chevY),
                new PointF(chevX + chevW / 2f, chevY + chevH),
                new PointF(chevX + chevW, chevY)
            });
        }

        var text = SelectedItem?.ToString() ?? string.Empty;
        var padLeft = (int)Math.Ceiling(11f * scale);
        var padRight = (int)Math.Ceiling(28f * scale);
        var textRect = new Rectangle(padLeft, 0, Math.Max(0, Width - padLeft - padRight), Height);
        TextRenderer.DrawText(
            g,
            text,
            Font,
            textRect,
            _palette.ComboText,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
    }

    private sealed class ThemedPopupListBox : ListBox
    {
        private readonly ThemePalette _palette;
        private int _hoveredIndex = -1;

        public event Action<int>? ItemCommitted;

        public ThemedPopupListBox(ThemePalette palette, IReadOnlyList<object> items, int selectedIndex, int itemHeight)
        {
            _palette = palette;
            DrawMode = DrawMode.OwnerDrawFixed;
            ItemHeight = itemHeight;
            BorderStyle = BorderStyle.None;
            IntegralHeight = false;
            BackColor = palette.ComboPopupBack;
            ForeColor = palette.ComboText;

            foreach (var item in items)
            {
                Items.Add(item);
            }

            if (selectedIndex >= 0 && selectedIndex < Items.Count)
            {
                SelectedIndex = selectedIndex;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var index = IndexFromPoint(e.Location);
            if (index != _hoveredIndex)
            {
                _hoveredIndex = index;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoveredIndex = -1;
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            var index = IndexFromPoint(e.Location);
            if (index >= 0 && index < Items.Count)
            {
                ItemCommitted?.Invoke(index);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && SelectedIndex >= 0)
            {
                ItemCommitted?.Invoke(SelectedIndex);
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= Items.Count)
            {
                return;
            }

            var isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            var isHovered = e.Index == _hoveredIndex;
            var back = isHovered ? _palette.ComboPopupHoverBack : isSelected ? _palette.ComboPopupSelectedBack : _palette.ComboPopupBack;

            using (var bg = new SolidBrush(back))
            {
                e.Graphics.FillRectangle(bg, e.Bounds);
            }

            var text = Items[e.Index]?.ToString() ?? string.Empty;
            var textRect = new Rectangle(e.Bounds.X + 10, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 16), e.Bounds.Height);
            TextRenderer.DrawText(
                e.Graphics,
                text,
                Font,
                textRect,
                _palette.ComboText,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }
    }
}

internal sealed class FluentScrollPanel : Panel
{
    private readonly Panel _content = new() { Location = Point.Empty, AutoSize = false };
    private ThemePalette _palette = ThemePalette.Light;
    private int _scrollY;
    private int _contentHeight;
    private bool _thumbHovered;
    private bool _dragging;
    private int _dragStartY;
    private int _dragStartScrollY;

    public Panel Content => _content;

    public int ContentHeight => _contentHeight;

    public FluentScrollPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        AutoScroll = false;
        Controls.Add(_content);
    }

    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette;
        BackColor = palette.WindowBack;
        _content.BackColor = palette.WindowBack;
        Invalidate();
    }

    public void RefreshLayout(bool resetScroll = false)
    {
        if (resetScroll)
        {
            _scrollY = 0;
        }

        UpdateContentBounds();
        Invalidate();
    }

    public void ScrollBy(int deltaPixels)
    {
        var maxScroll = MaxScrollY;
        if (maxScroll <= 0)
        {
            return;
        }

        var next = Math.Clamp(_scrollY + deltaPixels, 0, maxScroll);
        if (next != _scrollY)
        {
            _scrollY = next;
            _content.Top = -_scrollY;
            Invalidate();
        }
    }

    private int ScrollBarSpace => (int)Math.Ceiling(14f * (DeviceDpi / 96f));

    private int MaxScrollY => Math.Max(0, _contentHeight - ClientSize.Height);

    private bool NeedsScrollBar => _contentHeight > ClientSize.Height + 1;

    private void UpdateContentBounds()
    {
        if (ClientSize.Width <= 0)
        {
            return;
        }

        // First pass at full width to measure natural height.
        LayoutContentAtWidth(ClientSize.Width);

        // If scrollbar is needed, re-layout narrower to leave clean room for the slim track.
        if (NeedsScrollBar)
        {
            LayoutContentAtWidth(Math.Max(100, ClientSize.Width - ScrollBarSpace));
        }

        _scrollY = Math.Clamp(_scrollY, 0, MaxScrollY);
        _content.Top = -_scrollY;
    }

    private void LayoutContentAtWidth(int targetWidth)
    {
        _content.SuspendLayout();
        _content.Width = targetWidth;

        // Calculate total stacked height of docked/autosized children.
        var totalHeight = 0;
        if (_content.Controls.Count == 1 && _content.Controls[0].Dock == DockStyle.Fill)
        {
            totalHeight = Math.Max(ClientSize.Height, (int)(90 * (DeviceDpi / 96f)));
        }
        else
        {
            foreach (Control child in _content.Controls)
            {
                if (!child.Visible)
                {
                    continue;
                }

                if (child.Dock == DockStyle.Top)
                {
                    var pref = child.GetPreferredSize(new Size(targetWidth, 0));
                    var h = child.AutoSize ? Math.Max(pref.Height, child.MinimumSize.Height) : child.Height;
                    totalHeight += h;
                }
                else
                {
                    totalHeight = Math.Max(totalHeight, child.Bottom);
                }
            }
        }

        _contentHeight = totalHeight;
        _content.Height = Math.Max(totalHeight, ClientSize.Height);
        _content.ResumeLayout(true);

        // Second measurement after WinForms finishes laying out inner tables.
        if (!(_content.Controls.Count == 1 && _content.Controls[0].Dock == DockStyle.Fill))
        {
            var actualBottom = 0;
            foreach (Control child in _content.Controls)
            {
                if (child.Visible)
                {
                    actualBottom = Math.Max(actualBottom, child.Bottom);
                }
            }

            if (actualBottom > 0)
            {
                _contentHeight = actualBottom;
                _content.Height = Math.Max(actualBottom, ClientSize.Height);
            }
        }
    }

    private RectangleF GetThumbRect()
    {
        var scale = DeviceDpi / 96f;
        var trackPadding = 3f * scale;
        var trackHeight = Math.Max(20f, ClientSize.Height - trackPadding * 2f);
        var ratio = (float)ClientSize.Height / Math.Max(1, _contentHeight);
        var thumbHeight = Math.Max(28f * scale, trackHeight * ratio);
        var scrollableTrack = Math.Max(1f, trackHeight - thumbHeight);
        var scrollFraction = MaxScrollY > 0 ? (float)_scrollY / MaxScrollY : 0f;
        var thumbWidth = (_thumbHovered || _dragging ? 7f : 5.5f) * scale;
        var thumbX = ClientSize.Width - thumbWidth - 3f * scale;
        var thumbY = trackPadding + scrollableTrack * scrollFraction;
        return new RectangleF(thumbX, thumbY, thumbWidth, thumbHeight);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateContentBounds();
        Invalidate();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if (NeedsScrollBar)
        {
            var step = (int)Math.Ceiling(48f * (DeviceDpi / 96f));
            ScrollBy(e.Delta > 0 ? -step : step);
        }
        base.OnMouseWheel(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!NeedsScrollBar)
        {
            return;
        }

        if (_dragging)
        {
            var scale = DeviceDpi / 96f;
            var trackHeight = Math.Max(20f, ClientSize.Height - 6f * scale);
            var thumbHeight = GetThumbRect().Height;
            var scrollableTrack = Math.Max(1f, trackHeight - thumbHeight);
            var deltaY = e.Y - _dragStartY;
            var nextScroll = _dragStartScrollY + (int)Math.Round(deltaY / scrollableTrack * MaxScrollY);
            ScrollBy(nextScroll - _scrollY);
            return;
        }

        var over = e.X >= ClientSize.Width - ScrollBarSpace;
        if (over != _thumbHovered)
        {
            _thumbHovered = over;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_thumbHovered && !_dragging)
        {
            _thumbHovered = false;
            Invalidate();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || !NeedsScrollBar)
        {
            return;
        }

        var thumb = GetThumbRect();
        var hitRect = RectangleF.Inflate(thumb, 4, 4);
        if (hitRect.Contains(e.Location))
        {
            _dragging = true;
            _dragStartY = e.Y;
            _dragStartScrollY = _scrollY;
            Capture = true;
            Invalidate();
        }
        else if (e.X >= ClientSize.Width - ScrollBarSpace)
        {
            var page = Math.Max(40, ClientSize.Height - 40);
            ScrollBy(e.Y < thumb.Top ? -page : page);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_dragging)
        {
            _dragging = false;
            Capture = false;
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        GraphicsHelper.ConfigureHighQuality(g);

        using (var bg = new SolidBrush(_palette.WindowBack))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        if (!NeedsScrollBar)
        {
            return;
        }

        var thumbRect = GetThumbRect();
        var alpha = _dragging ? 185 : _thumbHovered ? 145 : 95;
        var thumbColor = Color.FromArgb(alpha, _palette.TextSecondary);
        using var path = GraphicsHelper.CreateRoundedRect(thumbRect, thumbRect.Width / 2f);
        using var brush = new SolidBrush(thumbColor);
        g.FillPath(brush, path);
    }
}

internal sealed class ThemedMenuRenderer : ToolStripProfessionalRenderer
{
    private readonly ThemePalette _palette;

    public ThemedMenuRenderer(ThemePalette palette) : base(new ThemedMenuColorTable(palette))
    {
        _palette = palette;
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = e.Item.Enabled ? _palette.TextPrimary : _palette.TextMuted;
        base.OnRenderItemText(e);
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        e.ArrowColor = _palette.TextSecondary;
        base.OnRenderArrow(e);
    }

    private sealed class ThemedMenuColorTable(ThemePalette palette) : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => palette.ComboPopupBack;
        public override Color ImageMarginGradientBegin => palette.ComboPopupBack;
        public override Color ImageMarginGradientMiddle => palette.ComboPopupBack;
        public override Color ImageMarginGradientEnd => palette.ComboPopupBack;
        public override Color MenuBorder => palette.ComboPopupBorder;
        public override Color MenuItemBorder => Color.Transparent;
        public override Color MenuItemSelected => palette.ComboPopupHoverBack;
        public override Color MenuItemSelectedGradientBegin => palette.ComboPopupHoverBack;
        public override Color MenuItemSelectedGradientEnd => palette.ComboPopupHoverBack;
        public override Color SeparatorDark => palette.CardBorder;
        public override Color SeparatorLight => palette.CardBorder;
        public override Color CheckBackground => palette.ComboPopupSelectedBack;
        public override Color CheckSelectedBackground => palette.ComboPopupHoverBack;
    }
}
