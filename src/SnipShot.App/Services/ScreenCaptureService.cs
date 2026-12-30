using System.ComponentModel;
using System.Runtime.InteropServices;
using SnipShot.Core.Geometry;
using SnipShot.Core.Imaging;
using SnipShot.Native;

namespace SnipShot.Services;

/// <summary>
/// Captures a rectangle of the virtual screen using GDI BitBlt (simple, reliable for still screenshots).
/// Milestone M0 decision gate: if testing shows problems (HDR, protected content) evaluate Windows.Graphics.Capture.
/// </summary>
internal static class ScreenCaptureService
{
    public static PixelBuffer Capture(PixelRect area)
    {
        if (area.IsEmpty) throw new ArgumentException("Capture area is empty.", nameof(area));

        IntPtr screenDc = NativeMethods.GetDC(IntPtr.Zero);
        if (screenDc == IntPtr.Zero) throw new InvalidOperationException("Could not get the screen device context.");

        IntPtr memDc = IntPtr.Zero, dib = IntPtr.Zero, previous = IntPtr.Zero;
        try
        {
            memDc = NativeMethods.CreateCompatibleDC(screenDc);
            if (memDc == IntPtr.Zero) throw new InvalidOperationException("CreateCompatibleDC failed.");

            var bmi = new NativeMethods.BITMAPINFO
            {
                bmiHeader = new NativeMethods.BITMAPINFOHEADER
                {
                    biSize = (uint)Marshal.SizeOf<NativeMethods.BITMAPINFOHEADER>(),
                    biWidth = area.Width,
                    biHeight = -area.Height,   // negative = top-down rows
                    biPlanes = 1,
                    biBitCount = 32,
                    biCompression = 0,         // BI_RGB
                },
            };

            dib = NativeMethods.CreateDIBSection(screenDc, ref bmi, 0, out IntPtr bits, IntPtr.Zero, 0);
            if (dib == IntPtr.Zero || bits == IntPtr.Zero) throw new InvalidOperationException("CreateDIBSection failed.");

            previous = NativeMethods.SelectObject(memDc, dib);

            if (!NativeMethods.BitBlt(memDc, 0, 0, area.Width, area.Height, screenDc, area.X, area.Y,
                    NativeMethods.SRCCOPY | NativeMethods.CAPTUREBLT))
                throw new Win32Exception(Marshal.GetLastWin32Error(), "BitBlt failed.");

            var buffer = new PixelBuffer(area.Width, area.Height);
            Marshal.Copy(bits, buffer.Pixels, 0, buffer.Pixels.Length);
            buffer.ForceOpaque();
            return buffer;
        }
        finally
        {
            if (previous != IntPtr.Zero) NativeMethods.SelectObject(memDc, previous);
            if (dib != IntPtr.Zero) NativeMethods.DeleteObject(dib);
            if (memDc != IntPtr.Zero) NativeMethods.DeleteDC(memDc);
            NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
        }
    }
}
