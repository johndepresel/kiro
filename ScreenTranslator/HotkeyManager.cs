using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ScreenTranslator;

public sealed class HotkeyManager : NativeWindow, IDisposable
{
    private const int WmHotkey = 0x0312;
    private const int HotkeyId = 9182;
    private bool _registered;

    public event EventHandler? Pressed;

    public HotkeyManager()
    {
        CreateHandle(new CreateParams());
    }

    public void Register(string hotkey)
    {
        Unregister();

        if (!TryParse(hotkey, out var modifiers, out var key))
            throw new InvalidOperationException($"Invalid hotkey: {hotkey}");

        if (!RegisterHotKey(Handle, HotkeyId, modifiers, (uint)key))
            throw new Win32Exception(Marshal.GetLastWin32Error(), $"Cannot register hotkey {hotkey}");

        _registered = true;
    }

    public void Unregister()
    {
        if (_registered)
        {
            UnregisterHotKey(Handle, HotkeyId);
            _registered = false;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmHotkey && m.WParam.ToInt32() == HotkeyId)
            Pressed?.Invoke(this, EventArgs.Empty);

        base.WndProc(ref m);
    }

    public void Dispose()
    {
        Unregister();
        DestroyHandle();
    }

    private static bool TryParse(string value, out uint modifiers, out Keys key)
    {
        modifiers = 0;
        key = Keys.None;

        var parts = value.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        foreach (var part in parts)
        {
            if (part.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) ||
                part.Equals("Control", StringComparison.OrdinalIgnoreCase))
                modifiers |= 0x0002;
            else if (part.Equals("Alt", StringComparison.OrdinalIgnoreCase))
                modifiers |= 0x0001;
            else if (part.Equals("Shift", StringComparison.OrdinalIgnoreCase))
                modifiers |= 0x0004;
            else if (part.Equals("Win", StringComparison.OrdinalIgnoreCase) ||
                     part.Equals("Windows", StringComparison.OrdinalIgnoreCase))
                modifiers |= 0x0008;
            else if (Enum.TryParse(part, true, out Keys parsed))
                key = parsed;
            else if (part.Length == 1)
                key = (Keys)char.ToUpperInvariant(part[0]);
        }

        return key != Keys.None;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
