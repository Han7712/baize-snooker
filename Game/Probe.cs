using Godot;
using Baize;
using System;
using System.Collections.Generic;
using System.Linq;

/// Automated runs for development. Active only when BAIZE_PROBE is set.
public partial class Main
{
    int ticks; float testTime; ulong lastStamp;
    readonly List<double> times = new();
    IEnumerator<float> script; float waitFor;
    string Out => OS.GetEnvironment("BAIZE_OUT") is { Length: > 0 } s ? s : "user://";

    void Snap(string id) { GetViewport().GetTexture().GetImage().SavePng($"{Out}/{id}.png"); GD.Print("shot ", id, " fps ", Engine.GetFramesPerSecond()); }
    void Expect(string name, bool ok, string detail = "") { GD.Print(ok ? "  ok  " : "FAIL  ", name, "  ", detail); if (!ok) failures++; }
    int failures;
    static void Press(Key k, bool down) => Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = down });
    static void Tap(Key k) { Press(k, true); Press(k, false); }
    void Click(Vector2 v, bool twice = false)
    {
        var at = GetViewport().GetFinalTransform() * v;
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = at, GlobalPosition = at, DoubleClick = twice });
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = at, GlobalPosition = at });
    }
    int sweepLeft; Vector2 sweepStep;
    void Sweep(float x, float y, int frames)
    {
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = new Vector2(600, 260), GlobalPosition = new Vector2(600, 260) });
        sweepLeft = frames; sweepStep = new Vector2(x, y) / frames;
    }
    static void Swipe(float x, float y) => Trackpad.Fingers += new Vector2(x, y);

    void Probe(float dt)
    {
        ticks++; testTime += dt;
        if (sweepLeft > 0)
        {
            if (Trackpad.Active) Trackpad.Drag += sweepStep;
            Input.ParseInputEvent(new InputEventMouseMotion { Relative = sweepStep, ScreenRelative = sweepStep / Points, Velocity = sweepStep * 60, ScreenVelocity = sweepStep * 60 / Points, Position = new Vector2(600, 260), GlobalPosition = new Vector2(600, 260), ButtonMask = MouseButtonMask.Left });
            if (--sweepLeft == 0) Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = new Vector2(600, 260), GlobalPosition = new Vector2(600, 260) });
        }
        ulong now = Time.GetTicksUsec(); if (ticks > 60) times.Add((now - lastStamp) / 1000.0); lastStamp = now;
        script ??= OS.GetEnvironment("BAIZE_PROBE") switch { "table" => LookTable(), "shot" => LookShot(), "panels" => LookPanels(), "play" => PlayThrough(), "flow" => Flow(), "pan" => PanScale(), "pack" => LookPack(), "pad" => Pad(), "bench" or "native" => Bench(), "cost" => Cost(), "audio" => Hear(), "camera" => Glide(), "soak" => Soak(), "steady" => Steady(), "room" => LookRoom(), "cue" => LookCue(), "aa" => CompareAA(), _ => LookTable() };
        if ((waitFor -= dt) > 0) return;
        if (script.MoveNext()) { waitFor = script.Current; return; }
        script = Done();
    }
    IEnumerator<float> Done()
    {
        times.Sort();
        if (times.Count > 20) GD.Print($"frames {times.Count}  mean {1000 / times.Average():0} fps  interface {hud.DrawMs:0.00} ms  p95 {times[(int)(times.Count * .95)]:0.0} ms  p99 {times[(int)(times.Count * .99)]:0.0} ms  failures {failures}");
        CloseGame(failures > 0 ? 1 : 0);
        yield return 99;
    }

    // Short independent scenes, so several can run side by side.
    IEnumerator<float> LookTable()
    {
        yield return .5f; Snap("title");
        StartMode(Mode.Frame); rig.Snap(); SetView(); rig.Snap(); yield return .4f; Snap("stand");
        lean = .05f; SetView(); rig.Snap(); yield return .3f; Snap("down");
        ToggleOverview(); rig.Snap(); yield return .4f; Snap("overview");
    }
    IEnumerator<float> LookShot()
    {
        StartMode(Mode.Frame);
        sim.Find(1).X = .34; sim.Find(1).Y = .30; sim.Cue.X = -.12; sim.Cue.Y = -.55; AimAt(1); lean = .05f; SetView(); rig.Snap(); yield return .5f; Snap("aim");
        angle += .052f; opt.Guide = true; SetView(); rig.Snap(); yield return .3f; Snap("guide"); opt.Guide = false;
        Press(Key.Space, true); yield return .85f; Snap("charge"); Press(Key.Space, false); yield return .75f; Snap("rolling");
        while (state is State.Rolling or State.Stroke) yield return .1f;
        yield return 1.2f; Snap("after");
    }
    IEnumerator<float> LookPanels()
    {
        opt.Best = new[] { 67, 41, 27 }; opt.Recent = new() { 12, 24, 17, 33, 67, 21, 48, 15, 52, 30 }; opt.Shots = 812; opt.Pots = 498; opt.Fifties = 2; opt.Frames = 9;
        StartMode(Mode.Angles); lean = .05f; SetView(); rig.Snap(); yield return .5f; Snap("angles");
        StartMode(Mode.LineUp); rig.Snap(); yield return .4f; Snap("lineup");
panel = "menu"; for (int i = 0; i < 4; i++) { hud.Tab = i; yield return .6f; Snap("menu" + i); } frame.High = 67; frame.Record = true; panel = "over"; yield return .6f; Snap("over"); panel = ""; yield return .5f;
    }

    IEnumerator<float> Bench()
    {
        var vp = GetViewport().GetViewportRid(); RenderingServer.ViewportSetMeasureRenderTime(vp, true);
        StartMode(Mode.Frame); yield return 1.2f; times.Clear();
        var gpu = new List<double>();
        for (int i = 0; i < 2; i++) { power = .95f; Shoot(); while (state is State.Rolling or State.Stroke) { gpu.Add(RenderingServer.ViewportGetMeasuredRenderTimeGpu(vp)); yield return .05f; } yield return .5f; if (state == State.InHand) ConfirmInHand(); }
        ToggleOverview(); yield return .8f; double top = 0; for (int i = 0; i < 10; i++) { top += RenderingServer.ViewportGetMeasuredRenderTimeGpu(vp) / 10; yield return .05f; } ToggleOverview();
        gpu.Sort(); GD.Print($"window {GetWindow().Size} scale {GetViewport().Scaling3DScale:0.00}  gpu mean {gpu.Average():0.0} ms  p95 {gpu[(int)(gpu.Count * .95)]:0.0} ms  overview {top:0.0} ms  cpu {RenderingServer.ViewportGetMeasuredRenderTimeCpu(vp):0.0} ms");
    }
    /// The same hard view (thin inlays, grazing light) under each reconstruction method.
    IEnumerator<float> CompareAA()
    {
        var port = GetViewport(); var vp = port.GetViewportRid(); RenderingServer.ViewportSetMeasureRenderTime(vp, true);
        StartMode(Mode.Frame); bare = true; fixedView = LookFrom(new(1.9f, .75f, 2.9f), new(.55f, 0, .9f), 38); rig.Goal = fixedView.Value; rig.Snap(); yield return 1f;
        float s = port.Scaling3DScale;
        (string, Viewport.Scaling3DModeEnum, Viewport.Msaa, bool, float)[] all = {
            ("spatial", Viewport.Scaling3DModeEnum.MetalfxSpatial, Viewport.Msaa.Msaa4X, false, s), ("temporal", Viewport.Scaling3DModeEnum.MetalfxTemporal, Viewport.Msaa.Disabled, false, s),
            ("temporal75", Viewport.Scaling3DModeEnum.MetalfxTemporal, Viewport.Msaa.Disabled, false, .75f), ("fsr2", Viewport.Scaling3DModeEnum.Fsr2, Viewport.Msaa.Disabled, false, s), ("taa", Viewport.Scaling3DModeEnum.Bilinear, Viewport.Msaa.Disabled, true, .75f) };
        foreach (var (id, mode, ms, taa, scale) in all)
        {
            port.Scaling3DMode = mode; port.Msaa3D = ms; port.UseTaa = taa; port.Scaling3DScale = scale; port.ScreenSpaceAA = id == "spatial" ? Viewport.ScreenSpaceAAEnum.Smaa : Viewport.ScreenSpaceAAEnum.Disabled;
            yield return .9f; double g = 0; for (int i = 0; i < 12; i++) { g += RenderingServer.ViewportGetMeasuredRenderTimeGpu(vp) / 12; yield return .01f; }
            GD.Print($"{id,-11} scale {port.Scaling3DScale:0.00}  gpu {g:0.0} ms"); Snap("aa_" + id);
        }
    }

    /// Fixed viewpoints of the room and the cabinet work, for comparing art changes.
    IEnumerator<float> LookRoom()
    {
        bare = true; state = State.Aim; frame.Phase = Phase.Over; lens.DofBlurFarEnabled = false; yield return .3f;
        (string id, Vector3 eye, Vector3 at, float fov)[] shots = {
            ("r_long", new(1.9f, .55f, 3.6f), new(-.6f, .0f, -1f), 52), ("r_side", new(-2.7f, .5f, 1.6f), new(1.2f, .0f, -.6f), 52),
            ("r_wall", new(1.2f, .4f, .6f), new(4.1f, .5f, .2f), 48), ("r_seat", new(1.7f, .25f, -2.3f), new(3.9f, -.05f, -3.1f), 42),
            ("r_rail", new(1.35f, .34f, 1.15f), new(.86f, .03f, .35f), 34), ("r_pocket", new(1.16f, .26f, 2.12f), new(.86f, .02f, 1.76f), 32),
            ("r_leg", new(1.9f, -.25f, 2.6f), new(.7f, -.45f, 1.3f), 40), ("r_bed", new(.1f, .12f, .55f), new(0f, .0f, -.2f), 34) };
        foreach (var (id, eye, at, fov) in shots) { fixedView = LookFrom(eye, at, fov); rig.Goal = fixedView.Value; rig.Snap(); yield return .35f; Snap(id); }
        fixedView = null;
    }

    /// The cue from where the player sees it, then close up, lying along the table and across it.
    IEnumerator<float> LookCue()
    {
        StartMode(Mode.Frame); bare = true; sim.Find(1).X = .34; sim.Find(1).Y = .30; sim.Cue.X = -.12; sim.Cue.Y = -.55;
        foreach (var (way, turn) in new[] { ("a", .18f), ("b", 1.45f) })
        {
            angle = turn; lean = .05f; fixedView = null; SetView(); rig.Snap(); yield return .9f; Snap($"cue_{way}_down");
            lean = .55f; SetView(); rig.Snap(); yield return .3f; Snap($"cue_{way}_stand");
            var w = P(sim.Cue); var f = Dir; var r = RightDir; var up = Vector3.Up;
            (string id, Vector3 eye, Vector3 at, float fov)[] shots = {
                ("tip", w - f * .16f + r * .10f + up * .07f, w - f * .075f, 24), ("crown", w - f * .020f + r * .11f + up * .035f, w - f * .078f, 16), ("foot", w - f * 1.85f + r * .16f + up * .22f, w - f * 1.50f + up * .07f, 20), ("shaft", w - f * .52f + r * .05f + up * .20f, w - f * .30f, 26),
                ("side", w - f * .45f + r * .62f + up * .22f, w - f * .45f, 34), ("butt", w - f * 1.75f + r * .30f + up * .40f, w - f * 1.15f + up * .03f, 34),
                ("whole", w - f * .75f + r * 1.5f + up * .75f, w - f * .70f, 46) };
            foreach (var (id, eye, at, fov) in shots) { fixedView = LookFrom(eye, at, fov); rig.Goal = fixedView.Value; rig.Snap(); yield return .35f; Snap($"cue_{way}_{id}"); }
        }
        // Turning slowly: the grain must hold still on the wood from one frame to the next.
        fixedView = null; lean = .05f; angle = .18f; SetView(); rig.Snap(); yield return .6f;
        for (int i = 0; i < 12; i++) { angle += .004f; SetView(); rig.Snap(); if (i > 8) Snap($"cue_turn{i - 9}"); yield return .001f; }
        bare = false;
    }

    /// Normal play settings at full window size: does the adaptive resolution settle at 60?
    IEnumerator<float> Steady()
    {
        steady = true; StartMode(Mode.Frame); lean = .05f; SetView(); yield return 1f; times.Clear();
        for (int i = 0; i < 7; i++) { yield return 3; times.Sort(); GD.Print($"{i * 3 + 3,2} s  {pixels / 1e6:0.00} Mpx  gpu {gpuMean:0.0} ms  {1000 / times.Average():0} fps  interface {hud.DrawMs:0.00} ms  p95 {times[(int)(times.Count * .95)]:0.0} ms"); times.Clear(); }
    }

    /// Plays on through the real game loop, good shots and bad, looking for dead ends.
    IEnumerator<float> Soak()
    {
        var rng = new Random(11); int played = 0, inhand = 0, best = 0, frames = 0;
        StartMode(Mode.Colours); yield return .3f;
        while (testTime < 200 && played < 60)
        {
            if (panel == "over") { frames++; yield return .2f; Command("again"); yield return .2f; continue; }
            if (state == State.InHand) { inhand++; Tap(Key.Space); yield return .2f; if (state != State.Aim) { Expect("ball in hand can be confirmed", false); yield break; } }
            if (state != State.Aim || !CanShoot) { Expect("table is playable", false, $"{state} {frame.Phase} {panel}"); yield break; }
            var o = Aim.Options(sim, frame.IsOn); var w = sim.Cue;
            if (o.Count > 0)
            {
                var b = sim.Find(o[0].Ball); var (mx, my) = Aim.Mouth(o[0].Pocket, b.X, b.Y); double qx = mx - b.X, qy = my - b.Y, d = Math.Sqrt(qx * qx + qy * qy);
                angle = (float)(Math.Atan2(b.X - 2 * R * qx / d - w.X, b.Y - 2 * R * qy / d - w.Y) + (rng.NextDouble() - .5) * .003); power = .36f + .2f * rng.NextSingle();
            }
            else { angle += (rng.NextSingle() - .5f) * .3f; power = .3f + .4f * rng.NextSingle(); }
            spin = rng.NextSingle() * 1.4f - .9f; side = rng.NextSingle() * .4f - .2f; int had = frame.Shots; Shoot(); played++;
            float t = 0; while (state is State.Stroke or State.Rolling) { yield return .1f; if ((t += .1f) > 45) { Expect("shot ends", false); yield break; } }
            if (panel != "over" && frame.Shots != had + 1) { Expect("every stroke is judged once", false, $"{had} > {frame.Shots}"); yield break; }
            best = Math.Max(best, frame.High); yield return .1f;
        }
        Expect("played on without a dead end", true, $"{played} shots, {frames} frames finished, {inhand} in hand, best {best}");
    }

    /// Follows the camera frame by frame through every kind of transition.
    IEnumerator<float> Glide()
    {
        var eye = cam.Position; var look = -cam.Basis.Z; Vector3 vel = Vector3.Zero; float worstV = 0, worstA = 0, worstTurn = 0; string where = ""; int bad = 0;
        IEnumerable<float> Track(string name, float seconds)
        {
            worstV = worstA = worstTurn = 0; float settled = -1; eye = cam.Position; look = -cam.Basis.Z; vel = Vector3.Zero; where = name;
            for (float t = 0; t < seconds; t += 1 / 30f)
            {
                yield return 0;
                var p = cam.Position; var v = (p - eye) * 30; var f = -cam.Basis.Z;
                worstV = Mathf.Max(worstV, v.Length()); if (t > .05f) worstA = Mathf.Max(worstA, (v - vel).Length() * 30); worstTurn = Mathf.Max(worstTurn, look.AngleTo(f) * 30);
                bool inLamp = canopyFade > .9f && Mathf.Abs(p.X) < .68f && Mathf.Abs(p.Z) < 1.64f && p.Y is > 1.30f and < 1.62f;
                if (p.Y < .06f || Mathf.Abs(p.X) > 3.75f || Mathf.Abs(p.Z) > 4.7f && p.Y < 3 || inLamp || !p.IsFinite()) { bad++; GD.Print("  bad position in ", name, " ", p, " lamp ", inLamp); }
                if (settled < 0 && rig.Settled) settled = t; if (!rig.Settled) settled = -1;
                eye = p; vel = v; look = f;
            }
            GD.Print($"{name,-22} peak {worstV:0.0} m/s  accel {worstA:0} m/s2  turn {worstTurn * 57.3f:0} deg/s  settled {(settled < 0 ? "-" : settled.ToString("0.00") + " s")}");
        }
        foreach (var x in Track("title orbit", .5f)) yield return x;
        StartMode(Mode.Frame); foreach (var x in Track("title to table", 2.4f)) yield return x;
        GetDown(); foreach (var x in Track("get down", 1.4f)) yield return x;
        ToggleOverview(); foreach (var x in Track("down to overview", 1.6f)) yield return x;
        AimAt(5); ToggleOverview(); foreach (var x in Track("overview to aim", 1.6f)) yield return x;
        angle += Mathf.Pi; SetView(.22f); foreach (var x in Track("turn 180 by key", 1.6f)) yield return x;
        StartMode(Mode.Frame); yield return 1.5f;
        foreach (float p in new[] { .25f, .55f, .95f })
        {
            lean = .05f; SetView(); yield return 1.2f; power = p; spin = 0; Shoot();
            foreach (var x in Track($"shot at {p * 100:0}%", 2.5f)) yield return x; while (state is State.Rolling or State.Stroke) yield return .05f;
            foreach (var x in Track("to the next shot", 1.8f)) yield return x; if (state == State.InHand) { ConfirmInHand(); yield return 1f; }
        }
        // Look everywhere the controls allow, in every state. The lens must stay in open air.
        int hits = 0, views = 0; var roam = new Random(5);
        foreach (string mode in new[] { "title", "stand", "overview", "place", "inhand" })
        {
            if (mode == "title") state = State.Title; else if (mode == "place") { StartMode(Mode.Angles); TogglePlace(); } else { StartMode(Mode.Frame); if (mode == "overview") ToggleOverview(); if (mode == "inhand") BeginInHand(); }
            for (int i = 0; i < 500; i++)
            {
                titleYaw = orbitYaw = angle = roam.NextSingle() * 6.28f; orbitTilt = Mathf.Lerp(.62f, 1.53f, roam.NextSingle()); orbitZoom = Mathf.Lerp(.55f, 1.25f, roam.NextSingle()); titleLift = roam.NextSingle(); titleZoom = Mathf.Lerp(.55f, 1, roam.NextSingle());
                lean = roam.NextSingle(); opt.Sight = Mathf.Lerp(.7f, 1.7f, roam.NextSingle());
                if (mode == "stand") { sim.Cue.X = (roam.NextDouble() * 2 - 1) * (W - R); sim.Cue.Y = (roam.NextDouble() * 2 - 1) * (H - R); }
                SetView(); Watch(); rig.Snap(); rig.Apply(cam, 0, 0); views++; var e = cam.Position; var free = CameraRig.Free(e.Y);
                bool lampHit = false,   // the canopy fades out above 1.18 m, so it can never be in the way
                     tableHit = e.Y < .05f && Mathf.Abs(e.X) < 1.1f && Mathf.Abs(e.Z) < 2f;
                if (Mathf.Abs(e.X) > free.X + .02f || Mathf.Abs(e.Z) > free.Y + .02f || lampHit || tableHit || e.Y < -.6f) { hits++; if (hits < 4) GD.Print("  blocked ", mode, " ", e); }
            }
        }
        opt.Sight = .95f; Expect("no view ends up inside furniture or walls", hits == 0, $"{hits} of {views}");
        // Every cue-ball position and direction must give a clear, finite view.
        int blocked = 0, seen = 0; var rng = new Random(3); StartMode(Mode.Angles);
        for (int i = 0; i < 400; i++)
        {
            sim.Cue.X = (rng.NextDouble() * 2 - 1) * (W - R); sim.Cue.Y = (rng.NextDouble() * 2 - 1) * (H - R); angle = rng.NextSingle() * 6.28f; lean = .04f; SetView(); rig.Snap(); rig.Apply(cam, 0, 0);
            var w = P(sim.Cue); seen++; var d = (w + Vector3.Up * R * .8f - cam.Position); // the top of the white must clear the cushions
            for (float q = .5f; q < 1; q += .004f) { var at = cam.Position + d * q; if ((Mathf.Abs(at.X) > W || Mathf.Abs(at.Z) > H) && at.Y < .040f) { blocked++; break; } }
            if (!cam.Position.IsFinite()) bad++;
        }
        Expect("the white stays in sight from any position", blocked == 0, $"{blocked} of {seen} hidden"); Expect("camera never leaves the room or hits the lamp", bad == 0, bad.ToString());
    }

    /// Real-time capture of the master bus: a break-off, then a firm pot.
    IEnumerator<float> Hear()
    {
        StartMode(Mode.Frame); yield return .8f;
        var rec = new AudioEffectRecord(); AudioServer.AddBusEffect(0, rec); rec.SetRecordingActive(true); yield return .3f;
        power = .8f; Shoot(); for (int i = 0; i < 45; i++) yield return .1f;
        StartMode(Mode.Colours); var b = sim.Find(2); b.X = .6; b.Y = 1.4955; sim.Cue.X = .2; sim.Cue.Y = 1.0955; angle = Mathf.Pi / 4; power = .45f; Shoot(); for (int i = 0; i < 25; i++) yield return .1f;
        rec.SetRecordingActive(false); rec.GetRecording().SaveToWav(Out + "/mix.wav"); GD.Print("potted ", sim.PottedOrder.Contains(2));
    }

    /// What each rendering feature costs on this machine, same view, one change at a time.
    IEnumerator<float> Cost()
    {
        var port = GetViewport(); var vp = port.GetViewportRid(); RenderingServer.ViewportSetMeasureRenderTime(vp, true);
        var env = GetChildren().OfType<WorldEnvironment>().First().Environment; var lights = GetChildren().OfType<OmniLight3D>().ToList();
        StartMode(Mode.Frame); lean = .05f; SetView(); rig.Snap(); yield return .8f;
        double sum = 0; int n = 0; float s0 = port.Scaling3DScale;
        (string, Action, Action)[] tests = {
            ("all", () => { }, () => { }),
            ("no dof", () => lens.DofBlurAmount = 0, () => lens.DofBlurAmount = .055f),
            ("no glow", () => env.GlowEnabled = false, () => env.GlowEnabled = true),
            ("no smaa", () => port.ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Disabled, () => port.ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Smaa),
            ("msaa 2x", () => port.Msaa3D = Viewport.Msaa.Msaa2X, () => port.Msaa3D = Viewport.Msaa.Msaa4X),
            ("no msaa", () => port.Msaa3D = Viewport.Msaa.Disabled, () => port.Msaa3D = Viewport.Msaa.Msaa4X),
            ("no lights", () => lights.ForEach(l => l.Visible = false), () => lights.ForEach(l => l.Visible = true)),
            ("no room", () => cam.CullMask = 2, () => cam.CullMask = 0xfffff),
            ("half pixels", () => port.Scaling3DScale = s0 * .707f, () => port.Scaling3DScale = s0),
            ("no hud", () => hud.Visible = false, () => hud.Visible = true),
        };
        foreach (var (name, on, off) in tests)
        {
            on(); yield return .35f; sum = 0; n = 0;
            for (int i = 0; i < 12; i++) { sum += RenderingServer.ViewportGetMeasuredRenderTimeGpu(vp); n++; yield return .01f; }
            GD.Print($"{name,-12} {sum / n:0.0} ms"); off();
        }
    }

    /// Drives the game through real input events and checks what each one does.
    IEnumerator<float> PlayThrough()
    {
        yield return .3f;
        Expect("starts on the title", state == State.Title);
        Tap(Key.Key1); yield return 1.4f; var near = sim.Balls.Where(x => x.Id != 0).Select(x => (x, along: (x.X - sim.Cue.X) * System.Math.Sin(angle) + (x.Y - sim.Cue.Y) * System.Math.Cos(angle), off: System.Math.Abs((x.X - sim.Cue.X) * System.Math.Cos(angle) - (x.Y - sim.Cue.Y) * System.Math.Sin(angle)))).Where(q => q.along > 0 && q.off < 2 * R).OrderBy(q => q.along).First().x; Expect("the break-off line reaches the reds", Table.IsRed(near.Id), SnookerFrame.Name(near.Id));
        Expect("1 starts a frame", state == State.Aim && frame.Mode == Mode.Frame && sim.Balls.Count == 22);
        // Two fingers: a hundred points of travel, slowly and in one jerk. Haste never adds turn.
        float a0 = angle; for (int i = 0; i < 20; i++) { Swipe(5, .5f); yield return .03f; }
        yield return .3f; float slow = angle - a0; a0 = angle; Swipe(100, 0); yield return .3f; float quick = angle - a0;
        Expect("two fingers aim finely, a jerk turns no further", slow is > .01f and < .06f && quick > 0 && quick <= slow, $"{slow * 57.3f:0.00} / {quick * 57.3f:0.00} deg");
        lean = .05f; SetView(); yield return 1.2f; a0 = angle; for (int i = 0; i < 20; i++) { Swipe(5, 0); yield return .03f; } yield return .3f; Expect("finer still when down on the shot", angle - a0 < slow * .75f, $"{(angle - a0) * 57.3f:0.00} deg per 100 points");
        lean = .55f; SetView(); yield return .8f; a0 = angle; Sweep(900, 0, 12); yield return .45f; float flick = angle - a0;
        Expect("three-finger sweep turns far", flick is > .6f and < 1.9f, $"{flick * 57.3f:0} deg for 900 px"); Expect("sweep does not change the height", Mathf.Abs(lean - .55f) < .001f);
        a0 = angle; flick = 0;
        yield return .3f; float l0 = lean; for (int i = 0; i < 20; i++) { Swipe(.1f, -14f); yield return .02f; } Expect("vertical swipe gets down, aim untouched", lean < l0 && Mathf.Abs(angle - a0 - flick) < 1e-4, $"{l0:0.00} > {lean:0.00}");
        a0 = angle; Press(Key.Right, true); yield return .9f; Press(Key.Right, false); yield return .1f; Expect("holding an arrow accelerates", angle - a0 > .1f, $"{(angle - a0) * 57.3f:0.0} deg");
        StartMode(Mode.Colours); yield return .2f; Expect("faces the ball on", target == 2);
        StartMode(Mode.LineUp); yield return .6f; int t0 = target; Tap(Key.E); yield return .8f; yield return .2f; Expect("E moves to another red", target != t0 && Table.IsRed(target), $"{t0} > {target}");
        var b = sim.Find(target); var scr = cam.UnprojectPosition(P(b)); Expect("the chosen ball is centred on screen", Mathf.Abs(scr.X - GetViewport().GetVisibleRect().Size.X / 2) < 2, $"{scr.X:0.0}");
        Tap(Key.Tab); yield return 1.2f; Expect("Tab opens the table view", overview);
        foreach (var ball in sim.Balls) { var q = cam.UnprojectPosition(P(ball)); var v = GetViewport().GetVisibleRect(); if (!v.HasPoint(q)) Expect("every ball is visible from above", false, ball.Id.ToString()); }
        int other = sim.Balls.First(x => Table.IsRed(x.Id) && x.Id != target && !x.Potted).Id;
        Click(cam.UnprojectPosition(P(sim.Find(other)))); yield return .2f; Expect("clicking a ball selects it", target == other, $"{target}");
        Click(cam.UnprojectPosition(P(.5, -.3))); yield return .2f; Expect("clicking the cloth marks a position", mark.HasValue && mark.Value.DistanceTo(new Vector2(.5f, -.3f)) < .01f);
        Snap("plan");
        Click(cam.UnprojectPosition(P(sim.Find(other))), true); yield return 1.3f; Expect("double click walks over and gets down", !overview && lean < .25f && target == other);
        Tap(Key.S); Tap(Key.S); Tap(Key.D); yield return .1f; Expect("WASD moves the tip", spin < -.15f && side > .05f); Tap(Key.C); yield return .1f; Expect("C centres it", spin == 0 && side == 0);
        Press(Key.Space, true); yield return .4f; float an = angle; Swipe(30, 0); yield return .1f; Expect("aim is locked while charging", charging && angle == an); Tap(Key.Escape); yield return .1f; Press(Key.Space, false); yield return .1f; Expect("Esc cancels the stroke", state == State.Aim && !charging && frame.Shots == 0);
        Press(Key.Space, true); yield return .7f; Press(Key.Space, false); yield return .3f; Expect("release plays the shot", state is State.Rolling or State.Stroke);
        while (state is State.Rolling or State.Stroke) yield return .1f; yield return .6f; Expect("shot is judged", frame.Shots == 1 && notice != "", notice);
        if (state == State.InHand) { Tap(Key.Space); yield return .2f; }
        int shots = frame.Shots; Tap(Key.R); yield return .4f; Expect("R goes back one shot and marks the frame", frame.Shots == shots - 1 && frame.Tainted && state == State.Aim);
    }

    Vector2 heard; int heardCount;
    /// Real AppKit events through the app's own queue: swipes with inertia, then a three-finger drag.
    IEnumerator<float> Pad()
    {
        StartMode(Mode.Frame); yield return 1.2f; lean = .05f; SetView(); yield return 1.2f; Expect("native trackpad reader is running", Trackpad.Active);
        float turned = 0;
        IEnumerable<float> Swipe2(int step, int count, bool vertical)
        {
            float a0 = angle; int v0 = vertical ? 1 : 0;
            for (int i = 0; i < count; i++) { Trackpad.Synthesize(vertical ? 0 : -step, vertical ? step : 0, i == 0 ? 1 : 2, 0); yield return .016f; }
            Trackpad.Synthesize(0, 0, 4, 0); yield return .04f;
            float v = step * 1.3f; for (int i = 0; i < 60 && v > .5f; i++, v *= .94f) { Trackpad.Synthesize(vertical ? 0 : -(int)v, vertical ? (int)v : 0, 0, i == 0 ? 1 : 2); yield return .016f; }
            Trackpad.Synthesize(0, 0, 0, 3); yield return .25f; turned = (angle - a0) * 57.3f;
        }
        foreach (var t in Swipe2(1, 100, false)) yield return t; float gentle = turned; foreach (var t in Swipe2(10, 20, false)) yield return t; float normal = turned; foreach (var t in Swipe2(45, 12, false)) yield return t; float flick = turned;
        Expect("two fingers stay fine at any speed", gentle is > .6f and < 2f && normal is > .6f and < 3.5f && flick < 6, $"slow 100 pt {gentle:0.00} deg, normal 200 pt {normal:0.00} deg, hard flick 540 pt {flick:0.00} deg (was 57 deg for the 200 pt swipe)");
        float l0 = lean, a1 = angle; foreach (var t in Swipe2(-8, 20, true)) yield return t; Expect("vertical swipe only changes the height", Mathf.Abs(angle - a1) < 1e-5f && Mathf.Abs(lean - l0) > .1f, $"{l0:0.00} > {lean:0.00}");
        foreach (var t in Swipe2(8, 30, true)) yield return t; l0 = lean;
        opt.Fine = .25f; foreach (var t in Swipe2(10, 20, false)) yield return t; Expect("the slider scales it", Mathf.Abs(turned / normal - .25f) < .05f, $"{turned:0.00} deg at 25 %"); opt.Fine = 1;
        Expect("pointer is hidden while aiming", Input.MouseMode == Input.MouseModeEnum.Hidden);
        // Three fingers: the system sends a button press and a drag.
        a1 = angle; Trackpad.SynthesizeMouse(1, 0, 0, 500, 400); yield return .05f; for (int i = 0; i < 20; i++) { Trackpad.SynthesizeMouse(6, 30, 0, 500 + 30 * i, 400); yield return .016f; } Trackpad.SynthesizeMouse(2, 0, 0, 700, 400); yield return .2f; float fast = (angle - a1) * 57.3f;
        Expect("three fingers turn far more", fast > normal * 8, $"600 pt brisk {fast:0} deg, two fingers {normal:0.0}"); Expect("pointer stays hidden afterwards", Input.MouseMode == Input.MouseModeEnum.Hidden);
        ToggleOverview(); yield return .3f; Expect("pointer is back in the table view", Input.MouseMode == Input.MouseModeEnum.Visible); ToggleOverview(); yield return .3f; panel = "menu"; yield return .1f; Expect("and in the menu", Input.MouseMode == Input.MouseModeEnum.Visible); panel = ""; yield return .1f;
        // A swipe that starts over an unseen button must not press it.
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = hud.MenuAt, GlobalPosition = hud.MenuAt }); yield return .05f; Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = hud.MenuAt, GlobalPosition = hud.MenuAt }); yield return .1f;
        Expect("an unseen pointer cannot press buttons", panel == ""); Expect("a tap brings the pointer back", Input.MouseMode == Input.MouseModeEnum.Visible); yield return 2.2f; Expect("and it leaves again by itself", Input.MouseMode == Input.MouseModeEnum.Hidden);
    }

    /// The crowded pack from the bug report, then a hard shot frozen mid-flight.
    IEnumerator<float> LookPack()
    {
        StartMode(Mode.Frame); var rng = new Random(8);
        double[,] at = { { -.02, 1.02 }, { .03, 1.05 }, { .08, 1.03 }, { .05, .99 }, { .10, .985 }, { .00, .965 }, { .065, .93 }, { -.10, 1.06 }, { .16, 1.08 }, { .20, 1.0 }, { .15, .92 }, { .19, .88 }, { -.14, .95 }, { -.26, .88 }, { .02, .86 } };
        int n = 0; foreach (var b in sim.Balls) if (Table.IsRed(b.Id)) { b.X = at[n, 0]; b.Y = at[n, 1]; n++; }
        sim.Find(7).X = -.36; sim.Find(7).Y = .86; sim.Find(6).X = .32; sim.Find(6).Y = 1.16; sim.Cue.X = -.08; sim.Cue.Y = .62; AimAt(sim.Balls.First(b => Abs2(b.X + .14, b.Y - .95)).Id); lean = .35f; bare = true; SetView(); rig.Snap(); yield return .7f; Snap("pack");
        StartMode(Mode.Frame); bare = true; lean = .3f; SetView(); rig.Snap(); yield return .3f; power = .9f; Shoot(); yield return .55f; Snap("fast1"); yield return .25f; Snap("fast2");
    }
    static bool Abs2(double x, double y) => x * x + y * y < 1e-6;

    /// Is a trackpad gesture the same size whatever the window size?
    IEnumerator<float> PanScale()
    {
        StartMode(Mode.Frame); yield return .3f;
        foreach (int wide in new[] { 1000, 1600, 2400 })
        {
            GetWindow().Size = new Vector2I(wide, wide * 5 / 8); yield return .5f; lean = .05f; SetView(); rig.Snap();
            float a0 = angle; panCount = 0; Swipe(1, 0); yield return .1f; float pan1 = angle - a0; GD.Print("events ", panCount); Sweep(200, 0, 4); a0 = angle; yield return .5f;
            GD.Print($"window {wide}: two-finger unit {pan1 * 1000:0.000} mrad (theory {FineGain(false) * 1000:0.000}), drag 200 px {(angle - a0) * 57.3f:0.0} deg");
        }
    }

    /// Scoring, replays, saving, ball in hand, angle practice.
    IEnumerator<float> Flow()
    {
        StartMode(Mode.LineUp); yield return .3f;
        // A staged pot through the whole chain: aim, strike, score, respot, face next.
        foreach (int id in new[] { 1, 7, 8 })
        {
            foreach (var x in sim.Balls) if (x.Id != 0 && x.Id != id && !x.Potted && Mathf.Abs((float)x.X) < .01) { }
            var tb = sim.Find(id); double ang = .62; var (mx, my) = Table.Pockets[5]; tb.Potted = false; tb.X = mx - System.Math.Sin(ang) * .35; tb.Y = my - System.Math.Cos(ang) * .35; sim.Cue.X = mx - System.Math.Sin(ang) * .8; sim.Cue.Y = my - System.Math.Cos(ang) * .8;
            angle = (float)ang; power = .40f; spin = -.3f; lean = .05f; SetView(); int had = frame.Break; yield return .5f; power = .40f; Shoot();
            while (state is State.Rolling or State.Stroke) yield return .1f; yield return .3f;
            Expect($"potting {SnookerFrame.Name(id)} scores", frame.Break == had + Table.Value(id), notice); if (state == State.InHand) { Tap(Key.Space); yield return .2f; }
        }
        Snap("scored"); Expect("colour went back to its spot", !sim.Find(7).Potted && Mathf.Abs((float)(sim.Find(7).Y - Table.BlackY)) < .001f);
        int keep = frame.Break; Tap(Key.V); yield return .5f; Expect("V replays", state == State.Replay); for (int i = 0; i < 60 && !(sim.First != null); i++) yield return .1f; yield return .2f; Snap("replay");
        while (state == State.Replay) yield return .1f; Expect("replay leaves the frame as it was", frame.Break == keep && state == State.Aim);
        Array.Fill(opt.Saved, ""); StartMode(Mode.Angles); yield return .1f; Expect("a saved frame comes back", Resume() && frame.Break == keep && frame.Mode == Mode.LineUp);
        StartMode(Mode.Frame); yield return .1f; StartMode(Mode.Colours); yield return .1f; Expect("practice does not overwrite the full frame", opt.Saved[0] != "" && opt.Saved[1] != "" && opt.Saved[2] != "");
        // A soft foul into nothing with the pack intact is not a snooker.
        StartMode(Mode.Frame); yield return .2f; angle = Mathf.Pi; power = .12f; Shoot(); while (state is State.Rolling or State.Stroke) yield return .1f; Expect("no false free ball behind an open pack", verdict.Foul && !verdict.FreeBall && !frame.FreeBall, notice);
        // Leaving while the balls run comes back to the same shot, off the record.
        yield return .3f; power = .5f; Shoot(); yield return .5f; Command("title"); yield return .2f; Resume(); Expect("leaving mid-shot is a marked retry", frame.Tainted && state == State.Aim);
        // Leaving a replay by the menu must not leave slow motion behind.
        power = .3f; Shoot(); while (state is State.Rolling or State.Stroke) yield return .1f; yield return .2f; if (state == State.InHand) ConfirmInHand(); Replay(); yield return .8f; StartMode(Mode.Colours); Expect("no slow motion after leaving a replay", replayRate == 1);
        // Right button released over the menu.
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = true, Position = new Vector2(500, 300) }); yield return .05f; panel = "menu"; Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = false, Position = new Vector2(500, 300) }); yield return .05f; panel = ""; Expect("drag ends with the button", drag == "");
        panel = "over"; Tap(Key.M); yield return .05f; Expect("M cannot dismiss the final score", panel == "over"); panel = "";
        string saved = opt.Saved[0];
        StartMode(Mode.Frame); yield return .2f; sim.Cue.X = .5; sim.Cue.Y = -1.5; angle = Mathf.Atan2(.389f, -.2845f); power = .35f; Shoot(); while (state is State.Rolling or State.Stroke) yield return .1f; yield return .8f;
        Expect("in-off gives ball in hand", state == State.InHand && verdict.InHand, notice); Snap("inhand");
        int owed = frame.Penalty; Command("title"); yield return .2f; Expect("ball in hand survives leaving", Resume() && state == State.InHand && frame.Penalty == owed); yield return 1.2f; orbitYaw = 0; float y0 = rig.Cur.Yaw; for (int i = 0; i < 12; i++) { Swipe(16f, 0); yield return .02f; } yield return .3f; for (int i = 0; i < 4; i++) { Swipe(0, 12f); yield return .02f; } yield return .6f; Expect("the D view stays where it was turned", Mathf.Abs(rig.Cur.Yaw - y0) > .1f, $"{(rig.Cur.Yaw - y0) * 57.3f:0} deg");
        Click(cam.UnprojectPosition(P(.1, -1.2))); yield return .2f; Expect("white can be placed in the D", Mathf.Abs((float)sim.Cue.X - .1f) < .01f && Mathf.Abs((float)sim.Cue.Y + 1.2f) < .01f, $"{sim.Cue.X:0.00},{sim.Cue.Y:0.00}");
        Tap(Key.Space); yield return .1f; Expect("space confirms", state == State.Aim);
        for (int i = 0; i < 60; i++) { StartMode(Mode.Angles); var o = Aim.Options(sim, x => true); if (!o.Any(x => x.Pocket == anglePocket)) { Expect("every angle problem is on", false); break; } }
        Expect("60 random angle problems all pottable", true);
        // Miss on purpose: the table waits, and the same shot can be set up again as often as wanted.
        double rx = sim.Find(1).X, ry = sim.Find(1).Y, cx = sim.Cue.X, cy = sim.Cue.Y; int pocketWas = anglePocket;
        for (int go = 1; go <= 2; go++)
        {
            angle += .16f; power = .3f; Shoot(); while (!angleDone) yield return .1f; yield return 1.6f; if (go == 1) Snap("again");
            Expect("a missed angle waits for a choice", angleDone && !angleWon && sim.Balls.Count == 2); Tap(Key.Space); yield return .2f;
            Expect("same shot is set up again", !angleDone && state == State.Aim && sim.Find(1).X == rx && sim.Find(1).Y == ry && sim.Cue.X == cx && sim.Cue.Y == cy && anglePocket == pocketWas, $"try {angleTurn}");
        }
        angle += .16f; power = .3f; Shoot(); while (!angleDone) yield return .1f; yield return .2f; Tap(Key.N); yield return .2f; Expect("or move on to another", !angleDone && sim.Find(1).X != rx && angleTurn == 1);
        var one = new Settings { Path = "user://probe.cfg", Sight = 1.3f, After = 2, Saved = new[] { saved, "", "x" }, Recent = new() { 12, 51 } }; one.Best[0] = 88; one.Save(); var two = new Settings { Path = one.Path }; two.Load();
        Expect("settings survive a restart", two.Sight == 1.3f && two.After == 2 && two.Saved[0] == saved && two.Saved[2] == "x" && two.Unfinished == 0 && two.Best[0] == 88 && two.Recent.Count == 2); DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(one.Path));
        Tap(Key.Escape); yield return .2f; Expect("Esc opens the menu", panel == "menu"); Tap(Key.Escape); yield return .2f; Expect("and closes it", panel == "");
    }
}
