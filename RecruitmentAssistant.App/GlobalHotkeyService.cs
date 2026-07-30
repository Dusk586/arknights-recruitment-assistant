using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;

namespace RecruitmentAssistant.App;

public sealed class GlobalHotkeyService : IDisposable
{
    private const int HotkeyId = 0x5241;
    private const int WmHotkey = 0x0312;
    private readonly HwndSource _source;
    private readonly Action _onPressed;
    private bool _isRegistered;

    public GlobalHotkeyService(nint windowHandle, Action onPressed)
    {
        _source = HwndSource.FromHwnd(windowHandle)
                  ?? throw new InvalidOperationException(
                      "ウィンドウハンドルを取得できませんでした。");
        _onPressed = onPressed;
        _source.AddHook(WindowProcedure);
    }

    public bool Register(AppSettings settings)
    {
        Unregister();
        if (!settings.HotkeyEnabled)
        {
            return true;
        }

        if (!TryGetVirtualKey(settings.HotkeyKey, out var virtualKey))
        {
            return false;
        }

        var modifiers = 0u;
        if (settings.HotkeyModifiers.Contains(
                "Control",
                StringComparison.Ordinal))
        {
            modifiers |= 0x0002u;
        }
        if (settings.HotkeyModifiers.Contains(
                "Alt",
                StringComparison.Ordinal))
        {
            modifiers |= 0x0001u;
        }
        if (settings.HotkeyModifiers.Contains(
                "Shift",
                StringComparison.Ordinal))
        {
            modifiers |= 0x0004u;
        }

        _isRegistered = RegisterHotKey(
            _source.Handle,
            HotkeyId,
            modifiers | 0x4000u,
            virtualKey);
        return _isRegistered;
    }

    public void Dispose()
    {
        Unregister();
        _source.RemoveHook(WindowProcedure);
    }

    private void Unregister()
    {
        if (!_isRegistered)
        {
            return;
        }

        UnregisterHotKey(_source.Handle, HotkeyId);
        _isRegistered = false;
    }

    private nint WindowProcedure(
        nint hwnd,
        int message,
        nint wParam,
        nint lParam,
        ref bool handled)
    {
        if (message == WmHotkey && wParam == HotkeyId)
        {
            handled = true;
            _onPressed();
        }

        return 0;
    }

    private static bool TryGetVirtualKey(string value, out uint virtualKey)
    {
        if (Enum.TryParse<Key>(value, true, out var key))
        {
            virtualKey = (uint)KeyInterop.VirtualKeyFromKey(key);
            return virtualKey != 0;
        }

        virtualKey = 0;
        return false;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(
        nint hwnd,
        int id,
        uint modifiers,
        uint virtualKey);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(nint hwnd, int id);
}
