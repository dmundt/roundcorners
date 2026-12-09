using NUnit.Framework;
using RoundCorners;
using RoundCorners.Core;
using static RoundCorners.Native;

namespace RoundCorners.Tests;

public sealed unsafe class CornerRendererTests
{
    [TestCase(Corner.TopLeft, 2, 2, 29, 29)]
    [TestCase(Corner.TopRight, 29, 2, 2, 29)]
    [TestCase(Corner.BottomLeft, 2, 29, 29, 2)]
    [TestCase(Corner.BottomRight, 29, 29, 2, 2)]
    public void RendersColoredMaskAtRequestedCornerAndLeavesInsideTransparent(
        Corner corner, int maskX, int maskY, int insideX, int insideY)
    {
        const int size = 32;
        const uint color = 0x1C80E4;
        IntPtr dc = CreateCompatibleDC(IntPtr.Zero);
        Assert.That(dc, Is.Not.EqualTo(IntPtr.Zero), "CreateCompatibleDC");

        IntPtr bitmap = IntPtr.Zero;
        IntPtr previous = IntPtr.Zero;
        try
        {
            var header = new BITMAPINFOHEADER
            {
                biSize = (uint)sizeof(BITMAPINFOHEADER),
                biWidth = size,
                biHeight = -size,
                biPlanes = 1,
                biBitCount = 32,
            };
            void* bits;
            bitmap = CreateDIBSection(dc, &header, 0, &bits, IntPtr.Zero, 0);
            Assert.That(bitmap, Is.Not.EqualTo(IntPtr.Zero), "CreateDIBSection");
            Assert.That((IntPtr)bits, Is.Not.EqualTo(IntPtr.Zero), "DIB pixels");
            previous = SelectObject(dc, bitmap);
            Assert.That(previous, Is.Not.EqualTo(IntPtr.Zero), "SelectObject");

            using var renderer = new CornerRenderer();
            renderer.Render(dc, size, corner, color);

            var pixels = (uint*)bits;
            bool hasAntialiasedPixel = false;
            bool allPixelsPremultiplied = true;
            for (int i = 0; i < size * size; i++)
            {
                uint pixel = pixels[i];
                uint alpha = pixel >> 24;
                hasAntialiasedPixel |= alpha is > 0 and < 255;
                allPixelsPremultiplied &= ((pixel >> 16) & 0xFF) <= alpha
                    && ((pixel >> 8) & 0xFF) <= alpha && (pixel & 0xFF) <= alpha;
            }
            Assert.Multiple(() =>
            {
                Assert.That(pixels[(maskY * size) + maskX], Is.EqualTo(0xFF1C80E4u));
                Assert.That(pixels[(insideY * size) + insideX], Is.Zero);
                Assert.That(hasAntialiasedPixel, Is.True);
                Assert.That(allPixelsPremultiplied, Is.True);
            });
        }
        finally
        {
            if (previous != IntPtr.Zero)
            {
                SelectObject(dc, previous);
            }
            if (bitmap != IntPtr.Zero)
            {
                DeleteObject(bitmap);
            }
            DeleteDC(dc);
        }
    }
}
