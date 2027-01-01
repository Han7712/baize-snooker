using Baize;
using static System.Math;
// A simple player works through whole frames under the full rules. It exists to shake out
// rule and physics faults that single shots miss, and to show how hard the table is.
double noise = args.Length > 0 ? double.Parse(args[0]) : .0012; int frames = args.Length > 1 ? int.Parse(args[1]) : 24, seed = 7;
var results = new (int high, int shots, int pots, int fouls, int free, string fault)[frames];
Parallel.For(0, frames, n =>
{
    var rnd = new Random(seed + n); double G() => Sqrt(-2 * Log(1 - rnd.NextDouble())) * Cos(2 * PI * rnd.NextDouble());
    var sim = new Simulation(); var f = new SnookerFrame(); f.Start((Mode)(n % 3), sim); int free = 0, best = 0; string fault = "";
    for (int shot = 0; shot < 900 && f.Phase != Phase.Over && fault == ""; shot++)
    {
        var w = sim.Cue; var o = Aim.Options(sim, f.IsOn); double a, v = 1.6, top = 0;
        if (o.Count > 0)
        {
            var pick = o[0]; var b = sim.Find(pick.Ball); var (mx, my) = Aim.Mouth(pick.Pocket, b.X, b.Y); double qx = mx - b.X, qy = my - b.Y, d = Sqrt(qx * qx + qy * qy);
            a = Atan2(b.X - 2 * Table.R * qx / d - w.X, b.Y - 2 * Table.R * qy / d - w.Y); double run = Sqrt(Pow(b.X - w.X, 2) + Pow(b.Y - w.Y, 2)); v = Min(4.5, (1.1 + .55 * run + .7 * d) / Cos(pick.Cut * PI / 180 * .8)); top = rnd.NextDouble() * 1.4 - .9;
        }
        else { var on = sim.Balls.Where(b => !b.Potted && f.IsOn(b.Id)).OrderBy(b => Pow(b.X - w.X, 2) + Pow(b.Y - w.Y, 2)).First(); a = Atan2(on.X - w.X, on.Y - w.Y) + (shot % 7) * .03 * (shot % 2 * 2 - 1); v = 1.4 + rnd.NextDouble() * 1.5; }
        a += G() * noise; sim.Strike(Sin(a), Cos(a), Simulation.BallSpeed(v, top, 0), top, 0, .05);
        double t = 0; while (sim.Moving && t < 40) { sim.Step(1.0 / 480); t += 1.0 / 480; } sim.Events.Clear();
        if (t >= 40) fault = "never stopped";
        int before = f.Score; var phase = f.Phase; int reds = f.Reds(sim); var r = f.Judge(sim, best);
        if (r.FreeBall) free++; if (f.High > best) best = f.High;
        if (f.High > 155 || f.Score < before) fault = "impossible score";
        for (int id = 2; id <= 7; id++) if (sim.Find(id).Potted && (f.Phase != Phase.Clearance && f.Phase != Phase.Over || id >= f.Next && f.Phase != Phase.Over)) fault = $"ball {id} missing in {f.Phase} on {f.Next} after {r.Text}";
        for (int i = 0; i < sim.Balls.Count; i++) for (int k = i + 1; k < sim.Balls.Count; k++) { var p = sim.Balls[i]; var q = sim.Balls[k]; if (!p.Potted && !q.Potted && Sqrt(Pow(p.X - q.X, 2) + Pow(p.Y - q.Y, 2)) < 2 * Table.R - 3e-5) fault = $"overlap {p.Id}/{q.Id} after {r.Text}"; }
        if (w.Potted && f.Phase != Phase.Over) { w.Potted = false; w.Z = 0; w.Pocket = -1; for (int i = 0; i < 500; i++) { double th = rnd.NextDouble() * PI, rr = Sqrt(rnd.NextDouble()) * .28; w.X = rr * Cos(th); w.Y = Table.Baulk - rr * Sin(th); if (sim.Balls.All(b => b.Id == 0 || b.Potted || Pow(b.X - w.X, 2) + Pow(b.Y - w.Y, 2) > .0028)) break; } }
    }
    if (f.Phase != Phase.Over && fault == "") fault = $"unfinished: {f.Phase}, {f.Reds(sim)} reds";
    results[n] = (f.High, f.Shots, f.Pots, f.Fouls, free, fault);
});
foreach (var g in results.Select((r, i) => (r, m: (Mode)(i % 3))).GroupBy(x => x.m)) Console.WriteLine($"{g.Key,-8} frames {g.Count()}  best break {g.Max(x => x.r.high)}  mean best {g.Average(x => x.r.high):0}  pot rate {100.0 * g.Sum(x => x.r.pots) / g.Sum(x => x.r.shots):0}%  fouls/frame {g.Average(x => x.r.fouls):0.0}  free balls {g.Sum(x => x.r.free)}");
var bad = results.Where(r => r.fault != "").ToList(); foreach (var b in bad.Take(8)) Console.WriteLine("FAULT " + b.fault); Console.WriteLine(bad.Count == 0 ? "no faults" : $"{bad.Count} faults"); return bad.Count;
