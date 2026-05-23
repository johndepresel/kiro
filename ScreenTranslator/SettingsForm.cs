using System.Globalization;
using System.Windows.Forms;

namespace ScreenTranslator;

public sealed class SettingsForm : Form
{
    private readonly TextBox _endpoint = new();
    private readonly TextBox _apiKey = new();
    private readonly TextBox _model = new();
    private readonly TextBox _targetLanguage = new();
    private readonly TextBox _ocrLanguage = new();
    private readonly TextBox _hotkey = new();
    private readonly NumericUpDown _interval = new();
    private readonly NumericUpDown _fontSize = new();
    private readonly TextBox _textColor = new();
    private readonly TextBox _backgroundColor = new();
    private readonly NumericUpDown _temperature = new();
    private readonly TextBox _prompt = new();
    private readonly CheckBox _enabled = new();
    private readonly AppSettings _settings;

    public event EventHandler<AppSettings>? Saved;

    public SettingsForm(AppSettings settings)
    {
        _settings = settings;
        Text = "ScreenTranslator settings";
        Width = 760;
        Height = 720;
        StartPosition = FormStartPosition.CenterScreen;
        MinimizeBox = false;
        MaximizeBox = false;

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 13,
            Padding = new Padding(12),
            AutoScroll = true
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(table);

        _enabled.Text = "Translation enabled";
        _enabled.Checked = settings.Enabled;

        ConfigureNumeric(_interval, 500, 30000, settings.RefreshIntervalMs, 100);
        ConfigureNumeric(_fontSize, 8, 48, settings.FontSize, 1);
        ConfigureNumeric(_temperature, 0, 2, (decimal)settings.Temperature, 1);
        _temperature.DecimalPlaces = 2;
        _temperature.Increment = 0.05m;

        _endpoint.Text = settings.ApiEndpoint;
        _apiKey.Text = settings.ApiKey;
        _apiKey.UseSystemPasswordChar = true;
        _model.Text = settings.Model;
        _targetLanguage.Text = settings.TargetLanguage;
        _ocrLanguage.Text = settings.OcrLanguageTag;
        _hotkey.Text = settings.ToggleHotkey;
        _textColor.Text = settings.TextColor;
        _backgroundColor.Text = settings.BackgroundColor;
        _prompt.Text = settings.Prompt;
        _prompt.Multiline = true;
        _prompt.Height = 120;
        _prompt.ScrollBars = ScrollBars.Vertical;

        AddRow(table, "Enabled", _enabled);
        AddRow(table, "API endpoint", _endpoint);
        AddRow(table, "API key", _apiKey);
        AddRow(table, "Model", _model);
        AddRow(table, "Target language", _targetLanguage);
        AddRow(table, "OCR language tag", _ocrLanguage);
        AddRow(table, "Toggle hotkey", _hotkey);
        AddRow(table, "Refresh interval, ms", _interval);
        AddRow(table, "Font size", _fontSize);
        AddRow(table, "Text color", _textColor);
        AddRow(table, "Background color", _backgroundColor);
        AddRow(table, "Temperature", _temperature);
        AddRow(table, "Prompt", _prompt);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, Height = 46, Padding = new Padding(8) };
        var save = new Button { Text = "Save", Width = 110, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", Width = 110, DialogResult = DialogResult.Cancel };
        buttons.Controls.Add(save);
        buttons.Controls.Add(cancel);
        Controls.Add(buttons);

        save.Click += (_, _) => Save();
        cancel.Click += (_, _) => Close();
    }

    private static void AddRow(TableLayoutPanel table, string label, Control control)
    {
        control.Dock = DockStyle.Fill;
        var labelControl = new Label { Text = label, Dock = DockStyle.Fill, TextAlign = System.Drawing.ContentAlignment.MiddleLeft };
        table.Controls.Add(labelControl);
        table.Controls.Add(control);
    }

    private static void ConfigureNumeric(NumericUpDown numeric, decimal min, decimal max, decimal value, decimal increment)
    {
        numeric.Minimum = min;
        numeric.Maximum = max;
        numeric.Value = Math.Min(max, Math.Max(min, value));
        numeric.Increment = increment;
    }

    private void Save()
    {
        _settings.Enabled = _enabled.Checked;
        _settings.ApiEndpoint = _endpoint.Text.Trim();
        _settings.ApiKey = _apiKey.Text.Trim();
        _settings.Model = _model.Text.Trim();
        _settings.TargetLanguage = _targetLanguage.Text.Trim();
        _settings.OcrLanguageTag = _ocrLanguage.Text.Trim();
        _settings.ToggleHotkey = _hotkey.Text.Trim();
        _settings.RefreshIntervalMs = (int)_interval.Value;
        _settings.FontSize = (int)_fontSize.Value;
        _settings.TextColor = _textColor.Text.Trim();
        _settings.BackgroundColor = _backgroundColor.Text.Trim();
        _settings.Temperature = double.Parse(_temperature.Value.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        _settings.Prompt = _prompt.Text.Trim();

        SettingsStore.Save(_settings);
        Saved?.Invoke(this, _settings);
        Close();
    }
}
