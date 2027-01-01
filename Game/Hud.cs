using Baize;
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using V = Godot.Vector2;
using static System.Math;

/// Everything drawn over the table. Immediate mode: each frame lays out, animates and
/// registers its own hit areas. Menus are in HudMenu.cs, ornaments and icons in HudIcons.cs.
public partial class Hud : Control
{
    /// All interface type and marks are drawn at this share of their former size.
    public const float Shrink = .75f;

    public Main Game;
    readonly List<(Rect2 box, string id)> areas = new();
    readonly Dictionary<string, float> hover = new(), slide = new();
    // Futura and Didot: the lettering of a 1930s club.
    readonly SystemFont text = new() { FontNames = new[] { "Futura", "Avenir Next" }, FontWeight = 500, SubpixelPositioning = TextServer.SubpixelPositioning.Auto };
    readonly SystemFont strong = new() { FontNames = new[] { "Futura", "Avenir Next" }, FontWeight = 700 };
    readonly SystemFont display = new() { FontNames = new[] { "Didot", "Bodoni 72" }, FontWeight = 400 };

    static readonly Color Ivory = Main.C("f1e8d2"), Mute = Main.C("bdb49d"), Faint = Main.C("958d78"), Brass = Main.C("d9b36a"), Dim = Main.C("8a6c39"), Ink = Main.C("1c1409"),
        Slate = Main.C("0b1010e6"), Good = Main.C("93cf9c"), Warn = Main.C("e39a78"), None = new(0, 0, 0, 0);

    ShaderMaterial film;
    Texture2D walnut, walnutSmall, plate;
    float w, h, dt, panelT, hudT, cardT, powerT, spinT, choiceT, stanceT, menuT;
    string shownPanel = "";
    public V MenuAt; V dot; float dotR = 18; float touched;
    string slider = ""; Rect2 sliderBox;
    public int Tab;

    public override void _Ready()
    {
        GetWindow().ContentScaleFactor = Shrink;
        walnut = GD.Load<Texture2D>("res://Ui/Panel.png"); walnutSmall = GD.Load<Texture2D>("res://Ui/PanelSmall.png"); plate = GD.Load<Texture2D>("res://Ui/Brass.png");
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        film = new ShaderMaterial { Shader = GD.Load<Shader>("res://Vignette.gdshader") };
        var veil = new ColorRect { Material = film, MouseFilter = MouseFilterEnum.Ignore, ShowBehindParent = true };
        AddChild(veil); veil.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public string Hit(V at)
    {
        for (int i = areas.Count - 1; i >= 0; i--) if (areas[i].box.HasPoint(at)) return areas[i].id;
        return "";
    }
    public void SpinTouched() => touched = 1.2f;
    public void SpinFrom(V at, out float x, out float y) { x = (at.X - dot.X) / (dotR * .84f); y = (dot.Y - at.Y) / (dotR * .84f); }

    V Mouse => Game.CursorHidden ? new V(-999, -999) : GetLocalMousePosition();
    float To(float cur, float goal, float speed) => Mathf.Lerp(cur, goal, 1 - Mathf.Exp(-dt * speed));
    float Hover(string id, Rect2 box) { hover.TryGetValue(id, out float v); return hover[id] = To(v, box.HasPoint(Mouse) ? 1 : 0, 16); }
    static Color A(Color c, float a) => new(c.R, c.G, c.B, c.A * Mathf.Clamp(a, 0, 1));

    float Wide(string s, int px, Font f = null, float track = 0)
    {
        f ??= text;
        if (track == 0) return f.GetStringSize(s, fontSize: px).X;
        float sum = -track; foreach (char ch in s) sum += f.GetStringSize(ch.ToString(), fontSize: px).X + track; return sum;
    }
    /// align: 0 left, .5 centre, 1 right. y is the optical middle of the line.
    void T(float x, float y, string s, int px, Color c, float align = 0, Font f = null, float track = 0)
    {
        f ??= text;
        float line = y + (f.GetAscent(px) - f.GetDescent(px)) * .5f;
        if (align > 0) x -= Wide(s, px, f, track) * align;
        if (track == 0) { DrawString(f, new V(Mathf.Round(x), Mathf.Round(line)), s, fontSize: px, modulate: c); return; }
        foreach (char ch in s) { DrawString(f, new V(x, line), ch.ToString(), fontSize: px, modulate: c); x += f.GetStringSize(ch.ToString(), fontSize: px).X + track; }
    }
    /// Small spaced capitals, as engraved on the club's brass.
    void Caps(float x, float y, string s, int px, Color c, float align = 0) => T(x, y, s.ToUpperInvariant(), px, c, align, text, px * .13f);
    void Disc(V at, float r, Color c) => DrawCircle(at, r, c, true, -1, true);
    void Ring(V at, float r, Color c, float width = 1.4f) => DrawArc(at, r, 0, Mathf.Tau, 64, c, width, true);
    void Line(V a, V b, Color c, float width = 1.4f) => DrawLine(a, b, c, width, true);
    void MiniBall(V at, float r, Color c, float a = 1)
    {
        Disc(at + new V(0, r * .16f), r * 1.04f, new Color(0, 0, 0, .32f * a)); Disc(at, r, A(c, a));
        Disc(at + new V(-r * .10f, r * .12f), r * .84f, A(c.Darkened(.10f), a * .5f)); Disc(at + new V(-r * .30f, -r * .36f), r * .24f, new Color(1, 1, 1, .62f * a));
    }
    void MiniBall(V at, float r, int id, float a = 1) => MiniBall(at, r, Main.C(Main.Paint[Main.Hue(id)]), a);

    static string Eighths(double t)
    {
        int e = (int)Round(t * 8);
        return e switch { >= 8 => "Full ball", 7 => "7/8 ball", 6 => "3/4 ball", 5 => "5/8 ball", 4 => "Half ball", 3 => "3/8 ball", 2 => "1/4 ball", 1 => "1/8 ball", _ => "Feather" };
    }

    public float DrawMs;
    public override void _Draw() { ulong t = Time.GetTicksUsec(); DrawAll(); DrawMs = Mathf.Lerp(DrawMs, (Time.GetTicksUsec() - t) / 1000f, .05f); }

    void DrawAll()
    {
        var g = Game; w = Size.X; h = Size.Y; dt = (float)GetProcessDeltaTime();
        areas.Clear();
        touched = Max(0, touched - dt);
        if (g.panel != "") shownPanel = g.panel;
        panelT = To(panelT, g.panel != "" ? 1 : 0, 12);
        bool title = g.state == State.Title;
        hudT = To(hudT, title || g.bare || g.panel != "" ? 0 : 1, 10);
        film.SetShaderParameter("grain", g.opt.Grain ? 1f : 0f);
        film.SetShaderParameter("foot", hudT);
        film.SetShaderParameter("left", title && g.panel == "" ? 1f : 0f);
        film.SetShaderParameter("dim", panelT * .58f);

        if (title && g.panel == "") { Title(); return; }
        if (hudT > .01f && g.panel == "")
        {
            World();
            if (g.state == State.Replay) Caps(36, 38, "Replay  ·  Space to return", 15, A(Ivory, hudT));
            else { Board(); Tip(); Corner(); Stance(); }
            Power(); Card(); AngleChoice();
        }
        Notice();
        if (panelT > .01f) { if (g.panel == "") areas.Clear(); Panel(); if (g.panel == "") areas.Clear(); }
    }

    // ---- Over the table -----------------------------------------------------------------

    void World()
    {
        var g = Game;
        V At(Vector3 p) => g.cam.UnprojectPosition(p);
        bool still = g.state == State.Aim;
        if (g.mark.HasValue && !(g.state == State.Aim && !g.overview && g.lean < .2f))
        {
            var m = g.mark.Value; var c = Main.P(m.X, m.Y, .001);
            if (!g.cam.IsPositionBehind(c))
            {
                float pulse = .5f + .5f * Mathf.Sin(g.time * 2.4f);
                DrawPolyline(Enumerable.Range(0, 49).Select(i => At(Main.P(m.X + .0525 * Cos(i * Math.Tau / 48), m.Y + .0525 * Sin(i * Math.Tau / 48), .001))).ToArray(), A(Brass, hudT * (.65f + .3f * pulse)), 2f, true);
                Lozenge(At(c), 5, A(Brass, hudT), true);
            }
        }
        if (g.overview && still)
        {
            if (g.target > 0 && g.sim.Find(g.target) is { Potted: false } b)
            {
                var at = At(Main.P(b)); float r = at.DistanceTo(At(Main.P(b) + g.cam.Basis.X * Main.R));
                Ring(at, r + 8, A(Brass, hudT * .95f), 2f); foreach (var d in new[] { V.Up, V.Down, V.Left, V.Right }) Lozenge(at + d * (r + 8), 4, A(Brass, hudT), true);
            }
            int over = Hit(Mouse) == "" ? g.BallUnder(Mouse) : -1;
            if (over > 0)
            {
                var ball = g.sim.Find(over); var at = At(Main.P(ball));
                string label = $"{SnookerFrame.Name(over)}  {Table.Value(over)}" + (g.frame.IsOn(over) ? "" : "  ·  not on");
                float wide = Wide(label, 16) + 34; var box = new Rect2(at.X - wide / 2, at.Y - 62, wide, 34);
                Plaque(box, hudT); T(at.X, box.GetCenter().Y, label, 16, A(Ivory, hudT), .5f);
            }
        }
        if (g.frame.Mode == Mode.Angles && g.anglePocket >= 0 && still)
        {
            var (px, py) = Table.Pockets[g.anglePocket]; var c = Main.P(px, py, .05);
            if (!g.cam.IsPositionBehind(c)) { var at = At(c); Lozenge(at + new V(0, -32), 7, A(Brass, hudT * .95f)); Lozenge(at + new V(0, -32), 2.5f, A(Brass, hudT), true); Line(at + new V(0, -22), at + new V(0, -9), A(Brass, hudT * .6f), 1.5f); }
        }
        if (g.opt.Guide && still && g.Settled && !g.sim.Cue.Potted) Guide(At);
        if (g.opt.Report && g.overview && still && g.Trail.Count > 1) DrawPolyline(g.Trail.Select(At).ToArray(), A(Ivory, .35f * hudT), 1.8f, true);
    }

    (Ball ball, Vector3 ghost) FirstOnLine()
    {
        var g = Game; var start = Main.P(g.sim.Cue); var dir = g.Dir; var right = new Vector3(-dir.Z, 0, dir.X);
        float end = 9; Ball hit = null;
        foreach (var b in g.sim.Balls)
        {
            if (b.Id == 0 || b.Potted) continue;
            var d = Main.P(b) - start; float across = d.Dot(right), along = d.Dot(dir);
            if (Abs(across) >= 2 * Main.R || along <= 0) continue;
            float t = along - Mathf.Sqrt(4 * Main.R * Main.R - across * across);
            if (t < end) { end = t; hit = b; }
        }
        float wall = Min((Main.W - Main.R - Mathf.Sign(dir.X) * start.X) / Max(.0001f, Abs(dir.X)), (Main.H - Main.R - Mathf.Sign(dir.Z) * start.Z) / Max(.0001f, Abs(dir.Z)));
        if (wall < end) { end = wall; hit = null; }
        return (hit, start + dir * end);
    }

    void Guide(Func<Vector3, V> At)
    {
        var g = Game; var dir = g.Dir; var start = Main.P(g.sim.Cue); var (ball, ghost) = FirstOnLine();
        float a = hudT * (g.charging ? .5f : 1);
        if (start.DistanceTo(ghost) > Main.R) DrawDashedLine(At(start + dir * Main.R * 1.2f), At(ghost), A(Main.C("fff6d899"), a), 1.8f, 9, true, true);
        float r = At(ghost).DistanceTo(At(ghost + g.cam.Basis.X * Main.R));
        Ring(At(ghost), r, A(Main.C("fff6d8c8"), a), 1.7f);
        if (ball == null) return;
        var p = Main.P(ball); var outDir = (p - ghost).Normalized();
        Line(At(p + outDir * Main.R), At(p + outDir * .30f), A(Brass, a * .9f), 2);
        var right = new Vector3(-dir.Z, 0, dir.X); double hit = (p - ghost).Dot(right) / (2 * Main.R);
        var box = new Rect2(w - 212, 112, 176, 150); Plaque(box, a);
        Contact(new V(box.GetCenter().X, box.Position.Y + 62), 30, ball.Id, hit, null, a);
        T(box.GetCenter().X, box.End.Y - 26, $"{Eighths(1 - Abs(hit))}  ·  {Asin(Min(1, Abs(hit))) * 180 / PI:0}°", 16, A(Ivory, a), .5f);
    }

    /// Object ball seen square-on along the line of aim, with the white's outline where it meets it.
    void Contact(V at, float r, int id, double hit, double? need, float a)
    {
        at.X += (float)(hit * r); MiniBall(at, r, id, a);
        if (need.HasValue) { var q = at - new V((float)(need.Value * 2 * r), 0); for (int i = 0; i < 20; i++) DrawArc(q, r, i * Mathf.Tau / 20, (i + .55f) * Mathf.Tau / 20, 6, A(Brass, a), 2f, true); }
        var c = at - new V((float)(hit * 2 * r), 0);
        Disc(c, r, new Color(1, 1, 1, .17f * a)); Ring(c, r, A(Ivory, a), 2f);
    }

    void Board()
    {
        var g = Game; var f = g.frame; float a = hudT, x = 36;
        if (f.Mode == Mode.Angles)
        {
            Caps(x, 34, "Angles", 13, A(Mute, a));
            string rate = $"{g.angleHits}"; T(x - 2, 72, rate, 50, A(Ivory.Lerp(Brass, g.scoreFlash), a), 0, display); T(x + 8 + Wide(rate, 50, display), 84, $"of {g.angleTries}", 16, A(Mute, a));
            var log = g.AngleLog.ToList();
            for (int i = 0; i < log.Count; i++) Lozenge(new V(x + 4 + i * 12, 112), 4, A(log[i].potted ? Good : Warn, a * .9f), true);
            if (log.Count >= 3) T(x, 134, $"Average error {log.Average(q => Min(q.mm, 30)):0.0} mm", 14, A(Faint, a));
            return;
        }
        string on = f.OnText; float bx = x;
        int colour = f.Phase == Phase.Red ? 1 : f.Phase == Phase.Clearance ? f.Next : g.target is >= 2 and <= 7 ? g.target : 0;
        if (f.Phase == Phase.Colour && colour == 0) { for (int i = 2; i <= 7; i++) { MiniBall(new V(bx + 5, 34), 5, i, a); bx += 13; } bx += 6; }
        else if (colour > 0) { MiniBall(new V(bx + 6, 34), 6, colour, a); bx += 22; if (f.Phase == Phase.Colour) on = SnookerFrame.Name(colour); }
        Caps(bx, 34, on, 13, A(Ivory, a));
        string score = g.shownBreak.ToString();
        T(x - 2, 73, score, 54, A(Ivory.Lerp(Brass, g.scoreFlash), a), 0, display); T(x + 8 + Wide(score, 54, display), 86, "break", 15, A(Mute, a));
        for (int i = 0, n = Min(f.BreakBalls.Count, 26), from = f.BreakBalls.Count - n; i < n; i++) MiniBall(new V(x + 5 + i * 13, 114), 4.6f, f.BreakBalls[from + i], a);
        int best = g.opt.Best[(int)f.Mode]; float right = w - 88;
        void Fig(string label, string value, Color c)
        {
            Caps(right, 30, label, 11, A(Faint, a), 1); T(right, 52, value, 22, A(c, a), 1, display);
            right -= Max(Wide(label.ToUpperInvariant(), 11, text, 11 * .13f), Wide(value, 22, display)) + 30;
        }
        Fig("Best ever", best.ToString(), f.High > 0 && f.High == best ? Brass : Ivory);
        Fig("High break", f.High.ToString(), Ivory);
        Fig("On table", f.Remaining(g.sim).ToString(), Ivory);
        if (f.Penalty > 0) Fig("Given away", f.Penalty.ToString(), Warn);
    }

    void Corner()
    {
        var g = Game; float a = hudT;
        var menu = new Rect2(w - 70, 16, 50, 50); MenuAt = GetViewport().GetFinalTransform() * menu.GetCenter(); menuT = Hover("menu", menu);
        Icon("rack", menu.GetCenter(), 15 + 1.5f * menuT, A(Brass.Lerp(Ivory, menuT), a * (.8f + .2f * menuT))); areas.Add((menu, "menu"));
        string[][] keys = g.state switch
        {
            State.InHand => new[] { new[] { "Drag", "place the white" }, new[] { "Space", "done" } },
            State.Place => new[] { new[] { "Drag", "place balls" }, new[] { "P", "done" } },
            State.Aim when g.charging => new[] { new[] { "Let go", "play" }, new[] { "Esc", "cancel" } },
            State.Aim when g.overview => new[] { new[] { "Click ball", "choose" }, new[] { "Click cloth", "mark position" }, new[] { "Tab", "back to the white" } },
            State.Aim when g.frame.Mode == Mode.Angles => new[] { new[] { "Space", "draw cue" }, new[] { "N", "next" }, new[] { "P", "place balls" } },
            State.Aim => new[] { new[] { "Space", "draw cue" }, new[] { "Q E", "change ball" }, new[] { "Tab", "table view" } }.Concat(g.CanTakeBack ? new[] { new[] { "R", "take back" } } : Array.Empty<string[]>()).ToArray(),
            _ => Array.Empty<string[]>()
        };
        float x = w - 32;
        for (int i = keys.Length - 1; i >= 0; i--) { T(x, h - 30, keys[i][1], 14, A(Mute, a * .85f), 1); x -= Wide(keys[i][1], 14) + 8; x -= Key(new V(x, h - 30), keys[i][0], 12, a * .9f, 1) + 20; }
    }

    void Tip()
    {
        var g = Game;
        if (g.state != State.Aim) { spinT = To(spinT, 0, 12); return; }
        dot = new V(50, h - 50);
        bool near = Mouse.DistanceTo(dot) < 62 || touched > 0 || Abs(g.spin) + Abs(g.side) > .01f && Mouse.DistanceTo(dot) < 90;
        spinT = To(spinT, near ? 1 : 0, 13);
        float a = hudT * (g.charging ? .5f : 1); dotR = 18 + 24 * spinT; var c = dot + new V(24, -24) * spinT;
        dot = c;
        Disc(c + new V(0, 2), dotR + 2, new Color(0, 0, 0, .34f * a)); Disc(c, dotR, A(Main.C("ece3cb"), a)); Disc(c + new V(-dotR * .25f, -dotR * .3f), dotR * .55f, new Color(1, 1, 1, .16f * a));
        Ring(c, dotR + 2.5f, A(Brass, a * .7f), 1.2f);
        if (spinT > .05f)
        {
            var faint = A(Main.C("7c6f5566"), a * spinT); Ring(c, dotR * .84f, faint, 1); Line(c - new V(dotR * .84f, 0), c + new V(dotR * .84f, 0), faint, 1); Line(c - new V(0, dotR * .84f), c + new V(0, dotR * .84f), faint, 1);
        }
        var tip = c + new V(g.side, -g.spin) * dotR * .84f; float tr = 2.8f + 3.6f * spinT; Disc(tip, tr, A(Main.C("1f5f86"), a)); Ring(tip, tr, A(Main.C("0d2c40"), a), 1);
        if (spinT > .3f)
        {
            string s = (g.spin > .04f ? $"Top {g.spin * 100:0}" : g.spin < -.04f ? $"Screw {-g.spin * 100:0}" : "Centre") + (g.side > .04f ? $"   Right {g.side * 100:0}" : g.side < -.04f ? $"   Left {-g.side * 100:0}" : "");
            T(c.X + dotR + 16, c.Y - 8, s, 16, A(Ivory, a * spinT)); T(c.X + dotR + 16, c.Y + 12, "W A S D to move  ·  C to centre", 13, A(Faint, a * spinT));
        }
        areas.Add((new Rect2(c - new V(dotR + 8, dotR + 8), new V(dotR * 2 + 16, dotR * 2 + 16)), "spin"));
    }

    /// Eye height between chin-on-cue and standing. A hairline at the very edge, only while it changes.
    void Stance()
    {
        var g = Game;
        stanceT = To(stanceT, g.state == State.Aim && !g.overview && g.stanceShown < .7f ? 1 : 0, 12);
        if (stanceT < .02f) return;
        float a = hudT * stanceT * .9f, x = 16, len = 96, top = h * .5f - len / 2;
        Line(new V(x, top), new V(x, top + len), A(Brass, a * .45f), 1.2f); Lozenge(new V(x, top + len * (1 - g.lean)), 4.5f, A(Brass, a), true);
        Icon("stand", new V(x + 1, top - 16), 8, A(Ivory, a * (.45f + .55f * g.lean))); Icon("down", new V(x + 1, top + len + 16), 8, A(Ivory, a * (1 - .55f * g.lean)));
    }

    void Power()
    {
        var g = Game;
        powerT = To(powerT, g.charging ? 1 : 0, g.charging ? 20 : 7);
        if (powerT < .02f) return;
        float a = hudT * powerT, x = w / 2 + 168, len = 230, top = h - 84 - len, p = g.charging ? g.power : g.lastPower, y = top + len * (1 - p);
        // A cue standing on its butt: thin at the tip, filled from the bottom.
        V[] Shape(float from) { float q0 = 1 - (from - top) / len; return new[] { new V(x - 2.2f - 1.8f * (1 - q0), from), new V(x + 2.2f + 1.8f * (1 - q0), from), new V(x + 4, top + len), new V(x - 4, top + len) }; }
        DrawColoredPolygon(Shape(top), new Color(0, 0, 0, .45f * a));
        var c = Ivory.Lerp(Brass, Mathf.SmoothStep(.2f, .65f, p)).Lerp(Warn, Mathf.SmoothStep(.8f, 1, p));
        if (p > .01f) DrawColoredPolygon(Shape(y), A(c, a));
        for (int i = 1; i < 4; i++) Line(new V(x + 10, top + len * i / 4f), new V(x + 15, top + len * i / 4f), A(Brass, a * .5f), 1.2f);
        if (g.charging) { float ly = top + len * (1 - g.lastPower); Lozenge(new V(x - 14, ly), 4, A(Brass, a * .9f), true); }   // the last shot, for repeating it
        T(x + 24, y, $"{p * 100:0}", 24, A(c, a), 0, display);
    }

    void Card()
    {
        var g = Game; var r = g.report;
        bool want = g.opt.Report && r != null && r.Reachable && (g.reportAge < 7.5f || g.angleDone) && !g.charging && !g.overview && !(g.opt.Guide && g.state == State.Aim) && g.state != State.Replay;
        cardT = To(cardT, want ? 1 : 0, want ? 9 : 6);
        if (cardT < .02f || r == null) return;
        float a = hudT * cardT, x = w - 268 + 26 * (1 - cardT), y = 104; var box = new Rect2(x, y, 234, 222);
        Plaque(box, a); Caps(x + 18, y + 24, "Last shot", 11, A(Mute, a)); T(x + 216, y + 24, Table.PocketNames[r.Pocket], 14, A(Mute, a), 1);
        bool fine = r.OffMm < (r.Potted ? 1.0 : .25);
        Contact(new V(x + 117, y + 78), 29, r.Ball, r.Hit, fine ? null : r.Need, a);
        T(x + 117, y + 132, fine ? "Perfect contact" : r.WrongSide ? "Wrong side" : $"{r.OffMm:0.0} mm too {(r.Thick ? "thick" : "thin")}", 21, A(fine ? Good : r.Potted ? Ivory : Warn, a), .5f, display);
        Line(new V(x + 18, y + 152), new V(x + 216, y + 152), A(Brass, a * .28f), 1);
        void Row(float ry, Color key, bool dash, string label, string value)
        {
            if (dash) { Line(new V(x + 18, ry), new V(x + 23, ry), A(key, a), 2); Line(new V(x + 27, ry), new V(x + 32, ry), A(key, a), 2); } else Line(new V(x + 18, ry), new V(x + 32, ry), A(key, a), 2);
            T(x + 41, ry, label, 14, A(Mute, a)); T(x + 216, ry, value, 14, A(Ivory, a), 1);
        }
        Row(y + 173, Ivory, false, "Played", $"{Eighths(r.HitThickness)}  {r.HitCut:0.0}°"); Row(y + 198, Brass, true, r.Potted ? "Centre pocket" : "Needed", $"{Eighths(r.NeedThickness)}  {r.NeedCut:0.0}°");
    }

    /// After an angle shot the table waits: same again, or the next one.
    void AngleChoice()
    {
        var g = Game;
        choiceT = To(choiceT, g.angleDone && g.panel == "" ? 1 : 0, 11);
        if (choiceT < .02f) return;
        float a = hudT * choiceT, y = h - 108 + 18 * (1 - choiceT), wide = 190;
        Plate(new Rect2(w / 2 - wide - 76, y, wide, 48), "Same again", g.angleWon ? "R" : "Space", "retry", !g.angleWon, a);
        Plate(new Rect2(w / 2 - 66, y, 132, 48), "Replay", "V", "replay", false, a);
        Plate(new Rect2(w / 2 + 76, y, wide, 48), "Next", g.angleWon ? "Space" : "N", "next", g.angleWon, a);
    }

    void Notice()
    {
        var g = Game;
        if (g.noticeAge > 3.2f || g.notice == "" || g.panel != "" || g.bare || g.state == State.Title) return;
        float a = Mathf.SmoothStep(0, .18f, g.noticeAge) * (1 - Mathf.SmoothStep(2.6f, 3.2f, g.noticeAge)), y = 44 + 6 * (1 - Mathf.SmoothStep(0, .25f, g.noticeAge)), wide = Wide(g.notice, 17);
        T(w / 2 + 1, y + 1, g.notice, 17, new Color(0, 0, 0, .55f * a), .5f); T(w / 2, y, g.notice, 17, A(g.verdict is { Foul: true } && g.reportAge < 4 ? Main.C("f2b79f") : Ivory, a), .5f);
        foreach (int s in new[] { -1, 1 }) { float x = w / 2 + s * (wide / 2 + 20); Lozenge(new V(x, y), 4, A(Brass, a), true); Line(new V(x + s * 10, y), new V(x + s * 54, y), A(Brass, a * .5f), 1.2f); }
    }
}
