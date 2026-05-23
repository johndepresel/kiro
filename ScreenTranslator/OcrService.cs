using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage;

namespace ScreenTranslator;

public sealed class OcrService
{
    public async Task<IReadOnlyList<(string Text, RectangleF Bounds)>> CaptureAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        var virtualScreen = SystemInformation.VirtualScreen;
        using var capture = new Bitmap(virtualScreen.Width, virtualScreen.Height, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(capture))
        {
            graphics.CopyFromScreen(virtualScreen.Left, virtualScreen.Top, 0, 0, virtualScreen.Size, CopyPixelOperation.SourceCopy);
        }

        var engine = CreateEngine(settings);
        if (engine is null)
            throw new InvalidOperationException("Windows OCR engine is not available for the selected language.");

        var maxDimension = Math.Max(1, OcrEngine.MaxImageDimension);
        var scale = Math.Min(1.0, maxDimension / (double)Math.Max(capture.Width, capture.Height));

        using var ocrBitmap = scale < 1.0
            ? Resize(capture, (int)(capture.Width * scale), (int)(capture.Height * scale))
            : (Bitmap)capture.Clone();

        var tempFile = Path.Combine(Path.GetTempPath(), $"screen-translator-{Guid.NewGuid():N}.png");
        try
        {
            ocrBitmap.Save(tempFile, ImageFormat.Png);
            cancellationToken.ThrowIfCancellationRequested();

            var file = await StorageFile.GetFileFromPathAsync(tempFile).AsTask(cancellationToken);
            using var stream = await file.OpenAsync(FileAccessMode.Read).AsTask(cancellationToken);
            var decoder = await BitmapDecoder.CreateAsync(stream).AsTask(cancellationToken);
            using var softwareBitmap = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied).AsTask(cancellationToken);
            var result = await engine.RecognizeAsync(softwareBitmap).AsTask(cancellationToken);

            return result.Lines
                .Select(line => ToLine(line, virtualScreen.Left, virtualScreen.Top, scale))
                .Where(line => line.Text.Length > 1 && line.Bounds.Width > 4 && line.Bounds.Height > 4)
                .ToList();
        }
        finally
        {
            try { File.Delete(tempFile); } catch { }
        }
    }

    private static OcrEngine? CreateEngine(AppSettings settings)
    {
        if (!string.IsNullOrWhiteSpace(settings.OcrLanguageTag))
        {
            try
            {
                return OcrEngine.TryCreateFromLanguage(new Language(settings.OcrLanguageTag));
            }
            catch
            {
                return null;
            }
        }

        return OcrEngine.TryCreateFromUserProfileLanguages();
    }

    private static Bitmap Resize(Bitmap source, int width, int height)
    {
        var resized = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        using var graphics = Graphics.FromImage(resized);
        graphics.CompositingQuality = CompositingQuality.HighSpeed;
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        graphics.SmoothingMode = SmoothingMode.HighSpeed;
        graphics.DrawImage(source, 0, 0, width, height);
        return resized;
    }

    private static (string Text, RectangleF Bounds) ToLine(OcrLine line, int screenLeft, int screenTop, double scale)
    {
        var rects = line.Words.Select(word => word.BoundingRect).ToList();
        if (rects.Count == 0)
            return (line.Text.Trim(), RectangleF.Empty);

        var left = rects.Min(rect => rect.X);
        var top = rects.Min(rect => rect.Y);
        var right = rects.Max(rect => rect.X + rect.Width);
        var bottom = rects.Max(rect => rect.Y + rect.Height);

        return (
            line.Text.Trim(),
            new RectangleF(
                (float)(screenLeft + left / scale),
                (float)(screenTop + top / scale),
                (float)((right - left) / scale),
                (float)((bottom - top) / scale)));
    }
}
