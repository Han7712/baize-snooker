using Godot;
using System;
using System.Linq;
using V = Godot.Vector2;
using static System.Math;

/// Drawn furniture: brass plates, slate plaques, key caps and a small set of line icons.
public partial class Hud
{
    static V Up(float a) => new(Mathf.Sin(a), -Mathf.Cos(a));

    void Lozenge(V at, float r, Color c, bool solid = false)
    {
        var p = new[] { at + new V(0, -r), at + new V(r * .8f, 0), at + new V(0, r), at + new V(-r * .8f, 0) };
        if (solid) DrawColoredPolygon(p, c); else DrawPolyline(p.Append(p[0]).ToArray(), c, 1.3f, true);
    }
    static V[] Cut(Rect2 r, float c)
    {
        var (a, b) = (r.Position, r.End);
        return new[] { new V(a.X + c, a.Y), new V(b.X - c, a.Y), new V(b.X, a.Y + c), new V(b.X, b.Y - c), new V(b.X - c, b.Y), new V(a.X + c, b.Y), new V(a.X, b.Y - c), new V(a.X, a.Y + c) };
    }
    void Outline(V[] p, Color c, float width = 1.2f) => DrawPolyline(p.Append(p[0]).ToArray(), c, width, true);

    /// Dark slate with a ruled brass edge, for anything that must be read over the table.
    void Plaque(Rect2 r, float a)
    {
        DrawColoredPolygon(Cut(r, 9), A(Slate, a * .86f)); Outline(Cut(r, 9), A(Brass, a * .55f)); Outline(Cut(r.Grow(-4), 7), A(Brass, a * .18f), 1);
    }

    /// A button: engraved brass when it is the main choice, ruled outline otherwise.
    void Plate(Rect2 r, string label, string key, string id, bool main, float a, int px = 17)
    {
        float q = Hover(id, r); var shape = Cut(r, 8);
        if (main)
        {
            DrawColoredPolygon(Cut(new Rect2(r.Position + new V(0, 3), r.Size), 8), new Color(0, 0, 0, .4f * a));
            var uv = shape.Select(p => new V((p.X - r.Position.X) / r.Size.X * Min(1, r.Size.X / 620), (p.Y - r.Position.Y) / r.Size.Y)).ToArray();
            DrawPolygon(shape, new[] { new Color(1.0f + .16f * q, 1.0f + .15f * q, 1.0f + .12f * q, a) }, uv, plate);
            Outline(shape, new Color(1, .93f, .72f, .75f * a), 1.2f); Outline(Cut(r.Grow(-5), 6), new Color(.20f, .12f, .03f, .5f * a), 1.1f);
        }
        else
        {
            DrawColoredPolygon(shape, new Color(0, 0, 0, (.34f + .10f * q) * a)); if (q > .01f) DrawColoredPolygon(shape, A(Brass, .13f * q * a));
            Outline(shape, A(Brass, a * (.50f + .5f * q)), 1.2f);
        }
        float total = Wide(label, px, main ? strong : text) + (key == "" ? 0 : 14 + Wide(key, px - 4)), x = r.GetCenter().X - total / 2, y = r.GetCenter().Y;
        if (main) T(x + 1, y + 1, label, px, new Color(1, .93f, .72f, .45f * a), 0, strong);
        T(x, y, label, px, main ? A(Ink, a) : A(Ivory.Lerp(Brass, q * .4f), a), 0, main ? strong : text);
        if (key != "") T(r.GetCenter().X + total / 2, y, key, px - 4, main ? A(Ink, .66f * a) : A(Faint, a), 1);
        areas.Add((r, id));
    }

    /// An old ivory key. Returns its width.
    float Key(V at, string s, int px, float a, float align = 0)
    {
        float wide = Max(Wide(s, px) + 15, px + 13), tall = px + 11; var r = new Rect2(at.X - wide * align, at.Y - tall / 2, wide, tall);
        DrawColoredPolygon(Cut(new Rect2(r.Position + new V(0, 2), r.Size), 4), new Color(0, 0, 0, .45f * a)); DrawColoredPolygon(Cut(r, 4), A(Main.C("d8ccb0"), a * .92f)); DrawColoredPolygon(Cut(r.Grow(-1.5f), 3), A(Main.C("efe6cf"), a * .92f));
        T(r.GetCenter().X, at.Y, s, px, A(Main.C("2a2118"), a), .5f, strong); return wide;
    }

    void Arrow(V a, V b, Color c, float head = 5)
    {
        var d = (b - a).Normalized(); var n = new V(-d.Y, d.X); Line(a, b, c, 1.4f); Line(b, b - d * head + n * head * .6f, c, 1.4f); Line(b, b - d * head - n * head * .6f, c, 1.4f);
    }
    void Eye(V at, float s, Color c)
    {
        V[] Lid(int k) => Enumerable.Range(0, 11).Select(i => at + new V(Mathf.Lerp(-s, s, i / 10f), k * s * .55f * Mathf.Sin(i / 10f * Mathf.Pi))).ToArray();
        DrawPolyline(Lid(-1), c, 1.2f, true); DrawPolyline(Lid(1), c, 1.2f, true); Disc(at, s * .28f, c);
    }
    /// Fingers on a trackpad and the way they move.
    void Fingers(V at, int n, bool across, Color c)
    {
        for (int i = 0; i < n; i++) { var p = at + new V((i - (n - 1) / 2f) * 9, 0); Disc(p, 3.4f, c); }
        float e = n * 4.5f + 7;
        if (across) { Arrow(at + new V(-e, 0), at + new V(-e - 13, 0), c, 4); Arrow(at + new V(e, 0), at + new V(e + 13, 0), c, 4); } else { Arrow(at + new V(0, -8), at + new V(0, -19), c, 4); Arrow(at + new V(0, 8), at + new V(0, 19), c, 4); }
    }

    /// s is the half-size.
    void Icon(string name, V at, float s, Color c)
    {
        float k = s / 15; float t = Max(1.1f, 1.4f * Mathf.Sqrt(k));
        switch (name)
        {
            case "rack":      // the triangle, six reds in it
                DrawPolyline(new[] { at + new V(0, -s * .98f), at + new V(s * .98f, s * .74f), at + new V(-s * .98f, s * .74f), at + new V(0, -s * .98f), at + new V(s * .98f, s * .74f) }, c, t, true);
                for (int row = 0; row < 3; row++) for (int j = 0; j <= row; j++) Disc(at + new V((j - row / 2f) * s * .46f, -s * .32f + row * s * .40f), s * .175f, c);
                break;
            case "line":      // line-up
                for (int i = 0; i < 5; i++) Ring(at + new V((i - 2) * s * .46f, (2 - i) * s * .34f), s * .17f, c, t); Disc(at + new V(s * .62f, s * .58f), s * .21f, c); break;
            case "fan":       // the six colours
                for (int i = 0; i < 6; i++) { float a = -1.15f + i * .46f; var p = at + new V(0, s * .62f) + Up(a) * s * 1.18f; Ring(p, s * .19f, c, t); Line(at + new V(0, s * .62f) + Up(a) * s * .34f, at + new V(0, s * .62f) + Up(a) * s * .88f, c, t * .8f); }
                break;
            case "cut":       // an angle
                Ring(at + new V(-s * .18f, s * .10f), s * .32f, c, t); Disc(at + new V(s * .30f, -s * .33f), s * .30f, c); Line(at + new V(-s * .18f, s * .98f), at + new V(-s * .18f, s * .46f), c, t); Arrow(at + new V(s * .52f, -s * .54f), at + new V(s * .98f, -s * .98f), c, s * .28f); break;
            case "hand":      // trackpad
                Outline(Cut(new Rect2(at - new V(s * .95f, s * .70f), new V(s * 1.9f, s * 1.4f)), s * .22f), c, t); Disc(at + new V(-s * .15f, 0), s * .13f, c); Disc(at + new V(s * .15f, 0), s * .13f, c); Arrow(at + new V(-s * .40f, 0), at + new V(-s * .74f, 0), c, s * .18f); Arrow(at + new V(s * .40f, 0), at + new V(s * .74f, 0), c, s * .18f); break;
            case "slider":    // the marking board
                for (int i = 0; i < 3; i++) { float y = at.Y + (i - 1) * s * .58f; Line(new V(at.X - s, y), new V(at.X + s, y), c, t); Lozenge(new V(at.X + new[] { -.35f, .45f, -.05f }[i] * s, y), s * .26f, c, true); }
                break;
            case "cup":       // honours
                DrawPolyline(new[] { at + new V(-s * .56f, -s * .86f), at + new V(s * .56f, -s * .86f), at + new V(s * .40f, -s * .02f), at + new V(0, s * .28f), at + new V(-s * .40f, -s * .02f), at + new V(-s * .56f, -s * .86f), at + new V(s * .56f, -s * .86f) }, c, t, true);
                DrawArc(at + new V(-s * .60f, -s * .48f), s * .27f, Mathf.Pi * .5f, Mathf.Pi * 1.5f, 12, c, t, true); DrawArc(at + new V(s * .60f, -s * .48f), s * .27f, -Mathf.Pi * .5f, Mathf.Pi * .5f, 12, c, t, true);
                Line(at + new V(0, s * .28f), at + new V(0, s * .66f), c, t); Line(at + new V(-s * .42f, s * .80f), at + new V(s * .42f, s * .80f), c, t * 1.6f); Lozenge(at + new V(0, -s * .44f), s * .19f, c, true); break;
            case "stand": Eye(at + new V(0, -s * .35f), s * .85f, c); Line(at + new V(-s, s * .85f), at + new V(s, s * .85f), c, t); break;
            case "down": Eye(at + new V(0, s * .10f), s * .85f, c); Line(at + new V(-s, s * .72f), at + new V(s, s * .72f), c, t); break;
        }
    }

    /// Rule with a lozenge in the middle.
    void Divider(V a, V b, float alpha)
    {
        var m = (a + b) / 2; var d = (b - a).Normalized() * 14; Line(a, m - d, A(Brass, alpha * .45f), 1.1f); Line(m + d, b, A(Brass, alpha * .45f), 1.1f); Lozenge(m, 5, A(Brass, alpha * .9f), true);
    }
}
