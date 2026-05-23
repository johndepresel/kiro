using System.Drawing;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ScreenTranslator;

public sealed class OverlayForm : Form
{
    private IReadOnlyList<ScreenTextLine> _lines = Array.Empty<ScreenTextLine>();
    private AppSettings _settings = new();

    public OverlayForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        BackColor = Color.Magenta;
        TransparencyKey = Color.Magenta;
        DoubleBuffered = true;
        StartPosition = FormStartPosition.Manual;
        Bounds = SystemInformation.VirtualScreen;
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x00000080;
            cp.ExStyle |= 0x00000008;
            cp.ExStyle |= 0x00080000;
            cp.ExStyle |= 0x00000020;
            return cp;
        }
    }

    public void UpdateLines(IReadOnlyList<ScreenTextLine> lines, AppSettings settings)
    {
        _lines = lines;
        _settings = settings;
        Bounds = SystemInformation.VirtualScreen;
        Invalidate();
        if (!Visible)
            ShowInactive();
    }

    public void ShowInactive()
    {
        Show();
        ShowWindow(Handle, 4);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        using var font = new Font("Segoe UI", Math.Max(8, _settings.FontSize), FontStyle.Bold, GraphicsUnit.Pixel);
        using var textBrush = new SolidBrush(_settings.ParsedTextColor());
        using var backgroundBrush = new SolidBrush(_settings.ParsedBackgroundColor());
        using var outlinePen = new Pen(Color.FromArgb(160, Color.Black), 2);

        var origin = SystemInformation.VirtualScreen.Location;
        foreach (var line in _lines)
        {
            if (string.IsNullOrWhiteSpace(line.Translation))
                continue;

            var x = line.Bounds.Left - origin.X;
            var y = line.Bounds.Top - origin.Y;
            var size = e.Graphics.MeasureString(line.Translation, font, Math.Max(80, (int)line.Bounds.Width + 220));
            var rect = new RectangleF(x, y, Math.Max(line.Bounds.Width, size.Width) + 8, Math.Max(line.Bounds.Height, size.Height) + 4);

            e.Graphics.FillRectangle(backgroundBrush, rect);
            e.Graphics.DrawRectangle(outlinePen, rect.X, rect.Y, rect.Width, rect.Height);
            e.Graphics.DrawString(line.Translation, font, textBrush, rect.X + 4, rect.Y + 2);
        }
    }

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
}
