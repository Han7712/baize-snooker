using Godot;
using System;

/// A viewpoint described the way a player moves: which ball I stand behind, which way
/// I face, how far back and how high. Interpolating these instead of raw positions makes
/// every transition walk round the table rather than cut through it.
public struct Pose
{
    public Vector3 Pivot;
    public float Yaw, Elev, Dist, Pitch, Fov;
}

public sealed class CameraRig
{
    public Pose Goal, Cur;
    public float Smooth = .34f;
    Pose mid, midVel, vel;      // two stages in series: eases away from rest as well as into it
    float lift, liftVel;

    public static Vector3 Forward(float yaw) => new(Mathf.Sin(yaw), 0, -Mathf.Cos(yaw));
    public static float Wrap(float a) => Mathf.PosMod(a + Mathf.Pi, Mathf.Tau) - Mathf.Pi;

    public void Snap() { Cur = mid = Goal; vel = midVel = default; lift = liftVel = 0; }

    /// Direct player input: moves view and goal together, so it never lags the hand.
    public void Turn(float d) { Goal.Yaw += d; mid.Yaw += d; Cur.Yaw += d; }

    static float Damp(float cur, float goal, ref float v, float time, float dt)
    {
        float w = 2 / Mathf.Max(.0001f, time), x = w * dt;
        float e = 1 / (1 + x + .48f * x * x + .235f * x * x * x);
        float d = cur - goal, t = (v + w * d) * dt;
        v = (v - w * t) * e;
        return goal + (d + t) * e;
    }

    static void Chase(ref Pose p, in Pose goal, ref Pose v, float t, float dt)
    {
        p.Pivot.X = Damp(p.Pivot.X, goal.Pivot.X, ref v.Pivot.X, t, dt);
        p.Pivot.Y = Damp(p.Pivot.Y, goal.Pivot.Y, ref v.Pivot.Y, t, dt);
        p.Pivot.Z = Damp(p.Pivot.Z, goal.Pivot.Z, ref v.Pivot.Z, t, dt);
        p.Yaw = Damp(p.Yaw, goal.Yaw, ref v.Yaw, t, dt);
        p.Elev = Damp(p.Elev, goal.Elev, ref v.Elev, t, dt);
        p.Dist = Damp(p.Dist, goal.Dist, ref v.Dist, t, dt);
        p.Pitch = Damp(p.Pitch, goal.Pitch, ref v.Pitch, t, dt);
        p.Fov = Damp(p.Fov, goal.Fov, ref v.Fov, t, dt);
    }

    public void Update(float dt)
    {
        // Shortest way round. Shift both stages together so a wrap never shows.
        float near = Goal.Yaw + Wrap(Cur.Yaw - Goal.Yaw);
        mid.Yaw += near - Cur.Yaw; Cur.Yaw = near;
        float far = Mathf.Abs(Cur.Yaw - Goal.Yaw);
        // Walking round to the other side takes longer than a small turn.
        float t = Smooth * (1 + 1.2f * Mathf.SmoothStep(.6f, 2.8f, far));
        Chase(ref mid, Goal, ref midVel, t * .52f, dt);
        Chase(ref Cur, mid, ref vel, t * .62f, dt);
        // Rise while turning far, as a player straightens up to walk.
        lift = Damp(lift, .30f * Mathf.SmoothStep(.5f, 2.2f, far) * (1 - Mathf.SmoothStep(.5f, 1f, Cur.Elev)), ref liftVel, .26f, dt);
    }

    public bool Settled => (Cur.Pivot - Goal.Pivot).Length() < .004f && Mathf.Abs(Cur.Dist - Goal.Dist) < .01f
        && Mathf.Abs(Cur.Elev - Goal.Elev) < .01f && Mathf.Abs(Wrap(Cur.Yaw - Goal.Yaw)) < .004f;

    /// Half-width and half-length of the open floor at a given eye height above the cloth.
    /// Low down the side tables and their lamps stand furthest out, then the seat backs, then the walls.
    public static Vector2 Free(float y) => y < .22f ? new(2.42f, 3.36f) : y < .48f ? new Vector2(2.42f, 3.36f).Lerp(new(3.52f, 4.46f), (y - .22f) / .26f) : new(3.52f, 4.46f);

    static float Fit(Vector3 pivot, Vector3 arm)
    {
        float fit = 1;
        for (int i = 0; i < 4; i++)
        {
            var eye = pivot + arm * fit; var room = Free(eye.Y); float k = 1;
            if (Mathf.Abs(eye.X) > room.X) k = Mathf.Min(k, (room.X - Mathf.Abs(pivot.X)) / Mathf.Max(.001f, Mathf.Abs(eye.X) - Mathf.Abs(pivot.X)));
            if (Mathf.Abs(eye.Z) > room.Y) k = Mathf.Min(k, (room.Y - Mathf.Abs(pivot.Z)) / Mathf.Max(.001f, Mathf.Abs(eye.Z) - Mathf.Abs(pivot.Z)));
            if (k >= 1) break;
            fit *= Mathf.Clamp(k, .2f, 1);
        }
        return fit;
    }

    public void Apply(Camera3D cam, float shake, float push)
    {
        float elev = Mathf.Min(1.55f, Cur.Elev + lift), pitch = Mathf.Min(1.55f, Cur.Pitch + lift * .9f);
        var f = Forward(Cur.Yaw);
        var arm = (-f * Mathf.Cos(elev) + Vector3.Up * Mathf.Sin(elev)) * Cur.Dist;
        float fit = Fit(Cur.Pivot, arm), fov = Cur.Fov;
        var eye = Cur.Pivot + arm * fit;
        // Pulled in by a wall: widen the lens so the framing stays the same.
        if (fit < .999f) fov = Mathf.Min(64, 2 * Mathf.RadToDeg(Mathf.Atan(Mathf.Tan(Mathf.DegToRad(fov / 2)) / fit)));
        cam.Basis = Basis.FromEuler(new Vector3(-pitch + shake, -Cur.Yaw, 0));
        cam.Position = eye;
        cam.Fov = Mathf.Clamp(fov - push, 8, 80);
    }
}
