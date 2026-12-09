using System.Runtime.InteropServices;
using RoundCorners.Core;

namespace RoundCorners;

/// <summary>
/// Renders an anti-aliased corner mask with Direct2D into a GDI device context
/// (a 32-bit premultiplied DIB that is then handed to UpdateLayeredWindow).
/// Direct2D is called through raw vtable slots to stay Native AOT friendly and dependency free.
/// Create one instance per redraw and dispose it right after; nothing is kept alive while idle.
/// </summary>
internal sealed unsafe class CornerRenderer : IDisposable
{
    private static readonly Guid IidD2D1Factory = new("06152247-6f50-465a-9245-118bfd3b6007");

    // Vtable slots (d2d1.h declaration order, IUnknown = 0..2).
    private const int SlotRelease = 2;
    private const int FactoryCreatePathGeometry = 10;
    private const int FactoryCreateDCRenderTarget = 16;
    private const int PathGeometryOpen = 17;
    private const int SinkBeginFigure = 5;
    private const int SinkEndFigure = 8;
    private const int SinkClose = 9;
    private const int SinkAddLine = 10;
    private const int SinkAddArc = 14;
    private const int TargetCreateSolidColorBrush = 8;
    private const int TargetFillGeometry = 23;
    private const int TargetSetTransform = 30;
    private const int TargetClear = 47;
    private const int TargetBeginDraw = 48;
    private const int TargetEndDraw = 49;
    private const int DCTargetBindDC = 57;

    private IntPtr _factory;
    private IntPtr _target;

    public CornerRenderer()
    {
        try
        {
            Guid iid = IidD2D1Factory;
            IntPtr factory;
            Check(D2D1CreateFactory(0 /* SINGLE_THREADED */, &iid, IntPtr.Zero, &factory), "D2D1CreateFactory");
            _factory = factory;

            var props = new D2D1_RENDER_TARGET_PROPERTIES
            {
                Type = 1, // SOFTWARE: tiny bitmaps, no GPU device needed.
                PixelFormat = 87, // DXGI_FORMAT_B8G8R8A8_UNORM
                AlphaMode = 1, // PREMULTIPLIED
                DpiX = 96, // 1 DIP == 1 pixel; DPI scaling is applied to the radius by the caller.
                DpiY = 96,
            };
            IntPtr target;
            Check(((delegate* unmanaged<IntPtr, D2D1_RENDER_TARGET_PROPERTIES*, IntPtr*, int>)Slot(_factory, FactoryCreateDCRenderTarget))(
                _factory, &props, &target), "CreateDCRenderTarget");
            _target = target;
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    /// <summary>Draws the mask for <paramref name="corner"/> into a size x size bitmap selected in <paramref name="hdc"/>.</summary>
    public void Render(IntPtr hdc, int size, Corner corner, uint rgb)
    {
        var bounds = new RECT { Right = size, Bottom = size };
        Check(((delegate* unmanaged<IntPtr, IntPtr, RECT*, int>)Slot(_target, DCTargetBindDC))(_target, hdc, &bounds), "BindDC");

        IntPtr geometry = CreateTopLeftGeometry(size);
        IntPtr brush = IntPtr.Zero;
        try
        {
            var color = new D2D1_COLOR_F
            {
                R = ((rgb >> 16) & 0xFF) / 255f,
                G = ((rgb >> 8) & 0xFF) / 255f,
                B = (rgb & 0xFF) / 255f,
                A = 1f,
            };
            Check(((delegate* unmanaged<IntPtr, D2D1_COLOR_F*, void*, IntPtr*, int>)Slot(_target, TargetCreateSolidColorBrush))(
                _target, &color, null, &brush), "CreateSolidColorBrush");

            var transparent = default(D2D1_COLOR_F);
            D2D1_MATRIX_3X2_F transform = MirrorFor(corner, size);

            ((delegate* unmanaged<IntPtr, void>)Slot(_target, TargetBeginDraw))(_target);
            ((delegate* unmanaged<IntPtr, D2D1_COLOR_F*, void>)Slot(_target, TargetClear))(_target, &transparent);
            ((delegate* unmanaged<IntPtr, D2D1_MATRIX_3X2_F*, void>)Slot(_target, TargetSetTransform))(_target, &transform);
            ((delegate* unmanaged<IntPtr, IntPtr, IntPtr, IntPtr, void>)Slot(_target, TargetFillGeometry))(
                _target, geometry, brush, IntPtr.Zero);
            Check(((delegate* unmanaged<IntPtr, ulong*, ulong*, int>)Slot(_target, TargetEndDraw))(_target, null, null), "EndDraw");
        }
        finally
        {
            Release(brush);
            Release(geometry);
        }
    }

    public void Dispose()
    {
        Release(_target);
        Release(_factory);
        _target = IntPtr.Zero;
        _factory = IntPtr.Zero;
    }

    /// <summary>
    /// The area outside a quarter circle in the top-left corner:
    /// (0,0) -> (r,0) -> arc (center r,r) -> (0,r) -> close.
    /// </summary>
    private IntPtr CreateTopLeftGeometry(float r)
    {
        IntPtr path;
        Check(((delegate* unmanaged<IntPtr, IntPtr*, int>)Slot(_factory, FactoryCreatePathGeometry))(_factory, &path), "CreatePathGeometry");
        IntPtr sink = IntPtr.Zero;
        try
        {
            Check(((delegate* unmanaged<IntPtr, IntPtr*, int>)Slot(path, PathGeometryOpen))(path, &sink), "ID2D1PathGeometry.Open");

            ((delegate* unmanaged<IntPtr, D2D_POINT_2F, int, void>)Slot(sink, SinkBeginFigure))(
                sink, new D2D_POINT_2F(0, 0), 0 /* FILLED */);
            ((delegate* unmanaged<IntPtr, D2D_POINT_2F, void>)Slot(sink, SinkAddLine))(sink, new D2D_POINT_2F(r, 0));
            var arc = new D2D1_ARC_SEGMENT
            {
                Point = new D2D_POINT_2F(0, r),
                Size = new D2D_SIZE_F { Width = r, Height = r },
                SweepDirection = 0, // COUNTER_CLOCKWISE
                ArcSize = 0, // SMALL
            };
            ((delegate* unmanaged<IntPtr, D2D1_ARC_SEGMENT*, void>)Slot(sink, SinkAddArc))(sink, &arc);
            ((delegate* unmanaged<IntPtr, int, void>)Slot(sink, SinkEndFigure))(sink, 1 /* CLOSED */);
            Check(((delegate* unmanaged<IntPtr, int>)Slot(sink, SinkClose))(sink), "ID2D1GeometrySink.Close");
            return path;
        }
        catch
        {
            Release(path);
            throw;
        }
        finally
        {
            Release(sink);
        }
    }

    /// <summary>Mirrors the top-left shape into the requested corner.</summary>
    private static D2D1_MATRIX_3X2_F MirrorFor(Corner corner, float size)
    {
        bool flipX = corner is Corner.TopRight or Corner.BottomRight;
        bool flipY = corner is Corner.BottomLeft or Corner.BottomRight;
        return new D2D1_MATRIX_3X2_F
        {
            M11 = flipX ? -1 : 1,
            M22 = flipY ? -1 : 1,
            M31 = flipX ? size : 0,
            M32 = flipY ? size : 0,
        };
    }

    private static void* Slot(IntPtr comObject, int index) => (*(void***)comObject)[index];

    private static void Release(IntPtr comObject)
    {
        if (comObject != IntPtr.Zero)
        {
            ((delegate* unmanaged<IntPtr, uint>)Slot(comObject, SlotRelease))(comObject);
        }
    }

    private static void Check(int hr, string operation)
    {
        if (hr < 0)
        {
            throw new InvalidOperationException($"{operation} failed with HRESULT 0x{hr:X8}.");
        }
    }

    [DllImport("d2d1.dll", ExactSpelling = true)]
    private static extern int D2D1CreateFactory(int factoryType, Guid* riid, IntPtr options, IntPtr* factory);

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct D2D_POINT_2F(float x, float y)
    {
        public readonly float X = x;
        public readonly float Y = y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct D2D_SIZE_F
    {
        public float Width;
        public float Height;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct D2D1_COLOR_F
    {
        public float R;
        public float G;
        public float B;
        public float A;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct D2D1_MATRIX_3X2_F
    {
        public float M11;
        public float M12;
        public float M21;
        public float M22;
        public float M31;
        public float M32;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct D2D1_ARC_SEGMENT
    {
        public D2D_POINT_2F Point;
        public D2D_SIZE_F Size;
        public float RotationAngle;
        public int SweepDirection;
        public int ArcSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct D2D1_RENDER_TARGET_PROPERTIES
    {
        public int Type;
        public uint PixelFormat;
        public int AlphaMode;
        public float DpiX;
        public float DpiY;
        public int Usage;
        public int MinLevel;
    }
}
