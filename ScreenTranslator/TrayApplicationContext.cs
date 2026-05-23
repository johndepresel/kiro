using System.Windows.Forms;

namespace ScreenTranslator;

public sealed class TrayApplicationContext : ApplicationContext
{
    private readonly NotifyIcon _notifyIcon;
    private readonly OverlayForm _overlay = new();
    private readonly OcrService _ocrService = new();
    private readonly TranslatorService _translatorService = new();
    private readonly HotkeyManager _hotkeyManager = new();
    private readonly System.Windows.Forms.Timer _timer = new();
    private AppSettings _settings;
    private CancellationTokenSource? _scanCts;
    private bool _scanInProgress;

    public TrayApplicationContext()
    {
        _settings = SettingsStore.Load();

        _notifyIcon = new NotifyIcon
        {
            Text = "ScreenTranslator",
            Icon = System.Drawing.SystemIcons.Application,
            Visible = true,
            ContextMenuStrip = BuildMenu()
        };
        _notifyIcon.DoubleClick += (_, _) => ShowSettings();

        _hotkeyManager.Pressed += (_, _) => ToggleEnabled();
        RegisterHotkey();

        _timer.Interval = Math.Max(500, _settings.RefreshIntervalMs);
        _timer.Tick += async (_, _) => await ScanOnceAsync();
        _timer.Start();

        if (string.IsNullOrWhiteSpace(_settings.ApiKey))
            BeginInvokeShowSettings();
    }

    private ContextMenuStrip BuildMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Настройки", null, (_, _) => ShowSettings());
        menu.Items.Add("Включить/выключить", null, (_, _) => ToggleEnabled());
        menu.Items.Add("Выход", null, (_, _) => ExitThread());
        return menu;
    }

    private async Task ScanOnceAsync()
    {
        if (!_settings.Enabled || _scanInProgress)
            return;

        _scanInProgress = true;
        _scanCts?.Cancel();
        _scanCts = new CancellationTokenSource();
        var token = _scanCts.Token;

        try
        {
            if (_overlay.Visible)
            {
                _overlay.Hide();
                await Task.Delay(90, token);
            }

            var recognized = await _ocrService.CaptureAsync(_settings, token);
            var texts = recognized.Select(line => line.Text).ToList();
            var translations = await _translatorService.TranslateAsync(texts, _settings, token);
            var lines = recognized
                .Zip(translations, (source, translation) => new ScreenTextLine(source.Text, translation, source.Bounds))
                .ToList();

            if (_settings.Enabled)
                _overlay.UpdateLines(lines, _settings);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            _overlay.Hide();
            _settings.Enabled = false;
            SettingsStore.Save(_settings);
            _notifyIcon.ShowBalloonTip(7000, "ScreenTranslator paused", ex.Message, ToolTipIcon.Warning);
        }
        finally
        {
            _scanInProgress = false;
        }
    }

    private void ToggleEnabled()
    {
        _settings.Enabled = !_settings.Enabled;
        SettingsStore.Save(_settings);

        if (!_settings.Enabled)
            _overlay.Hide();

        _notifyIcon.ShowBalloonTip(1500, "ScreenTranslator", _settings.Enabled ? "Перевод включен" : "Перевод выключен", ToolTipIcon.Info);
    }

    private void ShowSettings()
    {
        using var form = new SettingsForm(_settings);
        form.Saved += (_, settings) => ApplySettings(settings);
        form.ShowDialog();
    }

    private void ApplySettings(AppSettings settings)
    {
        _settings = settings;
        _timer.Interval = Math.Max(500, _settings.RefreshIntervalMs);
        RegisterHotkey();

        if (!_settings.Enabled)
            _overlay.Hide();
    }

    private void RegisterHotkey()
    {
        try
        {
            _hotkeyManager.Register(_settings.ToggleHotkey);
        }
        catch (Exception ex)
        {
            _notifyIcon.ShowBalloonTip(7000, "Hotkey error", ex.Message, ToolTipIcon.Warning);
        }
    }

    private void BeginInvokeShowSettings()
    {
        var settingsTimer = new System.Windows.Forms.Timer { Interval = 700 };
        settingsTimer.Tick += (_, _) =>
        {
            settingsTimer.Stop();
            settingsTimer.Dispose();
            if (Application.OpenForms.Count == 0)
                ShowSettings();
        };
        settingsTimer.Start();
    }

    protected override void ExitThreadCore()
    {
        _scanCts?.Cancel();
        _timer.Stop();
        _overlay.Close();
        _hotkeyManager.Dispose();
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        base.ExitThreadCore();
    }
}
