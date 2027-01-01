using System;
using System.Collections.Generic;
using static System.Math;

namespace Baize;

/// SI units. X,Y in the cloth plane, Z is the offset from the resting centre height.
/// W components are angular velocity in the right-handed X,Y,Z basis.
public sealed class Ball
{
    public int Id;
    public double X, Y, Z, VX, VY, VZ, WX, WY, WZ;
    public bool Potted;
    public bool Falling { get; internal set; }
    public int Pocket = -1;
    internal bool Knocked, Netted;
    public bool Live => !Potted && !Falling;
    public double Speed2 => VX * VX + VY * VY;
}

public readonly struct Impact
{
    public readonly string Kind;
    public readonly double X, Y, Speed;
    public readonly int A, B;
    public Impact(string kind, double x, double y, double speed, int a, int b = -1)
    {
        Kind = kind; X = x; Y = y; Speed = speed; A = a; B = b;
    }
}

/// Geometry of the first ball the white touches. Used by the rules and shot analysis.
public sealed class FirstContact
{
    public int Id;
    public double CueX, CueY, BallX, BallY;   // centres at the instant of contact
    public double DirX, DirY;                 // cue-ball travel direction just before
    public double OutX, OutY, OutSpeed;       // object-ball direction and speed just after
}

public sealed class Simulation
{
    public const double R = Table.R, W = Table.W, H = Table.H;
    public const double Gravity = 9.81;

    // Measured on a snooker table with high-speed video: Mathavan, Jackson & Parkin,
    // Am. J. Phys. 77 (2009) and Sports Engineering (2014). Tools/Validate checks all of it.
    public const double SlideMu = 0.212, RollMu = 0.0127;
    const double SpinDecay = 22;
    const double Slide = SlideMu * Gravity, Roll = RollMu * Gravity;

    // Largest clean tip offset (fraction of R) and the matching spin-to-speed ratio 5/2*b/R.
    public const double TipLimit = 0.54;
    const double SpinGain = 2.5 * TipLimit;
    const double SquirtMax = 1.05 * PI / 180;   // slim ash shaft, 9.5 mm tip
    const double MassRatio = 0.27;              // ball / effective cue mass

    // Cushion, after Mathavan, Jackson & Parkin (2010): impulse integration with
    // simultaneous slip at the nose and at the cloth.
    static readonly double SinT = (Table.NoseHeight - R) / R, CosT = Sqrt(1 - SinT * SinT);
    const double CushionMu = 0.14, JawMu = 0.30;

    /// Contact restitution inside the impulse model, fitted so that a square rolling ball leaves at
    /// the measured speed from 0.5 to 3.5 m/s (rms 1 %). Faster than that nobody has published data,
    /// so it falls off gently and a harder shot always still travels further.
    static double CushionReturn(double v) => v <= 3.5 ? .96 + .05 * v - .024 * v * v - .085 * Exp(-v / .33) : Max(.60, .841 - .030 * (v - 3.5));
    const int CushionSteps = 48;

    public const double Tick = 1.0 / 480;
    const double Diameter = 2 * R;

    public readonly List<Ball> Balls = new(22);
    public readonly List<Impact> Events = new(32);
    public readonly List<int> PottedOrder = new();
    public FirstContact First { get; private set; }
    public int Rails { get; private set; }
    readonly Dictionary<(int, int), double> lastHit = new();
    double clock;

    public bool Moving
    {
        get
        {
            foreach (var b in Balls)
                if (!b.Potted && (b.Falling || b.Speed2 > 0 || b.WX != 0 || b.WY != 0)) return true;
            return false;
        }
    }

    public Ball Cue => Balls[0];
    public Ball Find(int id)
    {
        foreach (var b in Balls) if (b.Id == id) return b;
        return null;
    }
    public Ball Add(int id, double x, double y)
    {
        var b = new Ball { Id = id, X = x, Y = y };
        Balls.Add(b);
        return b;
    }

    /// A cue travelling at the same speed moves the ball less when it strikes off centre,
    /// because part of the blow goes into spin.
    public static double BallSpeed(double cueSpeed, double top, double side)
    {
        double o2 = Min(1, top * top + side * side) * TipLimit * TipLimit;
        return cueSpeed * (1 + MassRatio) / (1 + MassRatio + 2.5 * o2);
    }

    /// speed: speed given to the white. top/side in the unit circle (right side positive).
    /// elevation: butt angle in radians. With side it bends the path (swerve).
    public void Strike(double dx, double dy, double speed, double top, double side, double elevation = 0)
    {
        double length = Sqrt(dx * dx + dy * dy);
        if (length < 1e-9 || speed <= 0 || Moving) return;
        dx /= length; dy /= length;
        var b = Find(0);
        if (b == null || !b.Live) return;
        double off = Sqrt(top * top + side * side);
        if (off > 1) { top /= off; side /= off; }
        double gain = SpinGain * speed / R, cos = Cos(elevation), sin = Sin(elevation);
        // Angular impulse r x J for a tip at (side, top) in the plane normal to the cue.
        b.WX = gain * (side * sin * dx - top * dy);
        b.WY = gain * (side * sin * dy + top * dx);
        b.WZ = gain * side * cos;
        // The shaft is pushed aside by off-centre contact: right side squirts left.
        double a = side * SquirtMax, ca = Cos(a), sa = Sin(a);
        b.VX = speed * cos * (dx * ca - dy * sa);
        b.VY = speed * cos * (dx * sa + dy * ca);
        lastHit.Clear(); PottedOrder.Clear(); First = null; Rails = 0;
        Events.Add(new Impact("cue", b.X - R * dx, b.Y - R * dy, speed, b.Id));
    }

    public void Step(double dt)
    {
        while (dt > 1e-12)
        {
            double h = dt >= Tick - 1e-12 ? Tick : dt;
            foreach (var b in Balls)
            {
                if (b.Falling) Fall(b, h);
                else if (b.Live) Cloth(b, h * .5);
            }
            Sweep(h);
            foreach (var b in Balls)
                if (b.Live) Cloth(b, h * .5);
            clock += h;
            dt -= h;
        }
        // A ball spinning on its own vertical axis must not hold up the next shot.
        if (!Moving) foreach (var b in Balls) b.WZ = 0;
    }

    static void Cloth(Ball b, double dt)
    {
        if (b.WZ != 0) b.WZ = CopySign(Max(0, Abs(b.WZ) - SpinDecay * dt), b.WZ);
        if (b.Speed2 == 0 && b.WX == 0 && b.WY == 0) return;
        // Velocity of the point touching the cloth. Coulomb friction acts against it.
        double ux = b.VX - R * b.WY, uy = b.VY + R * b.WX;
        double slip = Sqrt(ux * ux + uy * uy);
        if (slip > 1e-10)
        {
            double timeToRoll = slip / (3.5 * Slide);
            double j = -Slide * Min(dt, timeToRoll) / slip;
            b.VX += j * ux; b.VY += j * uy;
            b.WX += 2.5 / R * j * uy; b.WY -= 2.5 / R * j * ux;
            if (timeToRoll > dt) return;
            dt -= timeToRoll;
        }
        double speed = Sqrt(b.Speed2), loss = Roll * dt;
        double f = speed <= loss ? 0 : 1 - loss / speed;
        b.VX *= f; b.VY *= f;
        b.WX = -b.VY / R; b.WY = b.VX / R;
    }

    // First positive root of |p + vt|^2 = radius^2, only when closing.
    static double Circle(double x, double y, double vx, double vy, double radius, double limit)
    {
        double approach = -(x * vx + y * vy);
        if (approach < 1e-10) return double.PositiveInfinity;
        double c = x * x + y * y - radius * radius;
        if (c <= 0) return 0;
        if (c > 2 * approach * limit) return double.PositiveInfinity;
        double disc = approach * approach - (vx * vx + vy * vy) * c;
        return disc > 0 ? c / (approach + Sqrt(disc)) : double.PositiveInfinity;
    }

    struct Contact
    {
        public double Time, NX, NY;
        public int A, B;
        public bool IsJaw;
        void Wall(int i, double t, double nx, double ny, bool curved)
        {
            if (t > Time) return;
            Time = Max(0, t); A = i; B = -1; NX = nx; NY = ny; IsJaw = curved;
        }
        void Arc(int i, Ball b, double x, double y, double jaw)
        {
            double px = b.X - x, py = b.Y - y;
            double t = Circle(px, py, b.VX, b.VY, jaw + R, Time);
            if (t > Time) return;
            px += b.VX * t; py += b.VY * t;
            double d = Sqrt(px * px + py * py);
            if (d > 1e-8) Wall(i, t, px / d, py / d, true);
        }
        public void CheckTable(int i, Ball b)
        {
            double ax = Abs(b.X), ay = Abs(b.Y);
            double sx = CopySign(1, b.X), sy = CopySign(1, b.Y);
            if (ax + Abs(b.VX) * Time >= W - R)
            {
                if (b.VX * sx > 1e-9)
                {
                    double t = (W - R - ax) / (b.VX * sx);
                    double y = Abs(b.Y + t * b.VY);
                    if (t >= -1e-6 && y >= Table.MiddleGap && y <= H - Table.CornerGap) Wall(i, t, -sx, 0, false);
                }
                Arc(i, b, sx * (W + Table.CornerJaw), sy * (H - Table.CornerGap), Table.CornerJaw);
                Arc(i, b, sx * (W + Table.MiddleJaw), sy * Table.MiddleGap, Table.MiddleJaw);
                if (ay < .05) Arc(i, b, sx * (W + Table.MiddleJaw), -sy * Table.MiddleGap, Table.MiddleJaw);
            }
            if (ay + Abs(b.VY) * Time >= H - R)
            {
                if (b.VY * sy > 1e-9)
                {
                    double t = (H - R - ay) / (b.VY * sy);
                    if (t >= -1e-6 && Abs(b.X + t * b.VX) <= W - Table.CornerGap) Wall(i, t, 0, -sy, false);
                }
                Arc(i, b, sx * (W - Table.CornerGap), sy * (H + Table.CornerJaw), Table.CornerJaw);
            }
        }
    }

    void Sweep(double dt)
    {
        double remaining = dt;
        for (int iter = 0; remaining > 1e-12 && iter < 160; iter++)
        {
            Contact hit = new() { Time = remaining, A = -1, B = -1 };
            for (int i = 0; i < Balls.Count; ++i)
            {
                Ball a = Balls[i];
                if (!a.Live) continue;
                if (a.Speed2 > 0) hit.CheckTable(i, a);
                for (int k = i + 1; k < Balls.Count; ++k)
                {
                    Ball b = Balls[k];
                    if (!b.Live || (a.Speed2 == 0 && b.Speed2 == 0)) continue;
                    double t = Circle(b.X - a.X, b.Y - a.Y, b.VX - a.VX, b.VY - a.VY, Diameter, hit.Time);
                    if (t <= hit.Time) { hit.A = i; hit.B = k; hit.Time = t; }
                }
            }
            if (hit.Time > 0)
            {
                foreach (var b in Balls)
                {
                    if (!b.Live || b.Speed2 == 0) continue;
                    b.X += b.VX * hit.Time; b.Y += b.VY * hit.Time;
                    CheckPocket(b);
                }
                remaining -= hit.Time;
            }
            if (hit.A < 0) break;
            Ball first = Balls[hit.A];
            if (!first.Live) continue;
            if (hit.B < 0) Bounce(first, hit.NX, hit.NY, hit.IsJaw);
            else if (Balls[hit.B].Live) Collide(first, Balls[hit.B]);
        }
    }

    void Sound(string kind, double x, double y, double speed, int a, int b = -1)
    {
        if (speed < .012) return;
        var pair = (a, b);
        if (lastHit.TryGetValue(pair, out double last) && clock - last < .014) return;
        lastHit[pair] = clock;
        Events.Add(new Impact(kind, x, y, speed, a, b));
    }

    void Collide(Ball a, Ball b)
    {
        double nx = b.X - a.X, ny = b.Y - a.Y;
        double d = Sqrt(nx * nx + ny * ny);
        if (d < 1e-10) return;
        nx /= d; ny /= d;
        double tx = -ny, ty = nx;
        double vx = b.VX - a.VX, vy = b.VY - a.VY;
        double impact = -(nx * vx + ny * vy);
        if (impact <= 0) return;
        bool opening = First == null && (a.Id == 0 || b.Id == 0);
        Ball white = a.Id == 0 ? a : b, other = a.Id == 0 ? b : a;
        double inX = white.VX, inY = white.VY;

        // Restitution and friction sit between Marlow's values and the video measurements, and
        // reproduce the five measured oblique shots best. Fades near rest so a pinched ball does not chatter.
        double restitution = .95 * Min(1, impact / .012);
        double jn = .5 * (1 + restitution) * impact;
        // Tangential friction gives cut- and spin-induced throw. The coefficient falls with
        // surface speed (form from Marlow / Alciatore, scaled for clean, polished balls).
        double slipT = vx * tx + vy * ty - R * (a.WZ + b.WZ);
        double slipZ = R * ((a.WX + b.WX) * tx + (a.WY + b.WY) * ty);
        double surface = Sqrt(slipT * slipT + slipZ * slipZ);
        double jt = -slipT / 7, jz = -slipZ / 5;
        double mag = Sqrt(jt * jt + jz * jz);
        double maxFriction = (.045 + .035 * Exp(-1.09 * surface)) * jn;
        if (mag > maxFriction) { jt *= maxFriction / mag; jz *= maxFriction / mag; }
        double jx = jn * nx + jt * tx, jy = jn * ny + jt * ty;
        a.VX -= jx; a.VY -= jy; b.VX += jx; b.VY += jy;
        double dw = 2.5 / R * jz;
        a.WX += dw * tx; a.WY += dw * ty; b.WX += dw * tx; b.WY += dw * ty;
        a.WZ -= 2.5 / R * jt; b.WZ -= 2.5 / R * jt;

        if (opening)
        {
            double v = Sqrt(inX * inX + inY * inY), o = Sqrt(other.Speed2);
            First = new FirstContact
            {
                Id = other.Id, CueX = white.X, CueY = white.Y, BallX = other.X, BallY = other.Y,
                DirX = v > 0 ? inX / v : 0, DirY = v > 0 ? inY / v : 0,
                OutX = o > 0 ? other.VX / o : 0, OutY = o > 0 ? other.VY / o : 0, OutSpeed = o
            };
        }
        Sound("ball", (a.X + b.X) * .5, (a.Y + b.Y) * .5, impact, a.Id, b.Id);
    }

    void Bounce(Ball b, double nx, double ny, bool curved)
    {
        double impact = -(b.VX * nx + b.VY * ny);
        if (impact <= 0) return;
        if (!curved)
        {
            if (nx != 0) b.X = -nx * (W - R);
            if (ny != 0) b.Y = -ny * (H - R);
        }
        // Local frame: y into the rubber, x along it, z up.
        double tx = -ny, ty = nx;
        double vx = b.VX * tx + b.VY * ty, vy = impact;
        double wx = b.WX * tx + b.WY * ty, wy = -(b.WX * nx + b.WY * ny), wz = b.WZ;
        // Rubber returns most of the work at low speed and less as it bottoms out.
        // The jaws are short and backed by wood, so they are deader.
        double e = (curved ? .85 - .012 * Min(6, impact) : CushionReturn(impact)) * Min(1, impact / .045);
        double dP = impact / (CushionSteps * CosT), work = 0;
        bool compress = true;
        for (int i = 0; i < CushionSteps * 4; i++)
        {
            double sx = vx + R * (wy * SinT - wz * CosT), sy = R * wx - vy * SinT;
            double cx = vx - R * wy, cy = vy + R * wx;
            double s = Sqrt(sx * sx + sy * sy), c = Sqrt(cx * cx + cy * cy);
            // Friction can stop slip at a contact within a step but never reverse it.
            double f = s > 1e-12 ? Min((curved ? JawMu : CushionMu) * dP, s / 3.5) / s : 0;
            double press = Max(0, SinT * dP + f * sy * CosT);
            double g = c > 1e-12 ? Min(SlideMu * press, c / 3.5) / c : 0;
            double before = vy;
            vx -= f * sx + g * cx;
            vy += -CosT * dP + f * sy * SinT - g * cy;
            wx -= 2.5 / R * (f * sy + g * cy);
            wy += 2.5 / R * (-f * sx * SinT + g * cx);
            wz += 2.5 / R * f * sx * CosT;
            double w = .5 * (before + vy) * CosT * dP;
            if (compress)
            {
                work += Max(0, w);
                if (vy <= 0) { compress = false; work *= e * e; }
            }
            else if ((work += w) <= 0) break;
        }
        b.VX = vx * tx - vy * nx; b.VY = vx * ty - vy * ny;
        b.WX = wx * tx - wy * nx; b.WY = wx * ty - wy * ny; b.WZ = wz;
        if (!curved) Rails++;
        Sound(curved ? "jaw" : "rail", b.X - R * nx, b.Y - R * ny, impact, b.Id);
    }

    static (double x, double y, double radius, double lx, double ly, double back) Hole(int p)
    {
        var (x, y) = Table.Pockets[p];
        return y == 0
            ? (x + CopySign(Table.MiddleDropOut, x), 0, Table.MiddleDrop, x, 0, Table.MiddleBack)
            : (x + CopySign(Table.CornerDropOut, x), y + CopySign(Table.CornerDropOut, y), Table.CornerDrop, x, y, Table.CornerBack);
    }

    static void CheckPocket(Ball b)
    {
        if (Abs(b.X) < W - .05 && Abs(b.Y) < H - .05) return;
        int p = (b.X > 0 ? 1 : 0) + (b.Y < -H * .5 ? 0 : b.Y > H * .5 ? 4 : 2);
        var (x, y, r, _, _, _) = Hole(p);
        double dx = b.X - x, dy = b.Y - y;
        // Past the edge of the slate, or carried off the bed entirely by a hard shot.
        if (dx * dx + dy * dy < r * r || Abs(b.X) > W + .031 || Abs(b.Y) > H + .031)
        {
            b.Falling = true; b.Pocket = p; b.Z = b.VZ = 0; b.Knocked = b.Netted = false;
        }
    }

    // Three-dimensional drop. The ball tips over the slate edge, rattles against the jaws
    // and the leather, and can still climb out while it is high enough.
    void Fall(Ball b, double dt)
    {
        var (px, py, r, lx, ly, back) = Hole(b.Pocket);
        const int sub = 2;
        dt /= sub;
        for (int n = 0; n < sub; n++)
        {
            b.VZ -= Gravity * dt;
            b.X += b.VX * dt; b.Y += b.VY * dt; b.Z += b.VZ * dt;

            double dx = b.X - px, dy = b.Y - py, d = Sqrt(dx * dx + dy * dy) + 1e-12;
            double inside = r - d;              // horizontal distance past the edge
            double ix = -dx / d, iy = -dy / d;  // towards the middle of the hole
            bool bedSide = Abs(b.X) < W + .031 && Abs(b.Y) < H + .031;
            if (bedSide && inside <= 0)
            {
                if (b.Z > -.0045) { b.Falling = false; b.Pocket = -1; b.Z = b.VZ = 0; return; }
                double vn = b.VX * ix + b.VY * iy;
                if (vn < 0) { b.VX -= 1.35 * vn * ix; b.VY -= 1.35 * vn * iy; }
                b.X += ix * (1e-5 - inside); b.Y += iy * (1e-5 - inside);
            }
            else if (bedSide && inside < R && b.Z > -R)
            {
                // Resting on the lip: support acts from the edge towards the ball centre.
                double up = Sqrt(R * R - inside * inside), h = b.Z + R;
                if (h < up)
                {
                    double qx = inside / R, qz = up / R;
                    double vn = (b.VX * ix + b.VY * iy) * qx + b.VZ * qz;
                    if (vn < 0) { b.VX -= vn * qx * ix; b.VY -= vn * qx * iy; b.VZ -= vn * qz; }
                    b.Z = up - R;
                }
            }
            if (b.Z > -.030)
            {
                double sx = CopySign(1, lx), sy = CopySign(1, ly);
                if (ly == 0)
                {
                    Jaw(b, sx * (W + Table.MiddleJaw), Table.MiddleGap, Table.MiddleJaw);
                    Jaw(b, sx * (W + Table.MiddleJaw), -Table.MiddleGap, Table.MiddleJaw);
                }
                else
                {
                    Jaw(b, sx * (W + Table.CornerJaw), sy * (H - Table.CornerGap), Table.CornerJaw);
                    Jaw(b, sx * (W - Table.CornerGap), sy * (H + Table.CornerJaw), Table.CornerJaw);
                }
            }
            // Leather back. It leans over the ball, so a firm pot is driven downwards.
            double bx = b.X - lx, by = b.Y - ly, bd = Sqrt(bx * bx + by * by), limit = back - R;
            if (bd > limit)
            {
                double ox = bx / bd, oy = by / bd, vn = b.VX * ox + b.VY * oy;
                b.X = lx + ox * limit; b.Y = ly + oy * limit;
                if (vn > 0)
                {
                    b.VX -= 1.22 * vn * ox; b.VY -= 1.22 * vn * oy;
                    b.VX *= .8; b.VY *= .8;
                    b.VZ -= .38 * vn;
                    if (!b.Knocked && vn > .15) { b.Knocked = true; Events.Add(new Impact("drop", b.X, b.Y, vn, b.Id)); }
                }
            }
            if (b.Z < -R)
            {
                if (!PottedOrder.Contains(b.Id))
                {
                    PottedOrder.Add(b.Id);
                    if (!b.Knocked) { b.Knocked = true; Events.Add(new Impact("drop", b.X, b.Y, Max(.3, Sqrt(b.Speed2)), b.Id)); }
                }
                double k = Exp(-dt * 16);
                b.VX *= k; b.VY *= k; b.WX *= k; b.WY *= k;
            }
            if (b.Z < -.135 && !b.Netted)
            {
                b.Netted = true; b.VZ *= .25;
                Events.Add(new Impact("net", b.X, b.Y, Sqrt(b.VZ * b.VZ * 16 + b.Speed2), b.Id));
            }
            if (b.Z < -.21)
            {
                b.Potted = true; b.Falling = false;
                b.WX = b.WY = b.WZ = b.VX = b.VY = b.VZ = 0;
                return;
            }
        }
    }

    void Jaw(Ball b, double x, double y, double jaw)
    {
        double dx = b.X - x, dy = b.Y - y, d = Sqrt(dx * dx + dy * dy);
        if (d >= jaw + R) return;
        dx /= d; dy /= d;
        b.X = x + dx * (jaw + R); b.Y = y + dy * (jaw + R);
        double vn = b.VX * dx + b.VY * dy;
        if (vn >= 0) return;
        b.VX -= 1.75 * vn * dx; b.VY -= 1.75 * vn * dy;
        b.VX *= .94; b.VY *= .94;
        Sound("jaw", b.X - R * dx, b.Y - R * dy, -vn, b.Id);
    }

    /// Lay a colour back on its spot, or the best free place the rules allow.
    public void Respot(int id)
    {
        var ball = Find(id);
        if (ball == null) return;
        ball.Potted = true; ball.Falling = false;
        bool Free(double x, double y)
        {
            foreach (var b in Balls)
                if (!b.Potted && b.Id != id && Pow(b.X - x, 2) + Pow(b.Y - y, 2) < Pow(Diameter + 1e-5, 2)) return false;
            return true;
        }
        var (sx, sy) = Table.Spot(id);
        if (!Free(sx, sy))
        {
            bool found = false;
            for (int other = 7; other >= 2 && !found; other--)
            {
                var (ox, oy) = Table.Spot(other);
                if (Free(ox, oy)) { (sx, sy) = (ox, oy); found = true; }
            }
            for (double y = sy; !found && y < H - R; y += .0005) if (Free(sx, y)) { sy = y; found = true; }
            for (double y = sy; !found && y > -H + R; y -= .0005) if (Free(sx, y)) { sy = y; found = true; }
        }
        ball.X = sx; ball.Y = sy; ball.Z = 0; ball.Pocket = -1;
        ball.VX = ball.VY = ball.VZ = ball.WX = ball.WY = ball.WZ = 0;
        ball.Potted = false;
    }
}
