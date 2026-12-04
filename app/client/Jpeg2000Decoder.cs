// SPDX-License-Identifier: GPL-2.0-only
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace NekoDrop;
internal static class Jpeg2000Decoder
{
    [DllImport("AuroraJpeg2000.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern int aurora_jp2_decode(byte[] data, nuint size, out IntPtr pixels, out uint width, out uint height);
    [DllImport("AuroraJpeg2000.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern void aurora_jp2_free(IntPtr pixels);

    internal static BitmapSource? Decode(string path)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        if (file.Length < 12 || file.Length > 16 * 1024 * 1024) return null;
        var data = new byte[(int)file.Length]; file.ReadExactly(data);
        var status = aurora_jp2_decode(data, (nuint)data.Length, out var pixels, out var width, out var height);
        try
        {
            if (status != 0 || pixels == IntPtr.Zero) return null;
            var stride = checked((int)width * 4);
            var bitmap = BitmapSource.Create((int)width, (int)height, 96, 96, PixelFormats.Bgra32, null, pixels, checked(stride * (int)height), stride);
            bitmap.Freeze(); return bitmap;
        }
        finally { if (pixels != IntPtr.Zero) aurora_jp2_free(pixels); }
    }
}
