using System.Drawing;

namespace ScreenTranslator;

public sealed class AppSettings
{
    public bool Enabled { get; set; } = true;
    public string ApiEndpoint { get; set; } = "https://api.openai.com/v1/chat/completions";
    public string ApiKey { get; set; } = "";
    public string Model { get; set; } = "gpt-4o-mini";
    public string TargetLanguage { get; set; } = "Russian";
    public string OcrLanguageTag { get; set; } = "";
    public string ToggleHotkey { get; set; } = "Ctrl+Shift+T";
    public int RefreshIntervalMs { get; set; } = 2500;
    public int FontSize { get; set; } = 18;
    public string TextColor { get; set; } = "#FFFFFF";
    public string BackgroundColor { get; set; } = "#AA111111";
    public double Temperature { get; set; } = 0.1;
    public string Prompt { get; set; } =
        "Translate every item into natural Russian. Preserve numbers, keyboard shortcuts, product names, paths, code identifiers, and UI labels. Do not add explanations. Return only a JSON array with the same item count and order.";

    public Color ParsedTextColor()
    {
        try { return ColorTranslator.FromHtml(TextColor); }
        catch { return Color.White; }
    }

    public Color ParsedBackgroundColor()
    {
        try { return ColorTranslator.FromHtml(BackgroundColor); }
        catch { return Color.FromArgb(170, 17, 17, 17); }
    }
}
