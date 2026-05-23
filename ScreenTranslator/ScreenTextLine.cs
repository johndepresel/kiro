using System.Drawing;

namespace ScreenTranslator;

public sealed record ScreenTextLine(string Source, string Translation, RectangleF Bounds);
