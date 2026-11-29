// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;

namespace D3SaveEditor.Gui
{
    internal static class OptionalBitmap
    {
        internal static BitmapImage TryLoad(string directory, string fileName,
            int decodePixelWidth = 0, int decodePixelHeight = 0)
        {
            string path = Path.Combine(directory, fileName);
            if (!File.Exists(path))
                return null;

            try
            {
                using (var input = File.OpenRead(path))
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    // Decode from a local stream once, without deferred URI/resource lookup.
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.DecodePixelWidth = decodePixelWidth;
                    bitmap.DecodePixelHeight = decodePixelHeight;
                    bitmap.StreamSource = input;
                    bitmap.EndInit();
                    bitmap.Freeze();
                    return bitmap;
                }
            }
            catch (Exception failure) when (failure is IOException || failure is UnauthorizedAccessException ||
                failure is FileFormatException || failure is NotSupportedException ||
                failure is ArgumentException || failure is COMException)
            {
                return null;
            }
        }
    }
}
