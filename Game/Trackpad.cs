using Godot;
using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

/// Reads two-finger scrolling straight from AppKit. Godot folds the finger movement and the
/// inertia that macOS adds after the fingers lift into one gesture; for aiming only the fingers
/// may count, so the two are kept apart here.
public static unsafe class Trackpad
{
    /// Points moved by the fingers since last read, and points added by inertia.
    public static Vector2 Fingers, Glide;
    /// Points the pointer was dragged with the button down. A three-finger drag arrives this way.
    public static Vector2 Drag;
    public static bool Touching { get; private set; }
    public static bool Active { get; private set; }
    public static int FingerEvents, GlideEvents;
    static IntPtr monitor;

    const string Objc = "/usr/lib/libobjc.A.dylib", Cg = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
    [DllImport(Objc)] static extern IntPtr objc_getClass(string name);
    [DllImport(Objc)] static extern IntPtr sel_registerName(string name);
    [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern IntPtr Send(IntPtr o, IntPtr s);
    [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern IntPtr Send(IntPtr o, IntPtr s, IntPtr a);
    [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern IntPtr Send(IntPtr o, IntPtr s, IntPtr a, byte b);
    [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern double SendDouble(IntPtr o, IntPtr s);
    [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern byte SendBool(IntPtr o, IntPtr s);
    [DllImport(Objc, EntryPoint = "objc_msgSend")] static extern IntPtr SendMonitor(IntPtr o, IntPtr s, ulong mask, IntPtr block);
    [DllImport(Cg)] static extern IntPtr CGEventCreateScrollWheelEvent2(IntPtr source, uint unit, uint wheels, int w1, int w2, int w3);
    [DllImport(Cg)] static extern void CGEventSetIntegerValueField(IntPtr e, uint field, long value);

    static readonly IntPtr sPhase = sel_registerName("phase"), sMomentum = sel_registerName("momentumPhase"), sPrecise = sel_registerName("hasPreciseScrollingDeltas"),
        sX = sel_registerName("scrollingDeltaX"), sY = sel_registerName("scrollingDeltaY"),
        sType = sel_registerName("type"), sDX = sel_registerName("deltaX"), sDY = sel_registerName("deltaY");

    [StructLayout(LayoutKind.Sequential)] struct Block { public IntPtr Isa; public int Flags, Reserved; public IntPtr Invoke, Descriptor; }
    [StructLayout(LayoutKind.Sequential)] struct Descriptor { public ulong Reserved, Size; }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    static IntPtr OnScroll(IntPtr block, IntPtr e)
    {
        try
        {
            if (Send(e, sType) == 6) { Drag += new Vector2((float)SendDouble(e, sDX), (float)SendDouble(e, sDY)); return e; }
            if (SendBool(e, sPrecise) == 0) return e;       // an ordinary mouse wheel: leave it to the engine
            long phase = Send(e, sPhase), momentum = Send(e, sMomentum);
            var d = new Vector2(-(float)SendDouble(e, sX), -(float)SendDouble(e, sY));
            if (momentum != 0) { Glide += d; GlideEvents++; Touching = false; }
            else { Fingers += d; FingerEvents++; Touching = (phase & (8 | 16)) == 0; }
            return IntPtr.Zero;                             // handled here, the engine must not see it twice
        }
        catch { return e; }
    }

    public static void Start()
    {
        if (Active || OS.GetName() != "macOS") return;
        try
        {
            var system = NativeLibrary.Load("/usr/lib/libSystem.B.dylib");
            var d = (Descriptor*)NativeMemory.AllocZeroed((nuint)sizeof(Descriptor)); d->Size = (ulong)sizeof(Block);
            var b = (Block*)NativeMemory.AllocZeroed((nuint)sizeof(Block));
            b->Isa = NativeLibrary.GetExport(system, "_NSConcreteGlobalBlock"); b->Flags = 1 << 28;
            b->Invoke = (IntPtr)(delegate* unmanaged[Cdecl]<IntPtr, IntPtr, IntPtr>)&OnScroll; b->Descriptor = (IntPtr)d;
            monitor = SendMonitor(objc_getClass("NSEvent"), sel_registerName("addLocalMonitorForEventsMatchingMask:handler:"), 1UL << 22 | 1UL << 6, (IntPtr)b);
            Active = monitor != IntPtr.Zero;
        }
        catch (Exception e) { GD.Print("Trackpad monitor unavailable: ", e.Message); }
    }
    public static void Stop()
    {
        if (!Active) return;
        Send(objc_getClass("NSEvent"), sel_registerName("removeMonitor:"), monitor); Active = false;
    }

    [StructLayout(LayoutKind.Sequential)] struct Point { public double X, Y; }
    [DllImport(Cg)] static extern IntPtr CGEventCreateMouseEvent(IntPtr source, uint type, Point at, uint button);
    /// Test only: left button down (1), up (2) or dragged (6), delivered to the engine's view.
    public static void SynthesizeMouse(uint type, int dx, int dy, double x, double y)
    {
        var cg = CGEventCreateMouseEvent(IntPtr.Zero, type, new Point { X = x, Y = y }, 0);
        CGEventSetIntegerValueField(cg, 4, dx); CGEventSetIntegerValueField(cg, 5, dy); CGEventSetIntegerValueField(cg, 1, 1);
        var e = Send(objc_getClass("NSEvent"), sel_registerName("eventWithCGEvent:"), cg);
        var app = Send(objc_getClass("NSApplication"), sel_registerName("sharedApplication"));
        if (type == 6) { Send(app, sel_registerName("postEvent:atStart:"), e, 0); return; }
        var view = Send(Send(Send(app, sel_registerName("windows")), sel_registerName("firstObject")), sel_registerName("contentView"));
        Send(view, sel_registerName(type == 1 ? "mouseDown:" : type == 2 ? "mouseUp:" : "mouseDragged:"), e);
    }

    /// Test only: a real AppKit scroll event, sent through this app's own queue.
    /// phase 1 began, 2 changed, 4 ended; momentum 1 begin, 2 continue, 3 end.
    public static void Synthesize(int x, int y, int phase, int momentum)
    {
        var cg = CGEventCreateScrollWheelEvent2(IntPtr.Zero, 0, 2, y, x, 0);
        CGEventSetIntegerValueField(cg, 88, 1); CGEventSetIntegerValueField(cg, 99, phase); CGEventSetIntegerValueField(cg, 123, momentum);
        var e = Send(objc_getClass("NSEvent"), sel_registerName("eventWithCGEvent:"), cg);
        var app = Send(objc_getClass("NSApplication"), sel_registerName("sharedApplication"));
        if (Active) { Send(app, sel_registerName("postEvent:atStart:"), e, 0); return; }
        // Without the monitor, hand it to the engine's own view.
        var windows = Send(app, sel_registerName("windows")); var window = Send(windows, sel_registerName("firstObject"));
        Send(Send(window, sel_registerName("contentView")), sel_registerName("scrollWheel:"), e);
    }
}
