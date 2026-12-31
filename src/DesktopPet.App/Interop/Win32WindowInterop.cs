using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using DesktopPet.Core.Models;

namespace DesktopPet.App.Interop;

public sealed class Win32WindowInterop : IDisposable
{
    private const int GwlExStyle = -20;
    private const int WsExToolWindow = 0x00000080;
    private const int WsExNoActivate = 0x08000000;
    private const int DwmwaExtendedFrameBounds = 9;
    private const int DwmwaCloaked = 14;

    private const int WmMouseActivate = 0x0021;
    private const int MaNoActivate = 3;
    private const int WmWindowPosChanging = 0x0046;
    private const int VkMenu = 0x12;

    private static readonly IntPtr HwndTopmost = new(-1);
    private static readonly IntPtr HwndBottom = new(1);

    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoMove = 0x0002;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;

    private HwndSource? _hwndSource;
    private IntPtr _hwnd;
    private WindowLayerMode _layerMode = WindowLayerMode.AlwaysOnTop;

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowPos
    {
        public IntPtr Hwnd;
        public IntPtr HwndInsertAfter;
        public int X;
        public int Y;
        public int Cx;
        public int Cy;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RectStruct
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PointStruct
    {
        public int X;
        public int Y;
    }

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr hWnd, out RectStruct lpRect);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out PointStruct lpPoint);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RectStruct pvAttribute, int cbAttribute);

    [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
    private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
    private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
    private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
    private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(
        IntPtr hWnd,
        IntPtr hWndInsertAfter,
        int x,
        int y,
        int cx,
        int cy,
        uint uFlags);

    public void Attach(Window window, WindowLayerMode initialMode)
    {
        var helper = new WindowInteropHelper(window);
        _hwnd = helper.Handle;
        if (_hwnd == IntPtr.Zero)
        {
            return;
        }

        // Hide from Alt+Tab and prevent stealing keyboard focus on click (NFR-003)
        var exStyle = GetWindowLongPtr(_hwnd, GwlExStyle).ToInt64();
        exStyle |= WsExToolWindow | WsExNoActivate;
        SetWindowLongPtr(_hwnd, GwlExStyle, new IntPtr(exStyle));

        _hwndSource = HwndSource.FromHwnd(_hwnd);
        _hwndSource?.AddHook(WndProc);

        ApplyLayerMode(window, initialMode);
    }

    public void ApplyLayerMode(Window window, WindowLayerMode mode)
    {
        _layerMode = mode;

        if (mode == WindowLayerMode.AlwaysOnTop)
        {
            window.Topmost = true;
            if (_hwnd != IntPtr.Zero)
            {
                SetWindowPos(_hwnd, HwndTopmost, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpNoActivate);
            }
        }
        else
        {
            window.Topmost = false;
            if (_hwnd != IntPtr.Zero)
            {
                SetWindowPos(_hwnd, HwndBottom, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpNoActivate);
            }
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmMouseActivate)
        {
            // Never steal keyboard focus from user's active application (NFR-003)
            handled = true;
            return new IntPtr(MaNoActivate);
        }

        if (msg == WmWindowPosChanging && _layerMode == WindowLayerMode.DesktopBottom)
        {
            // Keep overlay below normal windows even when interacting with a pet (FR-001, AN-002)
            var pos = Marshal.PtrToStructure<WindowPos>(lParam);
            pos.Flags |= SwpNoActivate;
            if ((pos.Flags & SwpNoZOrder) == 0)
            {
                pos.HwndInsertAfter = HwndBottom;
            }
            Marshal.StructureToPtr(pos, lParam, fDeleteOld: false);
        }

        return IntPtr.Zero;
    }

    private static IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex) =>
        IntPtr.Size == 8 ? GetWindowLongPtr64(hWnd, nIndex) : new IntPtr(GetWindowLong32(hWnd, nIndex));

    private static IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong) =>
        IntPtr.Size == 8 ? SetWindowLongPtr64(hWnd, nIndex, dwNewLong) : new IntPtr(SetWindowLong32(hWnd, nIndex, dwNewLong.ToInt32()));

    public bool IsAltKeyDown() => (GetAsyncKeyState(VkMenu) & 0x8000) != 0;

    public bool TryGetCursorPositionInOverlay(Window overlayWindow, out double x, out double y)
    {
        x = 0;
        y = 0;
        if (!GetCursorPos(out var pt))
        {
            return false;
        }

        var dpi = VisualTreeHelper.GetDpi(overlayWindow);
        var scaleX = Math.Max(0.1, dpi.DpiScaleX);
        var scaleY = Math.Max(0.1, dpi.DpiScaleY);
        x = pt.X / scaleX - overlayWindow.Left;
        y = pt.Y / scaleY - overlayWindow.Top;
        return true;
    }

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);

    private Dictionary<(IntPtr, uint), long> _windowIds = new();
    private long _nextWindowId;

    public IReadOnlyList<WindowPlatformRect> GetOpenWindowTopEdges(Window overlayWindow)
    {
        var results = new List<WindowPlatformRect>(8);
        var seen = new Dictionary<(IntPtr, uint), long>();
        var sample = Environment.TickCount64;
        var dpi = VisualTreeHelper.GetDpi(overlayWindow);
        var scaleX = Math.Max(0.1, dpi.DpiScaleX);
        var scaleY = Math.Max(0.1, dpi.DpiScaleY);
        var overlayLeft = overlayWindow.Left;
        var overlayTop = overlayWindow.Top;
        var overlayW = overlayWindow.Width;
        var overlayH = overlayWindow.Height;
        var selfHwnd = _hwnd;
        var classBuf = new StringBuilder(64);

        EnumWindows((hwnd, _) =>
        {
            if (hwnd == selfHwnd || !IsWindowVisible(hwnd) || IsIconic(hwnd))
            {
                return true;
            }

            GetWindowThreadProcessId(hwnd, out var pid);
            if (pid == Environment.ProcessId) return true;
            var exStyle = GetWindowLongPtr(hwnd, GwlExStyle).ToInt64();
            if (DwmGetWindowAttribute(hwnd, DwmwaCloaked, out int cloaked, sizeof(int)) == 0 && cloaked != 0)
            {
                return true;
            }

            classBuf.Clear();
            GetClassName(hwnd, classBuf, classBuf.Capacity);
            var cls = classBuf.ToString();
            if (cls is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "Windows.UI.Core.CoreWindow")
            {
                return true;
            }

            RectStruct rect;
            if (DwmGetWindowAttribute(hwnd, DwmwaExtendedFrameBounds, out rect, Marshal.SizeOf<RectStruct>()) != 0)
            {
                if (!GetWindowRect(hwnd, out rect)) return true;
            }

            var left = rect.Left / scaleX - overlayLeft;
            var top = rect.Top / scaleY - overlayTop;
            var width = (rect.Right - rect.Left) / scaleX;
            var height = (rect.Bottom - rect.Top) / scaleY;

            if (width <= 0 || height <= 0 || left >= overlayW || left + width <= 0 ||
                top >= overlayH || top + height <= 0) return true;

            // Keep maximized windows in Z order so they can cover other ledges.
            if (!_windowIds.TryGetValue((hwnd, pid), out var id)) id = ++_nextWindowId;
            seen[(hwnd, pid)] = id;
            bool isRealAppWindow = width >= 160 && height >= 100 &&
                (exStyle & WsExToolWindow) == 0 && GetWindowTextLength(hwnd) > 0;
            bool isFullscreenLike = left <= 4 && left + width >= overlayW - 4 &&
                top <= 4 && top + height >= overlayH - 4;
            results.Add(new WindowPlatformRect(left, top, width, height)
            {
                Id = id, SampleMs = sample,
                OccluderOnly = !isRealAppWindow || top < 52 || top > overlayH - 60,
                HasSolidWalls = isRealAppWindow && !isFullscreenLike
            });
            return results.Count < 64;
        }, IntPtr.Zero);

        _windowIds = seen;
        return results;
    }

    public void Dispose()
    {
        _hwndSource?.RemoveHook(WndProc);
        _hwndSource = null;
    }
}
