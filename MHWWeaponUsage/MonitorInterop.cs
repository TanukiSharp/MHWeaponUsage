using System;
using System.Runtime.InteropServices;

namespace MHWWeaponUsage;

/// <summary>
/// Just enough of the Win32 monitor API to know which screen a window sits on and where that
/// screen starts. The alternative, System.Windows.Forms.Screen, would mean pulling the whole
/// Windows Forms stack into a WPF application for a single rectangle.
/// </summary>
internal static class MonitorInterop
{
    /// <summary>
    /// Falls back to the closest monitor when the window is entirely outside of every screen.
    /// </summary>
    private const int MonitorDefaultToNearest = 2;

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr handle, int flags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfoW(IntPtr monitor, ref MonitorInfo monitorInfo);

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public Rect Monitor;
        public Rect WorkArea;
        public uint Flags;
    }

    /// <summary>
    /// Returns the top edge, in physical pixels, of the monitor the given window sits on, or null
    /// when it cannot be determined.
    /// </summary>
    public static int? GetMonitorTop(IntPtr windowHandle)
    {
        if (windowHandle == IntPtr.Zero)
            return null;

        IntPtr monitor = MonitorFromWindow(windowHandle, MonitorDefaultToNearest);

        if (monitor == IntPtr.Zero)
            return null;

        var monitorInfo = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };

        return GetMonitorInfoW(monitor, ref monitorInfo) ? monitorInfo.Monitor.Top : null;
    }
}
