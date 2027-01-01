using Baize;
using static Baize.Simulation;
using static System.Math;
using System.Text;
// The engine against published measurements. Writes QA/physics-report.md.
//   dotnet run -c Release --project Tools/Validate
const double Hz = 1.0 / 480, Deg = PI / 180;
var md = new StringBuilder(); int good = 0, off = 0;
void Head(string t, string note = "") { md.AppendLine($"\n## {t}\n"); if (note != "") md.AppendLine(note + "\n"); md.AppendLine("| 项目 | 引擎 | 参考值 | 差距 | 结论 |\n|---|---|---|---|---|"); Console.WriteLine("\n" + t); }
void Row(string what, double got, double want, double tol, string unit = "", string f = "0.000")
{
    double d = got - want; bool ok = Abs(d) <= tol; if (ok) good++; else off++;
    md.AppendLine($"| {what} | {got.ToString(f)}{unit} | {want.ToString(f)}{unit} | {(d >= 0 ? "+" : "")}{d.ToString(f)} | {(ok ? "符合" : "**偏离**")} |");
    Console.WriteLine($"{(ok ? "  ok " : " OFF ")} {what}: {got.ToString(f)} vs {want.ToString(f)}{unit}");
}
void Range(string what, double got, double lo, double hi, string unit = "", string f = "0.00")
{
    bool ok = got >= lo && got <= hi; if (ok) good++; else off++;
    md.AppendLine($"| {what} | {got.ToString(f)}{unit} | {lo.ToString(f)} 到 {hi.ToString(f)}{unit} | | {(ok ? "符合" : "**偏离**")} |");
    Console.WriteLine($"{(ok ? "  ok " : " OFF ")} {what}: {got.ToString(f)} in {lo.ToString(f)}..{hi.ToString(f)}{unit}");
}
Simulation Rolling(double x, double y, double ang, double v) { var s = new Simulation(); var b = s.Add(0, x, y); b.VX = v * Sin(ang); b.VY = v * Cos(ang); b.WX = -b.VY / R; b.WY = b.VX / R; return s; }
double Slip(Ball b) { double x = b.VX - R * b.WY, y = b.VY + R * b.WX; return Sqrt(x * x + y * y); }
double Speed(Ball b) => Sqrt(b.Speed2);

Head("球台与球的尺寸", "参考：斯诺克规则（playing area、置球点、球径），库边接触高度取 Mathavan 2010 的 7R/5。");
Row("台面长", 2 * H, 3.569, .013, " m"); Row("台面宽", 2 * W, 1.778, .013, " m"); Row("球径", 2000 * R, 52.5, .05, " mm", "0.00");
Row("开球线距底库", Table.Baulk + H, .737, .001, " m"); Row("D 区半径", Table.DRadius, .292, .001, " m"); Row("黑球点距顶库", H - Table.BlackY, .324, .001, " m"); Row("粉球点在蓝球与顶库正中", Table.PinkY, H / 2, .001, " m");
Row("库边接触高度", Table.NoseHeight * 1000, 36.75, .5, " mm", "0.00");
Range("角袋最窄处", (Sqrt(2) * (Table.CornerGap + Table.CornerJaw) - 2 * Table.CornerJaw) * 1000, 83, 89, " mm", "0.0");
double dg = Table.MiddleJaw - .012, fall = 2 * (Table.MiddleGap - Sqrt(Table.MiddleJaw * Table.MiddleJaw - dg * dg)) * 1000; Range("中袋落袋处开口", fall, 98, 114, " mm", "0.0");

Head("台呢", "参考：Mathavan 等 2009、2014，高速摄像实测斯诺克台。");
{ var s = Rolling(0, -1, 0, 1); s.Step(.5); Row("滚动减速度", (1 - s.Cue.VY) / .5, .125, .002, " m/s²"); }
{ var s = new Simulation(); s.Add(0, 0, -1.5).VY = 2; s.Step(.1); Range("滑动减速度", (2 - s.Cue.VY) / .1, 1.75, 2.40, " m/s²"); }
{ var s = new Simulation(); s.Add(0, 0, -1.5).VY = 2; while (Slip(s.Cue) > 1e-9) s.Step(Hz); Row("滑动转为滚动时剩余速度比", s.Cue.VY / 2, 5.0 / 7, .004); }
{ var s = Rolling(0, -1, 0, 1); s.Cue.WZ = 60; s.Step(1); Row("侧旋衰减", 60 - s.Cue.WZ, 22, .5, " rad/s²", "0.0"); }
{ var s = Rolling(0, -H + R, 0, .9375); double t = 0; while (s.Moving && s.Cue.Y < H - R - 1e-6 && t < 20) { s.Step(Hz); t += Hz; } Row("刚好滚满一个台长所用时间", t, 7.5, .5, " s", "0.0"); }

Head("球与球：实测斜碰", "参考：Mathavan 等 2009 表 I。滚动的白球以给定角度碰静止球，比较两球重新滚动后的速度。第一行连论文自己的理论值（0.932）也偏离实测，属于测量离群点。");
foreach (var (v, a, c, o) in new[] { (1.539, 33.83, .816, .836), (1.032, 26.36, .520, .629), (1.364, 40.52, .925, .700), (1.731, 46.50, 1.275, .787), (.942, 18.05, .365, .581) })
{
    var s = Rolling(-2 * R * Sin(a * Deg), -2 * R * Cos(a * Deg) - .002, 0, v); s.Add(1, 0, 0); while (s.First == null) s.Step(Hz);
    double cs = 0, os = 0; while (cs == 0 || os == 0) { s.Step(Hz); if (cs == 0 && Slip(s.Cue) < 1e-6) cs = Speed(s.Cue); if (os == 0 && Slip(s.Balls[1]) < 1e-6) os = Speed(s.Balls[1]); }
    Row($"{v} m/s，切角 {a:0.0}°，白球", cs, c, .055 * v, " m/s"); Row($"{v} m/s，切角 {a:0.0}°，目标球", os, o, .055 * v, " m/s");
}

Head("球与球：角度规律", "参考：Alciatore（台球通用物理）。");
double Deflect(double cut) { var s = Rolling(-2 * R * Sin(cut * Deg), -2 * R * Cos(cut * Deg) - .002, 0, 1.6); s.Add(1, 0, 0); while (s.First == null) s.Step(Hz); while (Slip(s.Cue) > 1e-6) s.Step(Hz); return Abs(Atan2(s.Cue.VX, s.Cue.VY)) / Deg; }
Row("滚动白球打半球，偏转角", Deflect(30), 33.7, 1.5, "°", "0.0"); Row("滚动白球打 1/4 球，偏转角", Deflect(48.6), 27, 3, "°", "0.0"); Row("滚动白球打 3/4 球，偏转角", Deflect(14.5), 27, 3, "°", "0.0");
{ var s = new Simulation(); s.Add(0, -R, -2 * R * Cos(30 * Deg) - .0005).VY = 2; s.Add(1, 0, 0); while (s.First == null) s.Step(Hz / 10); var a = s.Cue; var b = s.Balls[1]; double ang = Acos((a.VX * b.VX + a.VY * b.VY) / Speed(a) / Speed(b)) / Deg; Range("定杆击球后两球分离角（90° 定律）", ang, 84, 90, "°", "0.0"); }
double Throw(double cut, double v) { var s = new Simulation(); s.Add(0, -2 * R * Sin(cut * Deg), -2 * R * Cos(cut * Deg) - .0005).VY = v; s.Add(1, 0, 0); while (s.First == null) s.Step(Hz / 10); return cut - Abs(Atan2(s.First.OutX, s.First.OutY)) / Deg; }
Range("慢速定杆半球的摩擦带偏", Throw(30, .5), 2.5, 5.5, "°", "0.0"); Range("快速定杆半球的摩擦带偏", Throw(30, 3), 1, 3.5, "°", "0.0");

Head("库边：垂直反弹", "参考：Mathavan 等 2009 的实测拟合曲线（滚动球、无侧旋、0.28 到 3.5 m/s）。数值为反弹速度与来球速度之比。");
double Bounce(double v, double extra = 1, double side = 0, double ang = 0) { var s = Rolling(-.3 * Sign(ang), H - R - .002 / Max(.2, Cos(ang)) * 1, ang, v); s.Cue.WX *= extra; s.Cue.WY *= extra; s.Cue.WZ = side * v / R; while (s.Rails == 0) s.Step(Hz / 10); last = Atan2(s.Cue.VX, -s.Cue.VY) / Deg; return Speed(s.Cue) / v; }
foreach (double v in new[] { .5, 1, 1.5, 2, 2.5, 3, 3.5 }) Row($"{v:0.0} m/s", Bounce(v), -.0877 * v + 1.131 - .0953 / v, .025);

Head("库边：旋转与角度", "参考：Mathavan 等 2010 的结论，以及 Alciatore 对反弹后损失的估计。");
Row("上旋加倍（2V/R），垂直 1 m/s：反弹速度比", Bounce(1, 2), 1, .08);
{ double min = 9, at = 0; for (double a = 0; a < 80; a += 5) { double q = Bounce(1, 1, 0, a * Deg); if (q < min) { min = q; at = 90 - a; } } Range("速度损失最大的入射角（与库边夹角）", at, 30, 55, "°", "0"); }
{ double lo = 99, hi = -99; foreach (double v in new[] { .8, 1.5, 2.5 }) { Bounce(v, 1, 0, 45 * Deg); lo = Min(lo, last); hi = Max(hi, last); } Range("不同力度下 45° 反弹角的变化", hi - lo, 0, 4, "°", "0.0"); }
{ double plain = Bounce(1.5, 1, 0, 30 * Deg), a0 = last; Bounce(1.5, 1, 1, 30 * Deg); double run = last; Bounce(1.5, 1, -1, 30 * Deg); Range("顺塞使反弹角变大", run - a0, 3, 40, "°", "0.0"); Range("反塞使反弹角变小", a0 - last, 1, 40, "°", "0.0"); }
{ var s = Rolling(0, H - R - .01, 0, 1.5); while (s.Rails == 0) s.Step(Hz); while (Slip(s.Cue) > 1e-6) s.Step(Hz); Row("垂直碰库并重新滚动后剩余速度比", Speed(s.Cue) / 1.5, .55, .07); }

Head("整台表现", "台长数的参考值由实测滚动阻力与反弹曲线推出，是上限，因为没有计入每次碰库后的滑动损失。");
double Lengths(double v) { var s = Rolling(0, -H + R + .01, 0, v); double d = 0, p = s.Cue.Y; while (s.Moving) { s.Step(Hz); d += Abs(s.Cue.Y - p); p = s.Cue.Y; } return d / (2 * (H - R)); }
Range("2 m/s 来回台长数", Lengths(2), 1.8, 3.7); Range("3.5 m/s 来回台长数", Lengths(3.5), 2.7, 6.2); Range("最大力度来回台长数", Lengths(7), 3.2, 5.5);
{ bool up = true; double p = 0; for (double v = .5; v <= 7.01; v += .25) { double l = Lengths(v); up &= l > p; p = l; } Range("越用力走得越远（1 为是）", up ? 1 : 0, 1, 1, "", "0"); }
string head = $"# 物理验证报告\n\n由 `Tools/Validate` 自动生成。共 {good + off} 项，{good} 项符合，{off} 项偏离。\n\n参考来源：\n\n- Mathavan, Jackson, Parkin, Am. J. Phys. 77 (2009)；Proc. IMechE C (2010)；Sports Engineering (2014)，均为斯诺克球实测或拟合。数值取自论文的检索摘录，没有逐页核对原文。\n- Alciatore（drdavepoolinfo.com），多为 57 mm 美式球，规律通用，绝对值可能略有差异。\n- 斯诺克规则中的球台与球的规格。袋口没有公开的官方数值，采用爱好者测量的范围。\n\n没有可对照数据、因此未验证：3.5 m/s 以上的库边、台呢顺逆毛的偏移、跳球。\n";
var dir = new DirectoryInfo(AppContext.BaseDirectory); while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "QA"))) dir = dir.Parent;
if (dir != null) File.WriteAllText(Path.Combine(dir.FullName, "QA", "physics-report.md"), head + md);
Console.WriteLine($"\n{good} agree, {off} off"); return off;
partial class Program { static double last; }
