using System;
using System.Collections.Generic;
using static System.Math;

namespace Baize;

/// Cut geometry of a played shot next to the cut the nearest pocket needed.
public sealed class ShotReport
{
    public int Ball, Pocket;
    public double Hit, Need;            // signed offset of the object centre from the line, in ball diameters
    public double HitCut, NeedCut;      // degrees
    public double Throw;                // degrees the object ball left thicker than geometry
    public double OffMm;                // how far the contact line missed by, millimetres
    public bool Potted, Thick, WrongSide, Reachable;
    public double HitThickness => 1 - Abs(Hit);
    public double NeedThickness => 1 - Abs(Need);
}

public readonly record struct Option(int Ball, int Pocket, double Cut, double Score);

public static class Aim
{
    const double R = Table.R;

    /// Where to send an object ball lying at (bx,by): halfway between the two lines that
    /// just brush the jaws. Near a cushion that is well off the geometric corner.
    public static (double x, double y) Mouth(int p, double bx, double by)
    {
        var (x, y) = Table.Pockets[p];
        double sx = CopySign(1, x), sy = CopySign(1, y), ax, ay, cx, cy, jaw;
        if (y == 0) { jaw = Table.MiddleJaw; ax = cx = sx * (Table.W + jaw); ay = Table.MiddleGap; cy = -ay; }
        else
        {
            jaw = Table.CornerJaw;
            ax = sx * (Table.W + jaw); ay = sy * (Table.H - Table.CornerGap);
            cx = sx * (Table.W - Table.CornerGap); cy = sy * (Table.H + jaw);
        }
        double tx = x, ty = y;
        for (int i = 0; i < 3; i++)
        {
            double dx = tx - bx, dy = ty - by, d = Sqrt(dx * dx + dy * dy);
            if (d < .03) return (x, y);
            dx /= d; dy /= d;
            double nx = dy, ny = -dx;
            double a = (ax - bx) * nx + (ay - by) * ny, c = (cx - bx) * nx + (cy - by) * ny;
            double mid = (a + c) * .5;
            if (y != 0)
            {
                // Close to a cushion the far jaw feeds the ball in and the near jaw does not.
                double ux = Abs(dx), uy = Abs(dy), shallow = Atan2(Min(ux, uy), Max(ux, uy));
                double lean = .014 * Clamp((.62 - shallow) / .45, 0, 1);
                mid += uy > ux ? -Sign(nx * sx) * lean : -Sign(ny * sy) * lean;
            }
            tx = bx + dx * d + nx * mid; ty = by + dy * d + ny * mid;
        }
        return (tx, ty);
    }

    /// Is a ball-wide corridor from (x0,y0) to (x1,y1) free of other balls?
    public static bool Clear(Simulation sim, double x0, double y0, double x1, double y1, int a, int b, Func<int, bool> ignore = null)
    {
        double dx = x1 - x0, dy = y1 - y0, len = Sqrt(dx * dx + dy * dy);
        if (len < 1e-9) return true;
        dx /= len; dy /= len;
        foreach (var o in sim.Balls)
        {
            if (o.Potted || o.Id == a || o.Id == b || ignore != null && ignore(o.Id)) continue;
            double px = o.X - x0, py = o.Y - y0, along = Clamp(px * dx + py * dy, 0, len);
            if (Pow(px - dx * along, 2) + Pow(py - dy * along, 2) < 4 * R * R - 1e-9) return false;
        }
        return true;
    }

    /// Can the white reach the extreme edge (side -1 / +1) of a ball?
    public static bool EdgeOpen(Simulation sim, Ball white, Ball target, int side, Func<int, bool> ignore = null)
    {
        double dx = target.X - white.X, dy = target.Y - white.Y, d = Sqrt(dx * dx + dy * dy);
        if (d <= 2 * R + .001) return true;
        double a = Asin(Min(1, (2 * R - .0005) / d)) * side, c = Cos(a), s = Sin(a), reach = Sqrt(d * d - 4 * R * R);
        double ux = (dx * c - dy * s) / d, uy = (dx * s + dy * c) / d;
        return Clear(sim, white.X, white.Y, white.X + ux * reach, white.Y + uy * reach, 0, target.Id, ignore);
    }

    /// Pottable balls, easiest first. Only used to face the player somewhere useful.
    public static List<Option> Options(Simulation sim, Func<int, bool> isOn)
    {
        var list = new List<Option>();
        var w = sim.Cue;
        if (w.Potted) return list;
        foreach (var b in sim.Balls)
        {
            if (b.Potted || b.Id == 0 || !isOn(b.Id)) continue;
            for (int p = 0; p < 6; p++)
            {
                var (px, py) = Mouth(p, b.X, b.Y);
                double ox = px - b.X, oy = py - b.Y, od = Sqrt(ox * ox + oy * oy);
                if (od < 1e-6) continue;
                ox /= od; oy /= od;
                double gx = b.X - 2 * R * ox, gy = b.Y - 2 * R * oy;
                double cx = gx - w.X, cy = gy - w.Y, cd = Sqrt(cx * cx + cy * cy);
                if (cd < 1e-6) continue;
                double cos = (cx * ox + cy * oy) / cd;
                if (cos < .22) continue;
                // A middle pocket closes up quickly away from square.
                double square = Table.Pockets[p].Y == 0 ? Abs(ox) : 1;
                if (square < .62) continue;
                if (!Clear(sim, w.X, w.Y, gx, gy, 0, b.Id) || !Clear(sim, b.X, b.Y, px, py, 0, b.Id)) continue;
                double window = .019 * square * square / od * cos / (.35 + cd);
                list.Add(new Option(b.Id, p, Acos(Min(1, cos)) * 180 / PI, window * (1 + .03 * Table.Value(b.Id))));
            }
        }
        list.Sort((a, b) => b.Score.CompareTo(a.Score));
        return list;
    }

    /// Compare the contact that was made with the one a pocket needed.
    public static ShotReport Report(FirstContact f, double startX, double startY, bool potted, int pottedIn)
    {
        if (f == null) return null;
        int pocket = pottedIn;
        if (pocket < 0)
        {
            double best = -2;
            for (int p = 0; p < 6; p++)
            {
                var (x, y) = Mouth(p, f.BallX, f.BallY);
                double qx = x - f.BallX, qy = y - f.BallY, d = Sqrt(qx * qx + qy * qy);
                double dot = (qx * f.OutX + qy * f.OutY) / d;
                if (dot > best) { best = dot; pocket = p; }
            }
            if (best < .90) return null;   // nobody was trying to pot that
        }
        var (mx, my) = Mouth(pocket, f.BallX, f.BallY);
        double ox = mx - f.BallX, oy = my - f.BallY, od = Sqrt(ox * ox + oy * oy);
        ox /= od; oy /= od;
        double gx = f.BallX - 2 * R * ox - startX, gy = f.BallY - 2 * R * oy - startY, gd = Sqrt(gx * gx + gy * gy);
        gx /= gd; gy /= gd;
        static double Side(double dx, double dy, double x, double y) => (x * dy - y * dx) / (2 * R);
        double hit = Side(f.DirX, f.DirY, f.BallX - f.CueX, f.BallY - f.CueY);
        double need = Side(gx, gy, 2 * R * ox, 2 * R * oy);
        double geometric = Asin(Clamp(hit, -1, 1)) * 180 / PI;
        double left = Atan2(f.OutX * f.DirY - f.OutY * f.DirX, f.OutX * f.DirX + f.OutY * f.DirY) * 180 / PI;
        return new ShotReport
        {
            Ball = f.Id, Pocket = pocket, Hit = hit, Need = need,
            HitCut = Abs(geometric), NeedCut = Acos(Clamp(gx * ox + gy * oy, -1, 1)) * 180 / PI,
            Throw = (Abs(geometric) - Abs(left)), Potted = potted,
            OffMm = Abs(hit - need) * 2 * R * 1000,
            WrongSide = hit * need < 0 && Abs(hit - need) > .08, Thick = Abs(hit) < Abs(need),
            Reachable = gx * ox + gy * oy > .05
        };
    }
}
