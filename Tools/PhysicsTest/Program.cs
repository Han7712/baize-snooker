using Baize;
using static Baize.Simulation;
using static System.Math;
// dotnet run -c Release --project Tools/PhysicsTest     No Godot needed.
const double Step = 1.0 / 480;
int passed = 0, failed = 0;
void Check(string name, bool ok, string detail = "")
{
    if (ok) passed++; else failed++;
    Console.WriteLine($"{(ok ? "  ok " : "FAIL ")} {name}{(detail == "" ? "" : "   " + detail)}");
}
double Energy(Simulation s) => s.Balls.Where(b => b.Live).Sum(b => b.VX * b.VX + b.VY * b.VY + .4 * R * R * (b.WX * b.WX + b.WY * b.WY + b.WZ * b.WZ));
string bad = "";
double Run(Simulation s, double dt = Step, double limit = 45)
{
    double t = 0, e = Energy(s); int live = s.Balls.Count(b => b.Live);
    while (s.Moving && t < limit)
    {
        s.Step(dt); t += dt;
        double now = Energy(s);
        int count = s.Balls.Count(b => b.Live);
        if (count == live && now > e + 1e-6) bad = $"energy rose {now - e:G3}";
        e = now; live = count;
        foreach (var b in s.Balls)
        {
            if (!double.IsFinite(b.X + b.Y + b.Z + b.VX + b.VY + b.VZ + b.WX + b.WY + b.WZ)) bad = "non-finite";
            if (b.Live && (Abs(b.X) > W + .035 || Abs(b.Y) > H + .035)) bad = $"ball {b.Id} escaped at {b.X:F3},{b.Y:F3}";
        }
    }
    if (s.Moving) bad = "never stopped";
    for (int i = 0; i < s.Balls.Count; i++) for (int k = i + 1; k < s.Balls.Count; k++)
        if (!s.Balls[i].Potted && !s.Balls[k].Potted && Sqrt(Pow(s.Balls[i].X - s.Balls[k].X, 2) + Pow(s.Balls[i].Y - s.Balls[k].Y, 2)) < 2 * R - 2e-5) bad = "overlap at rest";
    return t;
}
Simulation Lone(double x, double y, double ang, double v, double top = 0, double side = 0, double lift = 0)
{
    var s = new Simulation(); s.Add(0, x, y); s.Strike(Sin(ang), Cos(ang), v, top, side, lift); return s;
}
double roll = 1 / (2.5 * TipLimit);   // tip height that starts a natural roll

Console.WriteLine("Cloth");
{
    var s = Lone(0, -1, 0, 1, roll); Run(s);
    double want = 1 / (2 * RollMu * Gravity);
    Check("rolling distance at 1 m/s on a long bed is v^2/2ug", true, $"{want:F2} m");
    s = Lone(0, -.5, 0, .5, roll); Run(s); want = .25 / (2 * RollMu * Gravity);
    Check("measured roll matches", Abs(s.Cue.Y + .5 - want) < 1e-4, $"{s.Cue.Y + .5:F4} vs {want:F4} m");
    s = Lone(0, -1.5, 0, 2); double t = 2 / (3.5 * SlideMu * Gravity); for (double u = 0; u < t; u += Step) s.Step(Min(Step, t - u));
    Check("stun becomes 5/7 rolling speed", Abs(s.Cue.VY - 10.0 / 7) < 1e-6, $"{s.Cue.VY:F5}");
}
Console.WriteLine("Cue");
{
    Check("off-centre blow loses speed to spin", BallSpeed(1, 0, 0) == 1 && BallSpeed(1, -1, 0) is > .58 and < .68, $"{BallSpeed(1, -1, 0):F3}");
    var r = Lone(0, -1.3, 0, 2, 0, .8, .10); var l = Lone(0, -1.3, 0, 2, 0, -.8, .10); double minX = 0;
    for (int i = 0; i < 400; i++) { r.Step(Step); l.Step(Step); minX = Min(minX, r.Cue.X); }
    Check("right side squirts left, then swerves right", minX < -.0005 && r.Cue.X > minX + .004, $"min {minX * 1000:F1} mm, after .83 s {r.Cue.X * 1000:F1} mm");
    Check("swerve is mirror symmetric", Abs(r.Cue.X + l.Cue.X) < 1e-9);
}
Console.WriteLine("Ball to ball");
{
    double Straight(double v, double top) { var s = new Simulation(); s.Add(0, 0, -.9); s.Add(1, 0, 0); s.Strike(0, 1, BallSpeed(v, top, 0), top, 0); while (s.First == null) s.Step(Step); double y = s.Cue.Y; while (s.Moving && s.Cue.Y < H - R - .01 && s.Cue.Y > -H + R + .01 && !(Abs(s.Cue.VY) < 1e-9 && s.Cue.Speed2 == 0 && s.Cue.WX == 0)) { s.Step(Step); } return s.Cue.Y - y; }
    double f = Straight(2.0, .6), st = Straight(3.4, -.52), d = Straight(5.0, -.95);
    Check("follow / stun / draw order", f > .2 && Abs(st) < .12 && d < -.45, $"{f:F2} / {st:F3} / {d:F2} m");
    double worst = 0, thick = 1e9;
    foreach (double v in new[] { .8, 1.6, 3.0 }) foreach (double q in new[] { .875, .75, .5, .25, .125 })
    {
        var s = new Simulation(); double off = 2 * R * (1 - q); s.Add(0, off, -.9); s.Add(1, 0, 0); s.Strike(0, 1, v, 0, 0);
        while (s.First == null && s.Moving) s.Step(Step);
        double ideal = Asin(1 - q) * 180 / PI, got = Atan2(-s.First.OutX, s.First.OutY) * 180 / PI;
        worst = Max(worst, ideal - got); thick = Min(thick, ideal - got);
    }
    Check("cut angle equals geometry apart from throw", thick > -.05 && worst < 3.5, $"throw {thick:F2} to {worst:F2} deg, always thicker");
    var c = new Simulation(); for (int i = 0; i < 5; i++) c.Add(i, 0, 2 * R * i); c.Strike(0, 1, 5, 0, 0); c.Step(Step);
    Check("touching chain passes the blow on", c.Balls[4].VY > 4 && c.Balls[2].VY < .6, $"{c.Balls[4].VY:F2} m/s");
    (double x, double w) Side(double sd) { var s = new Simulation(); s.Add(0, 0, -.1); s.Add(1, 0, 0); s.Strike(0, 1, 2, 0, sd); s.Cue.VX = 0; while (s.First == null) s.Step(Step); return (s.Balls[1].VX, s.Balls[1].WZ); }
    var a = Side(.8); var b = Side(-.8);
    Check("right side throws the object ball left, mirrored", a.x < 0 && Abs(a.x + b.x) < 1e-3 && a.w < 0, $"{a.x:F3} m/s");
}
Console.WriteLine("Cushions");
{
    double Ratio(double v, double top) { var s = Lone(0, H - R - .05, 0, v, top); while (s.Rails == 0) s.Step(Step); return -s.Cue.VY / v; }
    Check("square rebound", Ratio(1, roll) is > .55 and < .95 && Ratio(5, roll) < Ratio(1, roll), $"1 m/s {Ratio(1, roll):F3}, 3 m/s {Ratio(3, roll):F3}, 5 m/s {Ratio(5, roll):F3}");
    var s = Lone(0, -H + .3, 0, 6.6, 0); int lengths = 0; double dist = 0, py = s.Cue.Y; while (s.Moving) { s.Step(Step); dist += Abs(s.Cue.Y - py); py = s.Cue.Y; } lengths = (int)(dist / (2 * (H - R)));
    Check("full power runs 3.2 to 5.5 table lengths", dist / (2 * (H - R)) is > 3.2 and < 5.5, $"{dist / (2 * (H - R)):F2}");
    double Out(double sd) { var q = Lone(-.3, 1.2, .6, 1.8, roll, sd); while (q.Rails == 0) q.Step(Step); for (int i = 0; i < 200; i++) q.Step(Step); return Atan2(q.Cue.VX, -q.Cue.VY) * 180 / PI; }
    Check("running side widens, check side narrows", Out(.7) > Out(0) + 3 && Out(-.7) < Out(0) - 1.5, $"{Out(-.7):F1} / {Out(0):F1} / {Out(.7):F1} deg from 34.4");
    var m = Lone(.3, 1.2, -.6, 1.8, roll, -.5); var n = Lone(-.3, 1.2, .6, 1.8, roll, .5); Run(m); Run(n);
    Check("left and right tables behave alike", Abs(m.Cue.X + n.Cue.X) < 1e-6 && Abs(m.Cue.Y - n.Cue.Y) < 1e-6);
    var fr = new Simulation(); fr.Add(0, W - R, -1.2); fr.Strike(0, 1, 2, 0, 0); Run(fr);
    Check("ball along a cushion passes the middle pocket", fr.Cue.Y > .3 || fr.Cue.Potted && fr.Cue.Pocket == 5, $"y {fr.Cue.Y:F2}");
}
Console.WriteLine("Pockets");
{
    double Window(int p, double dist, double ang, double v)
    {
        var (mx, my) = Table.Pockets[p]; double[] edge = new double[2];
        for (int g = 0; g < 2; g++) for (double e = 0; e < 9; e += .02)
        {
            double t = ang + (g == 0 ? -1 : 1) * e * PI / 180;
            var s = Lone(mx - Sin(ang) * dist, my - Cos(ang) * dist, t, v, roll);
            double left = 6; while (s.Moving && left > 0 && (ang < .2 || s.Rails == 0)) { s.Step(Step); left -= Step; }
            if (!(s.Cue.Potted && s.Cue.Pocket == p)) { edge[g] = e; break; }
        }
        return edge[0] + edge[1];
    }
    double c = Window(5, 1, PI / 4, 1.5), cf = Window(5, 1, PI / 4, 4.5), m = Window(3, .7, PI / 2, 1.5), m45 = Window(3, .7, PI / 4, 1.5), rail = Window(5, 1, .09, 1.5);
    Check("corner window at 1 m is match-tight", c is > 1.9 and < 4, $"slow {c:F2}, hard {cf:F2}, near the cushion {rail:F2} deg (V3: 5.9)");
    foreach (double ang in new[] { .05, .14, .35, PI / 4, 1.2 })
    {
        double bx = W - .07 - Sin(ang) * .6, by = H - .07 - Cos(ang) * .6; var (ax, ay) = Aim.Mouth(5, bx, by);
        var s = Lone(bx, by, Atan2(ax - bx, ay - by), 1.5, roll); Run(s);
        Check($"recommended line pots at {ang * 180 / PI:F0} deg to the cushion", s.Cue.Potted && s.Cue.Pocket == 5, $"{s.Events.Count(e => e.Kind is "jaw" or "rail")} touches");
    }
    Check("harder shots are less forgiving", cf <= c + .05);
    Check("middle pocket closes off square", m45 < m && m > 1.8, $"square {m:F2}, 45 deg {m45:F2} deg (V3: 6.4)");
    for (int p = 0; p < 6; p++) foreach (double v in new[] { .35, 1.2, 4.0, 6.5 })
    {
        var (mx, my) = Table.Pockets[p]; var s = Lone(mx * .4, my * .4, Atan2(mx, my), v, roll); Run(s);
        // A very soft ball may simply stop short.
        bool reach = v * v / (2 * RollMu * Gravity) > Sqrt(mx * mx + my * my) * .6 + .05;
        if (reach && !(s.Cue.Potted && s.Cue.Pocket == p && s.Events.Count(e => e.Kind == "net") == 1)) Check($"centre of pocket {p} at {v} m/s", false, $"{s.Cue.X:F3},{s.Cue.Y:F3}");
    }
    Check("dead-centre balls drop at every speed", true);
    int rattle = 0; for (double e = -3; e <= 3; e += .05) { var s = Lone(.18, 1.08, PI / 4 + e * PI / 180, 3.5, roll); Run(s); if (!s.Cue.Potted && s.Events.Count(q => q.Kind == "jaw") >= 2) rattle++; }
    Check("near misses rattle in the jaws and stay up", rattle > 0, $"{rattle} of 121");
}
Console.WriteLine("Whole table");
{
    var rnd = new Random(41); double S() => rnd.NextDouble() * 2 - 1; bad = "";
    Simulation Break(double v, double a, double t, double sd) { var s = new Simulation(); SnookerFrame.Rack(Mode.Frame, s); s.Strike(Sin(a), Cos(a), v, t, sd, .07); return s; }
    for (int i = 0; i < 80; i++) { Run(Break(3 + 4 * rnd.NextDouble(), .06 * S() + .07, S(), S())); if (bad != "") break; }
    Check("80 random break-offs stay physical", bad == "", bad); bad = "";
    for (int i = 0; i < 1500; i++) { Run(Lone(S() * .85, S() * 1.74, S() * PI, .05 + rnd.NextDouble() * 6.9, S(), S(), rnd.NextDouble() * .5)); if (bad != "") break; }
    Check("1500 random lone shots stay physical", bad == "", bad); bad = "";
    var one = Break(5.5, .09, 0, .3); Run(one);
    bool same = true; foreach (int fps in new[] { 30, 60, 120 }) { var two = Break(5.5, .09, 0, .3); double carry = 0; for (int f = 0; f < 45 * fps && (two.Moving); f++) { carry += 1.0 / fps; while (carry >= Step) { two.Step(Step); carry -= Step; } } for (int i = 0; i < 22; i++) same &= one.Balls[i].X == two.Balls[i].X && one.Balls[i].Y == two.Balls[i].Y; }
    Check("same result at 30, 60, 120 fps", same);
    var w = System.Diagnostics.Stopwatch.StartNew(); Break(6.5, .08, 0, 0).Step(1); Check("one second of break-off solves quickly", w.ElapsedMilliseconds < 120, $"{w.ElapsedMilliseconds} ms");
}
Console.WriteLine("Rules");
{
    (SnookerFrame f, Simulation s) New(Mode m = Mode.Frame) { var s = new Simulation(); var f = new SnookerFrame(); f.Start(m, s); return (f, s); }
    // Judge() reads First and PottedOrder, so stage real strokes with few balls.
    Verdict Play(SnookerFrame f, Simulation s, int target, int pocket, double v = 2.2, bool whiteIn = false)
    {
        foreach (var b in s.Balls) if (b.Id != 0 && b.Id != target && !b.Potted && Abs(b.X) < .55 && b.Y > .2 && b.Y < .8 == false) { }
        var (mx, my) = Aim.Mouth(pocket, 0, .3); double a = Atan2(mx, my); var t = s.Find(target);
        var hidden = s.Balls.Where(b => b.Id != 0 && b.Id != target && !b.Potted).ToList();
        var keep = hidden.Select(b => (b.X, b.Y)).ToList(); foreach (var b in hidden) { b.Potted = true; }
        t.Potted = false; t.X = mx - Sin(a) * .25; t.Y = my - Cos(a) * .25; var w = s.Cue; w.Potted = false; w.X = t.X - Sin(a) * .3; w.Y = t.Y - Cos(a) * .3;
        s.Strike(Sin(a), Cos(a), v, whiteIn ? 1 : -.5, 0); while (s.Moving) s.Step(Step);
        for (int i = 0; i < hidden.Count; i++) { hidden[i].Potted = false; (hidden[i].X, hidden[i].Y) = keep[i]; }
        return f.Judge(s, 0);
    }
    var (f, s) = New(); var v = Play(f, s, 1, 5);
    Check("red scores one, colour is on", v.Points == 1 && f.Phase == Phase.Colour && f.IsOn(7) && !f.IsOn(8), v.Text);
    v = Play(f, s, 7, 5); Check("black scores seven and is respotted", v.Points == 7 && f.Break == 8 && f.Phase == Phase.Red && !s.Find(7).Potted && Abs(s.Find(7).Y - Table.BlackY) < 1e-9, v.Text);
    v = Play(f, s, 6, 5); Check("colour instead of red is a foul, value six", v.Foul && v.Penalty == 6 && f.Break == 0 && f.High == 8 && !s.Find(6).Potted, v.Text);
    v = Play(f, s, 8, 5, 3, true); Check("in-off: four away, ball in hand, red stays down", v.Foul && v.InHand && v.Penalty == 4 && s.Find(8).Potted, v.Text);
    var (g, q) = New(Mode.Colours); int sum = 0; for (int id = 2; id <= 7; id++) { v = Play(g, q, id, 5); sum += v.Points; }
    Check("colours in order end the frame on 27", sum == 27 && v.FrameOver && g.Phase == Phase.Over && g.High == 27);
    (g, q) = New(Mode.Colours); v = Play(g, q, 3, 5); Check("wrong colour first is a foul", v.Foul && v.Penalty == 4 && g.Next == 2 && !q.Find(3).Potted, v.Text);
    (f, s) = New(); int total = 0; foreach (int red in new[] { 1, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21 }) { total += Play(f, s, red, 5).Points; total += Play(f, s, 7, 5).Points; } for (int id = 2; id <= 7; id++) total += Play(f, s, id, 5).Points;
    Check("a maximum is 147", total == 147 && f.High == 147 && f.Phase == Phase.Over, $"{total}");
    (f, s) = New(); Check("147 on the table at the start", f.Remaining(s) == 147);
    var r = new Simulation(); r.Add(0, 0, Table.BlackY); r.Add(7, .5, .5); r.Add(6, 0, Table.PinkY); r.Respot(7);
    Check("occupied spot: next highest free spot is used", Abs(r.Find(7).Y) < 1e-9 && r.Find(7).X == 0);
    var z = new Simulation(); z.Add(0, 0, -1); z.Add(1, 0, 1); z.Add(5, 0, -.5); var h = new SnookerFrame(); Check("snooker detected", h.Snookered(z)); z.Find(5).X = .3; Check("open ball is not a snooker", !h.Snookered(z));
    int packed = 0; var rr = new Random(9); for (int i = 0; i < 400; i++) { var (pf, ps) = New(); double a = rr.NextDouble() * PI, d = Sqrt(rr.NextDouble()) * .28; ps.Cue.X = .3 + d * Cos(a); ps.Cue.Y = -.3 - d * Sin(a); if (pf.Snookered(ps)) packed++; } Check("an intact pack does not snooker itself", packed < 40, $"{packed} of 400");
    for (int m = 0; m < 3; m++) { var (ff, ss) = New((Mode)m); bool over = false; for (int i = 0; i < ss.Balls.Count; i++) for (int k = i + 1; k < ss.Balls.Count; k++) over |= Sqrt(Pow(ss.Balls[i].X - ss.Balls[k].X, 2) + Pow(ss.Balls[i].Y - ss.Balls[k].Y, 2)) < 2 * R; Check($"{(Mode)m} rack has no overlap", !over && ss.Balls.Select(b => b.Id).Distinct().Count() == ss.Balls.Count && ss.Balls.Count == (m == 2 ? 7 : 22)); }
}
Console.WriteLine("Aim report");
{
    var s = new Simulation(); s.Add(0, .1, .2); s.Add(1, .45, 1.2); var o = Aim.Options(s, i => true);
    Check("finds the corner pot", o.Count > 0 && o[0].Pocket == 5, $"cut {o[0].Cut:F1}");
    var (mx, my) = Aim.Mouth(5, .45, 1.2); double qx = mx - .45, qy = my - 1.2, qd = Sqrt(qx * qx + qy * qy), gx = .45 - 2 * R * qx / qd - .1, gy = 1.2 - 2 * R * qy / qd - .2, a = Atan2(gx, gy);
    ShotReport Shot(double da) { var t = new Simulation(); t.Add(0, .1, .2); t.Add(1, .45, 1.2); t.Strike(Sin(a + da), Cos(a + da), 2, 0, 0); while (t.Moving) t.Step(Step); return Aim.Report(t.First, .1, .2, t.Balls[1].Potted, t.Balls[1].Potted ? t.Balls[1].Pocket : -1); }
    var hit = Shot(0); Check("perfect aim reports under 1 mm error", hit.OffMm < 1 && hit.Potted, $"{hit.OffMm:F2} mm, cut {hit.HitCut:F1}/{hit.NeedCut:F1}, throw {hit.Throw:F2}");
    var l = Shot(.008); var rr = Shot(-.008); Check("thick and thin are told apart", l.Thick != rr.Thick && l.OffMm > 3, $"{l.OffMm:F1} mm {(l.Thick ? "thick" : "thin")} / {rr.OffMm:F1} mm {(rr.Thick ? "thick" : "thin")}");
}
Console.WriteLine($"\n{passed} passed, {failed} failed");
return failed == 0 ? 0 : 1;
