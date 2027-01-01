using Godot;
using Baize;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using static System.Math;
using V2 = Godot.Vector2;

public enum State { Title, Aim, Stroke, Rolling, InHand, Place, Replay }

/// Game flow: what state the table is in, and what each stroke leads to.
public partial class Main : Node3D
{
    public const float R = (float)Table.R, W = (float)Table.W, H = (float)Table.H;

    public Simulation sim = new();
    public readonly SnookerFrame frame = new();
    public readonly Settings opt = new();
    Hud hud;
    Soundscape sound;

    public State state = State.Title;
    public bool overview, bare, paused;
    public string panel = "";

    // Aim
    public float angle, spin, side, power, lastPower = .34f;
    public bool charging;
    float held;
    public int target = -1;             // ball the player has singled out
    public V2? mark;                    // where the player wants the white to finish

    // Stroke
    float swing, strokeTime, strokeFrom, strokeGap, currentGap = .06f, elapsed, rest, stillFor;
    public float swingLift;
    double accum;
    Vector3 anchor;
    float shotAngle;
    bool struck;

    public ShotReport report;
    public float reportAge = 99;
    public Verdict verdict;
    public string notice = "";
    public float noticeAge = 99;
    public float scoreFlash;
    public int shownBreak;

    // Retry, replay
    record Spot(int Id, double X, double Y, bool Gone, Basis Turn);
    sealed record Shot(Spot[] Layout, float Angle, float Spin, float Side, float Power, string Frame);
    Shot before, after;
    float replayRate = 1;
    readonly List<Vector3> trail = new();
    public IReadOnlyList<Vector3> Trail => trail;

    // Angle practice
    public int angleTries, angleHits, anglePocket = -1;
    readonly Queue<(bool potted, double mm)> angleLog = new();
    public IEnumerable<(bool potted, double mm)> AngleLog => angleLog;
    public bool angleDone, angleWon;    // shot played, waiting for: again or next
    public int angleTurn = 1;
    readonly Random dice = new();

    bool closing, test;

    public override void _Ready()
    {
        test = !string.IsNullOrEmpty(OS.GetEnvironment("BAIZE_PROBE"));
        opt.Disabled = test;
        opt.Load();
        var area = DisplayServer.ScreenGetUsableRect(GetWindow().CurrentScreen);
        int wide = Min((int)(area.Size.X * .92), (int)(area.Size.Y * .92 * 1.6));
        if (test && OS.GetEnvironment("BAIZE_PROBE") is not ("native" or "cost" or "steady" or "aa")) wide = OS.GetEnvironment("BAIZE_PROBE") is "play" or "flow" or "camera" or "soak" ? 1000 : 1920;
        if (wide > 1000) { GetWindow().Size = new Vector2I(wide, wide * 5 / 8); GetWindow().MoveToCenter(); }
        GetWindow().MinSize = new Vector2I(960, 600);
        GetWindow().SizeChanged += Resolution;
        Resolution();
        GetTree().AutoAcceptQuit = false;
        Trackpad.Start();
        BuildStage();
        sound = new Soundscape { Volume = opt.Volume };
        AddChild(sound);
        var layer = new CanvasLayer();
        AddChild(layer);
        hud = new Hud { Game = this };
        layer.AddChild(hud);
        hud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        SnookerFrame.Rack(Mode.Frame, sim);
        ShowBalls(true);
        state = State.Title;
        Watch(); rig.Snap();
    }

    void Resolution()
    {
        // Full detail for the interface, a capped pixel count for the 3D scene.
        var size = GetWindow().Size;
        var port = GetViewport();
        port.Scaling3DScale = Mathf.Clamp(Mathf.Sqrt(pixels / (size.X * (float)size.Y)), .45f, 1f);
        // Temporal reconstruction gathers detail over several frames. It is what resolves the thin
        // brass lines and stitching that no single frame has enough pixels for.
        port.Scaling3DMode = Viewport.Scaling3DModeEnum.MetalfxTemporal;
        port.Msaa3D = Viewport.Msaa.Disabled; port.ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Disabled;
        RenderingServer.ViewportSetMeasureRenderTime(port.GetViewportRid(), true);
    }
    float pixels = 2500000, gpuMean = 11, sinceTrim; bool steady;

    /// Hold 60 fps when the laptop warms up. Resolution only changes while nothing is moving.
    void TrimResolution(float dt)
    {
        gpuMean = Mathf.Lerp(gpuMean, (float)RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid()), Mathf.Min(1, dt * .8f));
        sinceTrim += dt;
        if (sinceTrim < 4 || charging || state is not (State.Aim or State.Title) || !rig.Settled && state == State.Aim) return;
        float next = gpuMean > 13.8f ? pixels * .85f : gpuMean < 9f ? pixels * 1.12f : pixels;
        next = Mathf.Clamp(next, 1300000, 2900000);
        if (Mathf.Abs(next - pixels) < 50000) return;
        pixels = next; sinceTrim = 0; Resolution();
    }

    public async void CloseGame(int code = 0)
    {
        if (closing) return;
        closing = true;
        if (!test) { Store(); opt.Save(); }
        sound.Shutdown();
        await ToSignal(GetTree().CreateTimer(.15), SceneTreeTimer.SignalName.Timeout);
        GetTree().Quit(code);
    }

    // ---- Starting and restoring ---------------------------------------------------------

    void ResetTable()
    {
        charging = struck = paused = false; overview = false; panel = "";
        swing = elapsed = rest = stillFor = 0; accum = 0; target = -1; report = null; verdict = null;
        reportAge = 99; trail.Clear(); drag = ""; picked = -1; angleDone = false; replayRate = 1;
        sim = new Simulation();
        sound?.Silence();
    }

    public void StartMode(Mode mode)
    {
        Store();
        if (mode != Mode.Angles) RecordAbandoned(opt.Saved[(int)mode]);
        ResetTable();
        before = after = null; mark = null; shownBreak = 0;
        frame.Start(mode, sim);
        angleTries = angleHits = 0; angleLog.Clear();
        spin = side = 0; lean = .55f;
        ShowBalls(true);
        if (mode == Mode.Angles) { NewAngle(); return; }
        angle = mode == Mode.Frame ? BreakOffAngle() : angle;
        if (mode != Mode.Frame) FaceBest();
        state = State.Aim;
        Say(mode switch
        {
            Mode.Frame => "Break off  ·  P moves the white inside the D",
            Mode.LineUp => "Line-up  ·  red, colour, red, colour",
            _ => "Colours  ·  yellow through to black, in order"
        });
        SetView(.62f);
        Store();
    }

    /// Thin contact on the end red, the usual safe break.
    float BreakOffAngle()
    {
        var w = sim.Cue;
        // The two corner reds of the back row. Take the one the white can actually reach.
        var ends = sim.Balls.Where(b => Table.IsRed(b.Id)).OrderByDescending(b => Abs(b.X) + b.Y).Take(2).OrderBy(b => Abs(b.X - w.X));
        var red = ends.OrderByDescending(b => Aim.Clear(sim, w.X, w.Y, b.X, b.Y, 0, b.Id)).First();
        return (float)Atan2(red.X - w.X, red.Y - w.Y);
    }

    public void NewAngle()
    {
        // A random cut that is genuinely on: 12 to 62 degrees, sensible distances, open path.
        for (int tries = 0; tries < 400; tries++)
        {
            var s = new Simulation();
            s.Add(0, 0, 0);
            double ox = (dice.NextDouble() * 2 - 1) * (W - .16), oy = (dice.NextDouble() * 2 - 1) * (H - .25);
            s.Add(1, ox, oy);
            int p = dice.Next(6);
            var (mx, my) = Aim.Mouth(p, ox, oy);
            double qx = mx - ox, qy = my - oy, qd = Sqrt(qx * qx + qy * qy);
            if (qd < .3 || qd > 1.7) continue;
            qx /= qd; qy /= qd;
            if (Table.Pockets[p].Y == 0 && Abs(qx) < .76) continue;
            double cut = (12 + 50 * dice.NextDouble()) * PI / 180 * (dice.Next(2) * 2 - 1), run = .45 + 1.1 * dice.NextDouble();
            double dx = qx * Cos(cut) - qy * Sin(cut), dy = qx * Sin(cut) + qy * Cos(cut);
            double cx = ox - 2 * R * qx - dx * run, cy = oy - 2 * R * qy - dy * run;
            if (Abs(cx) > W - .07 || Abs(cy) > H - .07) continue;
            s.Cue.X = cx; s.Cue.Y = cy;
            if (!Aim.Clear(s, cx, cy, ox, oy, 0, 1)) continue;
            ResetTable();
            sim = s; anglePocket = p; before = null; mark = null; angleTurn = 1;
            ShowBalls(true);
            frame.Phase = Phase.Red;
            spin = side = 0; target = 1;
            angle = (float)Atan2(ox - cx, oy - cy);
            state = State.Aim; SetView();
            return;
        }
    }

    string PackFrame() => JsonSerializer.Serialize(new object[] { (int)frame.Mode, (int)frame.Phase, frame.Next, frame.FreeBall, frame.Tainted, frame.Break, frame.High, frame.Score, frame.Penalty, frame.Visits, frame.Shots, frame.Pots, frame.Fouls, frame.BreakBalls.ToArray(), frame.Record });
    void UnpackFrame(string text)
    {
        var a = JsonDocument.Parse(text).RootElement;
        int I(int i) => a[i].GetInt32();
        frame.Mode = (Mode)I(0); frame.Phase = (Phase)I(1); frame.Next = I(2); frame.FreeBall = a[3].GetBoolean(); frame.Tainted = a[4].GetBoolean();
        frame.Break = I(5); frame.High = I(6); frame.Score = I(7); frame.Penalty = I(8); frame.Visits = I(9); frame.Shots = I(10); frame.Pots = I(11); frame.Fouls = I(12);
        frame.BreakBalls = a[13].EnumerateArray().Select(x => x.GetInt32()).ToList();
        frame.Record = a[14].GetBoolean();
    }

    Shot Capture() => new(sim.Balls.Select(b => new Spot(b.Id, b.X, b.Y, b.Potted, orbs[b.Id].Basis)).ToArray(), angle, spin, side, lastPower, PackFrame());

    void Restore(Shot s)
    {
        ResetTable();
        foreach (var p in s.Layout)
        {
            sim.Add(p.Id, p.X, p.Y).Potted = p.Gone;
            orbs[p.Id].Basis = p.Turn;
        }
        angle = s.Angle; spin = s.Spin; side = s.Side; lastPower = s.Power;
        UnpackFrame(s.Frame); shownBreak = frame.Break;
        ShowBalls(false);
    }

    /// Keep the unfinished frame so it can be picked up next time.
    void Store()
    {
        if (frame.Mode == Mode.Angles || state is State.Title or State.Replay || sim.Balls.Count < 7) return;
        ref string slot = ref opt.Saved[(int)frame.Mode];
        if (frame.Phase == Phase.Over) slot = "";
        // Walking away with the balls running counts as taking the shot back.
        else if (state is State.Stroke or State.Rolling) slot = before == null ? "" : Pack(before, true, false);
        else slot = Pack(Capture(), false, state == State.InHand);
    }
    static string Pack(Shot s, bool undone, bool inHand) => JsonSerializer.Serialize(new { b = s.Layout.Select(p => new double[] { p.Id, p.X, p.Y, p.Gone || inHand && p.Id == 0 ? 1 : 0 }), a = s.Angle, f = s.Frame, u = undone });

    /// A new frame replaces an unfinished one: its open break still belongs in the history.
    void RecordAbandoned(string saved)
    {
        if (saved == "") return;
        try
        {
            var f = JsonDocument.Parse(JsonDocument.Parse(saved).RootElement.GetProperty("f").GetString()).RootElement;
            if (!f[4].GetBoolean()) opt.Record(f[5].GetInt32());
        }
        catch (Exception e) { GD.Print("Old frame unreadable: ", e.Message); }
    }

    public bool Resume()
    {
        int slot = opt.Unfinished;
        if (slot < 0) return false;
        try
        {
            var root = JsonDocument.Parse(opt.Saved[slot]).RootElement;
            var spots = root.GetProperty("b").EnumerateArray().Select(e => new Spot(e[0].GetInt32(), e[1].GetDouble(), e[2].GetDouble(), e[3].GetDouble() > 0, RandomTurn())).ToArray();
            Restore(new Shot(spots, root.GetProperty("a").GetSingle(), 0, 0, .34f, root.GetProperty("f").GetString()));
            if (root.GetProperty("u").GetBoolean()) frame.Tainted = true;
        }
        catch (Exception e) { GD.Print("Saved frame unreadable: ", e.Message); opt.Saved[slot] = ""; return false; }
        before = after = null; lean = .55f; mark = null;
        if (sim.Cue.Potted) BeginInHand(); else { state = State.Aim; SetView(.62f); }
        Say($"Frame resumed  ·  high break {frame.High}");
        return true;
    }

    public void Retry()
    {
        if (state is State.Stroke or State.Replay || charging) return;
        if (before == null) { Say("No shot to take back yet"); return; }
        var s = before;
        Restore(s);
        // A replayed stroke is practice: the break no longer counts as a record.
        if (frame.Mode != Mode.Angles && !frame.Tainted) { frame.Tainted = true; Say("Shot taken back  ·  breaks in this frame no longer count as records"); }
        else if (frame.Mode == Mode.Angles) { angleTurn++; Say($"Same shot again  ·  try {angleTurn}"); }
        else Say("Shot taken back");
        before = null; lean = frame.Mode == Mode.Angles ? Mathf.Min(lean, .55f) : opt.Lean; state = State.Aim; SetView();
    }

    // ---- Shooting -----------------------------------------------------------------------

    public bool CanTakeBack => before != null && frame.Shots > 0;
    public bool CanShoot => state == State.Aim && panel == "" && !sim.Cue.Potted && frame.Phase != Phase.Over;

    void Charge(bool down)
    {
        if (down)
        {
            if (!CanShoot || charging) return;
            if (overview) { ToggleOverview(); return; }
            charging = true; cursorAwake = 0; held = 0; power = 0; drag = ""; noticeAge = Max(noticeAge, 2.2f); opt.Seen = true;
            if (lean < .34f) opt.Lean = lean;
        }
        else if (charging)
        {
            charging = false;
            if (held < .09f) { Say("Hold Space to draw the cue back, let go to play"); return; }
            Shoot();
        }
    }
    void Cancel(string why) { if (!charging) return; charging = false; power = 0; Say(why); }

    /// Power maps to cue speed. Gentle at first so soft positional shots have room.
    public static float CueSpeed(float p) => .32f + 7.1f * Mathf.Pow(p, 1.72f);
    public float ChargeGap => .035f + .215f * Mathf.Pow(power, .8f);

    void Shoot()
    {
        if (state != State.Aim && state != State.Replay) return;
        lastPower = power;
        if (state != State.Replay) { before = Capture(); opt.Shots++; trail.Clear(); state = State.Stroke; }
        anchor = P(sim.Cue); shotAngle = angle;
        swingLift = MinLift(anchor, Dir);
        strokeFrom = strokeGap = Max(currentGap, .03f);
        strokeTime = Mathf.Lerp(.17f, .072f, Mathf.Sqrt(power));
        swing = 0; struck = false; elapsed = rest = stillFor = 0; accum = 0; report = null; verdict = null; kick = 0;
        sound.Swish(power, anchor);
        SetView();
    }

    void StrokeUpdate(float dt)
    {
        swing += dt;
        if (!struck)
        {
            float u = Clamp(swing / strokeTime, 0, 1);
            strokeGap = strokeFrom * (1 - u * u * (1.6f - .6f * u));
            if (u < 1) return;
            struck = true;
            dt = swing - strokeTime;
            double speed = Simulation.BallSpeed(CueSpeed(power), spin, side);
            sim.Strike(Sin(angle), Cos(angle), speed, spin, side, swingLift);
            Impacts();
            kick = power;
            if (state == State.Stroke) state = State.Rolling;
        }
        float after = swing - strokeTime, reach = Mathf.Min(.19f, .03f + .17f * power);
        strokeGap = -reach * (1 - Mathf.Exp(-after * 16));
        accum += dt * replayRate;
        while (accum >= Simulation.Tick)
        {
            sim.Step(Simulation.Tick); SpinBalls((float)Simulation.Tick); Impacts();
            accum -= Simulation.Tick; elapsed += (float)Simulation.Tick;
            var w = sim.Cue;
            if (state == State.Rolling && w.Live && (trail.Count == 0 || trail[^1].DistanceTo(P(w)) > .016f)) trail.Add(P(w));
        }
        if (!sim.Moving)
        {
            stillFor += dt;
            if (stillFor > (state == State.Replay ? .7f : .38f)) Finish();
        }
    }

    void Finish()
    {
        accum = 0; struck = false;
        if (state == State.Replay) { EndReplay(); return; }
        after = Capture();
        float startX = before.Layout[0] is var s0 ? (float)s0.X : 0, startY = (float)s0.Y;
        int hit = sim.First?.Id ?? -1;
        var struckBall = hit > 0 ? sim.Find(hit) : null;
        bool went = struckBall is { Potted: true };
        report = Aim.Report(sim.First, startX, startY, went, went ? struckBall.Pocket : -1);
        reportAge = 0;
        float miss = mark.HasValue && !sim.Cue.Potted ? mark.Value.DistanceTo(new V2((float)sim.Cue.X, (float)sim.Cue.Y)) : -1;

        if (frame.Mode == Mode.Angles) { FinishAngle(went && !sim.Cue.Potted); return; }

        int slot = (int)frame.Mode, ended = frame.Break;
        bool clean = !frame.Tainted;
        bool touching = before.Layout.Any(b => b.Id != 0 && !b.Gone && frame.IsOn(b.Id) && Sqrt(Pow(b.X - startX, 2) + Pow(b.Y - startY, 2)) < 2 * R + .0006);
        verdict = frame.Judge(sim, opt.Best[slot], touching);
        if (verdict.Points > 0) { opt.Pots++; scoreFlash = 1; }
        if (verdict.NewBest) opt.Best[slot] = verdict.BreakScore;
        foreach (int id in verdict.Respots) { orbs[id].Basis = RandomTurn(); drop[id] = 1; }
        if (verdict.BreakEnded || verdict.FrameOver)
        {
            int total = verdict.FrameOver ? verdict.BreakScore : ended;
            if (clean) opt.Record(total);
            if (verdict.FrameOver) opt.Frames++;
        }
        string text = verdict.Text;
        if (verdict.BreakEnded && !verdict.FrameOver && ended > 0) text += $"  ·  break of {ended}";
        if (verdict.FreeBall) text += "  ·  free ball";
        if (miss >= 0) text += $"  ·  {miss * 100:0} cm from your mark";
        Say(text);
        if (miss >= 0) mark = null;
        spin = side = 0; target = -1;

        if (verdict.FrameOver) { state = State.Aim; panel = "over"; TableView(); SetView(.42f); Store(); opt.Save(); return; }
        if (sim.Cue.Potted) { BeginInHand(); Store(); opt.Save(); return; }
        state = State.Aim;
        FaceBest();
        lean = opt.After == 1 ? opt.Lean : .55f;
        if (opt.After == 2 && !overview) TableView(); else if (opt.After != 2) overview = false;
        SetView(.42f);
        Store(); opt.Save();
    }

    void FinishAngle(bool potted)
    {
        angleTries++; if (potted) { angleHits++; opt.Pots++; scoreFlash = 1; }
        angleLog.Enqueue((potted, report?.OffMm ?? 30)); while (angleLog.Count > 20) angleLog.Dequeue();
        frame.Phase = Phase.Red;
        string how = report == null ? "" : report.WrongSide ? "  ·  wrong side of the ball" : report.OffMm < (potted ? 1 : .25) ? "  ·  perfect contact" : $"  ·  {report.OffMm:0.0} mm too {(report.Thick ? "thick" : "thin")}";
        Say((potted ? "Potted" : sim.Cue.Potted ? "In-off" : "Missed") + how);
        // Everything stays where it finished until the player chooses: again, or the next one.
        angleDone = true; angleWon = potted; state = State.Rolling;
    }

    // Turn towards a ball worth playing. Aims full at its centre: finding the angle is the player's job.
    void FaceBest()
    {
        var w = sim.Cue;
        if (w.Potted) return;
        var options = Aim.Options(sim, frame.IsOn);
        Ball ball = options.Count > 0 ? sim.Find(options[0].Ball)
            : sim.Balls.Where(b => !b.Potted && frame.IsOn(b.Id)).OrderBy(b => Pow(b.X - w.X, 2) + Pow(b.Y - w.Y, 2)).FirstOrDefault();
        if (ball != null) AimAt(ball.Id);
    }

    public void AimAt(int id)
    {
        var b = sim.Find(id); var w = sim.Cue;
        if (b == null || b.Potted || w.Potted) return;
        target = id;
        angle = (float)Atan2(b.X - w.X, b.Y - w.Y);
    }

    /// Step to the next ball on, left (-1) or right (+1) of the current line.
    void CycleTarget(int dir)
    {
        if (state != State.Aim || charging) return;
        var w = sim.Cue;
        Ball best = null; float gap = 99;
        foreach (var b in sim.Balls)
        {
            if (b.Potted || b.Id == 0 || !frame.IsOn(b.Id)) continue;
            float d = Mathf.PosMod(dir * ((float)Atan2(b.X - w.X, b.Y - w.Y) - angle), Mathf.Tau);
            if (d < .004f || b.Id == target && d < .3f) continue;
            if (d < gap) { gap = d; best = b; }
        }
        if (best == null) return;
        AimAt(best.Id); sound.Ui("tick"); SetView(.22f);
    }

    // ---- Ball in hand and free placement -----------------------------------------------

    void BeginInHand()
    {
        var w = sim.Cue;
        w.Potted = false; w.Z = w.VX = w.VY = w.VZ = w.WX = w.WY = w.WZ = 0; w.Pocket = -1;
        if (!InD(w.X, w.Y) || !FreeAt(w.X, w.Y, 0))
        {
            (w.X, w.Y) = (-.15, -1.19);
            for (int i = 0; i < 400 && !FreeAt(w.X, w.Y, 0); i++) { double t = dice.NextDouble() * PI, q = Sqrt(dice.NextDouble()) * .285; w.X = q * Cos(t); w.Y = Table.Baulk - q * Sin(t); }
        }
        orbs[0].Basis = RandomTurn(); drop[0] = 1;
        state = State.InHand; overview = false; orbitYaw = 0; orbitTilt = 1.13f; orbitZoom = 1; SetView();
    }
    static bool InD(double x, double y) => y <= Table.Baulk + 1e-9 && x * x + Pow(y - Table.Baulk, 2) <= Table.DRadius * Table.DRadius + 1e-9;
    bool FreeAt(double x, double y, int id) => sim.Balls.All(b => b.Potted || b.Id == id || Pow(b.X - x, 2) + Pow(b.Y - y, 2) > Pow(2 * R + .0004, 2));

    void MoveWhite(V2 bed)
    {
        double x = bed.X, y = Min(bed.Y, Table.Baulk), d = Sqrt(x * x + Pow(y - Table.Baulk, 2));
        if (d > Table.DRadius) { x *= Table.DRadius / d; y = Table.Baulk + (y - Table.Baulk) * Table.DRadius / d; }
        if (FreeAt(x, y, 0)) { sim.Cue.X = x; sim.Cue.Y = y; }
    }
    void ConfirmInHand()
    {
        state = State.Aim; lean = .55f; drag = ""; picked = -1;
        if (frame.Mode == Mode.Frame && frame.Shots == 0) angle = BreakOffAngle(); else FaceBest();
        sound.Ui("tick"); SetView(); Store();
    }

    void TogglePlace()
    {
        if (state == State.Place) { state = State.Aim; anglePocket = -1; before = null; target = -1; drag = ""; angle = Mathf.IsFinite(angle) ? angle : 0; SetView(); return; }
        if (state != State.Aim || charging) return;
        if (frame.Mode != Mode.Angles && frame.Shots == 0 && frame.Mode == Mode.Frame) { BeginInHand(); return; }
        if (frame.Mode != Mode.Angles) { Say("Balls stay put during a frame  ·  place them freely in Angles"); return; }
        TableView(); overview = false; state = State.Place; SetView();
    }

    void DragBall(V2 bed)
    {
        double x = Clamp(bed.X, -W + R, W - R), y = Clamp(bed.Y, -H + R, H - R);
        if (Abs(x) > W - .05 && (Abs(y) > H - .09 || Abs(y) < .06) || Abs(y) > H - .05 && Abs(x) > W - .09) return;
        if (!FreeAt(x, y, picked)) return;
        var b = sim.Find(picked); b.X = x; b.Y = y;
    }

    // ---- Replay -------------------------------------------------------------------------

    public void Replay()
    {
        if (before == null || after == null || state is not (State.Aim or State.Rolling) || charging || sim.Moving) return;
        resume = Capture(); resumeBefore = before; resumeAfter = after; resumeState = state; resumeReport = report; resumePocket = anglePocket;
        int pocket = report?.Pocket ?? -1;
        var shot = before;
        Restore(shot);
        before = resumeBefore; after = resumeAfter; replayPocket = pocket; replayBall = resumeReport?.Ball ?? -1;
        state = State.Replay; noticeAge = 99; power = shot.Power; currentGap = ChargeGap; replayRate = 1;
        Shoot(); rig.Snap();
    }
    Shot resume, resumeBefore, resumeAfter; State resumeState; ShotReport resumeReport; int resumePocket;
    public int replayPocket = -1, replayBall = -1;

    void EndReplay()
    {
        var back = resume;
        Restore(back);
        before = resumeBefore; after = resumeAfter; report = resumeReport; reportAge = 0; anglePocket = resumePocket;
        replayRate = 1; state = resumeState; lean = state == State.Aim ? .55f : lean; power = 0;
        SetView(); rig.Snap();
    }

    // ---- Frame loop ---------------------------------------------------------------------

    public override void _Process(double delta)
    {
        if (closing) return;
        float dt = (float)Min(.05, delta);
        noticeAge += dt; if (panel == "") reportAge += dt; scoreFlash = Max(0, scoreFlash - dt * .8f);
        time += dt;
        PanUpdate(dt); DragUpdate(dt); CursorUpdate(dt);
        HoldKeys(dt);
        if (charging) { held += dt; power = Min(1, Max(0, held - .05f) / 1.55f); }
        if (state is State.Stroke or State.Rolling or State.Replay && !paused && panel == "" && !(state == State.Rolling && !sim.Moving && struck == false)) StrokeUpdate(dt);
        if (shownBreak != frame.Break) { scoreTick -= dt; if (scoreTick <= 0) { shownBreak += Sign(frame.Break - shownBreak); scoreTick = .05f; } if (frame.Break == 0) shownBreak = 0; }
        View(dt);
        if (!test || steady) TrimResolution(dt);
        sound.Volume = opt.Volume;
        sound.Drawing(charging, power, P(sim.Cue) - Dir * .25f);
        sound.Frame(dt, sim.Balls, state is State.Rolling or State.Replay && panel == "", ears, state == State.Replay ? replayRate : 1);
        hud.QueueRedraw();
        if (test) Probe(dt);
    }
    float scoreTick;
    public float time;

    void Impacts()
    {
        foreach (var e in sim.Events)
        {
            sound.Contact(e, Mathf.Sqrt(spin * spin + side * side));
            if (e.Kind == "ball" && e.Speed > 2.4) kick = Max(kick, .25f);
        }
        sim.Events.Clear();
    }

    public void Say(string text) { notice = text; noticeAge = 0; }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest && hud != null) CloseGame();
        if (what == NotificationApplicationFocusOut || what == NotificationWMWindowFocusOut) { drag = ""; if (charging) Cancel("Shot cancelled"); }
    }
}
