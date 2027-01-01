using Baize;
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using V = Godot.Vector2;
using static System.Math;

/// Title and the walnut cabinet that holds the menus.
public partial class Hud
{
    static readonly (string name, string desc, string icon)[] Modes =
    {
        ("Full frame", "Fifteen reds and the colours. Chase your highest break.", "rack"),
        ("Line-up", "Reds in a row up the table. Learn the routes between balls.", "line"),
        ("Colours", "Yellow through to black, six balls in order.", "fan"),
        ("Angles", "One cut at a time, with the exact error after each shot.", "cut")
    };
    static readonly (string name, string icon)[] Tabs = { ("Play", "rack"), ("Settings", "slider"), ("Controls", "hand"), ("Honours", "cup") };

    void Title()
    {
        var g = Game; float x = 128, y = h * .5f - 250;
        T(x - 6, y, "BAIZE", 118, Ivory, 0, display, 18);
        float rule = Wide("BAIZE", 118, display, 18); Divider(new V(x, y + 82), new V(x + rule, y + 82), 1); Caps(x + rule / 2, y + 112, "Snooker club", 17, Mute, .5f);
        y += 176;
        void Item(string id, string name, string desc, string icon, bool first)
        {
            var r = new Rect2(x - 26, y, 720, 68); float q = Hover(id, r);
            if (q > .01f) { var p = Cut(r, 9); DrawColoredPolygon(p, new Color(0, 0, 0, .34f * q)); Outline(p, A(Brass, .6f * q)); }
            Icon(icon, new V(x + 14, y + 34), 15, A(Brass, .75f + .25f * q)); T(x + 52, y + 34, name, 30, first ? Brass.Lerp(Ivory, q * .5f) : Ivory, 0, display);
            if (q > .01f) T(x + 222 - 10 * (1 - q), y + 36, desc, 17, A(Ivory, q * .9f)); areas.Add((r, id)); y += 70;
        }
        bool open = g.opt.Unfinished >= 0;
        if (open) Item("resume", "Continue", $"Pick up the unfinished {Modes[g.opt.Unfinished].name.ToLower()}.", Modes[g.opt.Unfinished].icon, true);
        for (int i = 0; i < 4; i++) Item("mode" + i, Modes[i].name, Modes[i].desc, Modes[i].icon, i == 0 && !open);
        Icon("cup", new V(x + 14, h - 76), 13, A(Brass, .85f)); T(x + 52, h - 76, g.opt.Best[0] > 0 ? $"Highest break  {g.opt.Best[0]}" : "No breaks on the board yet", 18, Mute);
        T(w - 60, h - 76, "Drag to look round   ·   F full screen", 16, A(Faint, .95f), 1);
    }

    void Panel()
    {
        float e = 1 - Mathf.Pow(1 - panelT, 2);
        if (shownPanel == "over") { Over(e); return; }
        float pw = 1320, ph = 800, x = (w - pw) / 2, y = (h - ph) / 2 + 18 * (1 - e);
        DrawColoredPolygon(Cut(new Rect2(x + 6, y + 16, pw, ph), 6), new Color(0, 0, 0, .45f * e));
        DrawTextureRect(walnut, new Rect2(x, y, pw, ph), false, new Color(1, 1, 1, e)); areas.Add((new Rect2(x, y, pw, ph), "none"));
        for (int i = 0; i < 4; i++)
        {
            var r = new Rect2(x + 84, y + 176 + i * 116, 150, 104); float q = Hover("tab" + i, r); bool on = Tab == i; var c = on ? Brass : Mute.Lerp(Ivory, q);
            if (on) { DrawColoredPolygon(Cut(r, 9), new Color(0, 0, 0, .34f * e)); Outline(Cut(r, 9), A(Brass, e * .8f)); Lozenge(new V(r.End.X, r.GetCenter().Y), 6, A(Brass, e), true); }
            Icon(Tabs[i].icon, r.Position + new V(75, 42), 19 + q * 1.5f, A(c, e)); Caps(r.GetCenter().X, r.Position.Y + 82, Tabs[i].name, 13, A(c, e), .5f); areas.Add((r, "tab" + i));
        }
        Line(new V(x + 262, y + 120), new V(x + 262, y + ph - 120), A(Brass, e * .32f), 1.1f);
        float cx = x + 306, cw = pw - 306 - 96, top = y + 108;
        T(cx, top + 6, Tabs[Tab].name, 44, A(Ivory, e), 0, display); Line(new V(cx, top + 46), new V(cx + cw, top + 46), A(Brass, e * .5f), 1.1f); Lozenge(new V(cx + cw, top + 46), 4, A(Brass, e), true); Lozenge(new V(cx, top + 46), 4, A(Brass, e), true);
        switch (Tab) { case 0: PlayTab(cx, top + 74, cw, e); break; case 1: SettingsTab(cx, top + 78, cw, e); break; case 2: ControlsTab(cx, top + 82, cw, e); break; case 3: HonoursTab(cx, top + 78, cw, e); break; }
    }

    void PlayTab(float x, float y, float wide, float a)
    {
        var g = Game;
        Plate(new Rect2(x, y, wide, 62), "Back to the table", "Esc", "close", true, a, 20);
        float cw = (wide - 22) / 2, ch = 146;
        for (int i = 0; i < 4; i++)
        {
            var r = new Rect2(x + i % 2 * (cw + 22), y + 84 + i / 2 * (ch + 20), cw, ch); string id = "mode" + i; float q = Hover(id, r); bool now = g.frame.Mode == (Mode)i; var p = Cut(r, 11);
            DrawColoredPolygon(p, new Color(0, 0, 0, (.26f + .10f * q) * a)); if (q > .01f) DrawColoredPolygon(p, A(Brass, .09f * q * a)); Outline(p, A(Brass, a * (.38f + .6f * q))); Outline(Cut(r.Grow(-6), 8), A(Brass, a * (.12f + .2f * q)), 1);
            Icon(Modes[i].icon, new V(r.Position.X + 62, r.GetCenter().Y), 27, A(Brass, a * (.85f + .15f * q)));
            T(r.Position.X + 118, r.Position.Y + 46, Modes[i].name, 30, A(Ivory, a), 0, display); if (now) Caps(r.End.X - 24, r.Position.Y + 30, "Start again", 11, A(Brass, a), 1);
            Wrap(r.Position.X + 118, r.Position.Y + 82, Modes[i].desc, 16, A(Mute, a), cw - 142); areas.Add((r, id));
        }
        float by = y + 84 + 2 * (ch + 20) + 4, bw = 220;
        Plate(new Rect2(x, by, bw, 48), "Leave the table", "", "title", false, a); Plate(new Rect2(x + bw + 18, by, 130, 48), "Quit", "", "quit", false, a);
    }
    void Wrap(float x, float y, string s, int px, Color c, float wide)
    {
        string line = "";
        foreach (string word in s.Split(' ')) { string next = line == "" ? word : line + " " + word; if (Wide(next, px) > wide && line != "") { T(x, y, line, px, c); y += px * 1.45f; line = word; } else line = next; }
        T(x, y, line, px, c);
    }

    // ---- Settings, in the manner of the marking board on the wall -----------------------

    void Marker(float x, float y, float wide, string label, string value, string id, float t, string[] marks, float a)
    {
        T(x, y, label, 18, A(Ivory, a)); T(x + wide, y, value, 18, A(Brass, a), 1);
        var r = new Rect2(x, y + 20, wide, 46); float q = Hover(id, r), in_ = 26, run = wide - in_ * 2, px = x + in_ + run * t;
        DrawColoredPolygon(Cut(r, 5), A(Main.C("0a0f0f"), a * .92f)); Outline(Cut(r, 5), A(Brass, a * .55f));
        Line(new V(x + 10, r.End.Y - 13), new V(x + wide - 10, r.End.Y - 13), A(Brass, a * .75f), 2.2f);
        for (int i = 0; i < marks.Length; i++) { float mx = x + in_ + run * i / (marks.Length - 1); T(mx, r.Position.Y + 15, marks[i], 13, A(Ivory, a * (Abs(mx - px) < 20 ? 1 : .55f)), .5f); Line(new V(mx, r.End.Y - 18), new V(mx, r.End.Y - 13), A(Brass, a * .5f), 1); }
        // The brass slide that rides on the rail.
        var s = new Rect2(px - 8, r.End.Y - 24, 16, 22); DrawColoredPolygon(Cut(new Rect2(s.Position + new V(0, 2), s.Size), 4), new Color(0, 0, 0, .5f * a)); var shape = Cut(s.Grow(q), 4);
        DrawPolygon(shape, new[] { new Color(1.05f, 1.05f, 1.02f, a) }, shape.Select(p => new V(.1f + (p.X - s.Position.X) / 160, (p.Y - s.Position.Y) / 22)).ToArray(), plate); Outline(shape, new Color(1, .94f, .74f, .8f * a), 1); Line(new V(px, s.Position.Y + 5), new V(px, s.End.Y - 5), A(Ink, a * .7f), 1.4f);
        areas.Add((r, id)); if (slider == id) sliderBox = new Rect2(x + in_, r.Position.Y, run, r.Size.Y);
    }
    public void Grab(string id) { slider = id; var b = areas.First(z => z.id == id).box; sliderBox = new Rect2(b.Position.X + 26, b.Position.Y, b.Size.X - 52, b.Size.Y); }
    public void Slide(V at)
    {
        float t = Mathf.Clamp((at.X - sliderBox.Position.X) / sliderBox.Size.X, 0, 1); var o = Game.opt;
        if (slider == "slide_vol") o.Volume = t;
        if (slider == "slide_fine") o.Fine = Speed(t);
        if (slider == "slide_fast") o.Fast = Speed(t);
        if (slider == "slide_sight") { o.Sight = Mathf.Lerp(.70f, 1.70f, t); Game.SetView(); }
    }
    // 25 % to 400 %, with 100 % in the middle and equal steps feeling equal.
    static float Speed(float t) { float v = Mathf.Pow(2, Mathf.Lerp(-2, 2, t)); return Abs(v - 1) < .05f ? 1 : v; }
    static float SpeedAt(float v) => Mathf.Clamp((Mathf.Log(v) / Mathf.Log(2) + 2) / 4, 0, 1);

    /// A ball in a brass-rimmed groove: ivory on the left is off, red on the right is on.
    void Switch(float x, float y, float wide, string label, string key, string id, bool on, float a)
    {
        var r = new Rect2(x - 10, y - 23, wide + 20, 46); float q = Hover(id, r); slide.TryGetValue(id, out float s); s = slide[id] = To(s, on ? 1 : 0, 14);
        if (q > .01f) DrawColoredPolygon(Cut(r, 6), A(Brass, .08f * q * a));
        T(x, y, label, 18, A(Ivory, a)); if (key != "") Key(new V(x + Wide(label, 18) + 14, y), key, 12, a * .9f);
        float gx = x + wide - 62; var groove = new Rect2(gx, y - 14, 62, 28); DrawColoredPolygon(Cut(groove, 12), A(Main.C("080c0c"), a)); Outline(Cut(groove, 12), A(Brass, a * (.6f + .3f * s)), 1.5f);
        T(gx + 45 - 29 * s, y, on ? "on" : "off", 11, A(Faint, a * .9f), .5f); MiniBall(new V(gx + 15 + 32 * s, y), 10.5f, Main.C("e6dcc2").Lerp(Main.C(Main.Paint[1]), s), a);
        areas.Add((r, id));
    }

    void SettingsTab(float x, float y, float wide, float a)
    {
        var g = Game; var o = g.opt; float gap = 44, cw = (wide - gap) / 2, x2 = x + cw + gap; string[] speeds = { "¼", "½", "1", "2", "4" };
        Marker(x, y + 8, cw, "Two-finger aim", $"{o.Fine * 100:0} %", "slide_fine", SpeedAt(o.Fine), speeds, a);
        Marker(x2, y + 8, cw, "Three-finger turn", $"{o.Fast * 100:0} %", "slide_fast", SpeedAt(o.Fast), speeds, a);
        Marker(x, y + 104, cw, "Eye distance", $"{o.Sight:0.00} m", "slide_sight", (o.Sight - .70f) / 1f, new[] { ".7", ".95", "1.2", "1.45", "1.7" }, a);
        Marker(x2, y + 104, cw, "Volume", o.Volume < .01f ? "Muted" : $"{o.Volume * 100:0}", "slide_vol", o.Volume, new[] { "0", "25", "50", "75", "100" }, a);
        Divider(new V(x, y + 204), new V(x + wide, y + 204), a);
        Switch(x, y + 244, cw, "Contact report", "", "report", o.Report, a); Switch(x2, y + 244, cw, "Follow the balls", "", "follow", o.Follow, a);
        Switch(x, y + 298, cw, "Aiming guide", "G", "guide", o.Guide, a); Switch(x2, y + 298, cw, "Full screen", "F", "full", GetWindow().Mode == Window.ModeEnum.Fullscreen, a);
        Divider(new V(x, y + 346), new V(x + wide, y + 346), a);
        T(x, y + 388, "After a shot", 18, A(Ivory, a)); string[] after = { "Stand back", "Stay down", "Table view" }, icons = { "stand", "down", "rack" }; float sw = 196;
        for (int i = 0; i < 3; i++)
        {
            var r = new Rect2(x + wide - (3 - i) * (sw + 12) + 12, y + 362, sw, 52); float q = Hover("after" + i, r); bool on = o.After == i; var p = Cut(r, 8);
            DrawColoredPolygon(p, new Color(0, 0, 0, (on ? .45f : .2f) * a)); if (q > .01f) DrawColoredPolygon(p, A(Brass, .09f * q * a)); Outline(p, A(Brass, a * (on ? 1 : .32f + .3f * q)), on ? 1.6f : 1.1f);
            Icon(icons[i], r.Position + new V(32, 26), 11, A(on ? Brass : Mute, a)); T(r.Position.X + 58, r.GetCenter().Y, after[i], 17, A(on ? Ivory : Mute, a)); areas.Add((r, "after" + i));
        }
        T(x, y + 462, "The pointer stays hidden while you play. Move the mouse to bring it back.", 16, A(Faint, a));
    }

    void ControlsTab(float x, float y, float wide, float a)
    {
        float cw = (wide - 50) / 2, x2 = x + cw + 50;
        void Head(float hx, float hy, string s) { Caps(hx, hy, s, 14, A(Brass, a)); Line(new V(hx + Wide(s.ToUpperInvariant(), 14, text, 14 * .13f) + 14, hy), new V(hx + cw, hy), A(Brass, a * .28f), 1); }
        float Keys(float kx, float ky, string keys) { float q = kx; foreach (string k in keys.Split(' ')) q += Key(new V(q, ky), k, 13, a) + 5; return q; }
        void Row(float rx, ref float ry, string keys, string what) { Keys(rx, ry, keys); T(rx + 148, ry, what, 16, A(Mute, a)); ry += 35; }
        void Touch(ref float ry, int n, bool across, string what, string note) { Fingers(new V(x + 52, ry), n, across, A(Ivory, a)); T(x + 148, ry - 9, what, 17, A(Ivory, a)); T(x + 148, ry + 11, note, 14, A(Faint, a)); ry += 50; }
        float y1 = y, y2 = y;
        Head(x, y1, "Trackpad"); y1 += 42; Touch(ref y1, 2, true, "Fine aim", "No inertia. Only your fingers move the cue"); Touch(ref y1, 2, false, "Stand up or get down", "Moves your eye, never the aim"); Touch(ref y1, 3, true, "Swing round", "Turns the whole view quickly"); y1 += 4;
        Head(x, y1, "Cue"); y1 += 34; Row(x, ref y1, "Space", "Hold to draw back, let go to play"); Row(x, ref y1, "W A S D", "Top, left, screw, right"); Row(x, ref y1, "C", "Centre the tip"); Row(x, ref y1, "← →", "Nudge the aim, Shift for finer"); Row(x, ref y1, "Q E", "Turn to the next ball"); Row(x, ref y1, "Return", "Stand up or get down");
        Head(x2, y2, "Table view"); y2 += 34; Row(x2, ref y2, "Tab", "See the whole table"); Row(x2, ref y2, "Click", "Choose a ball, or mark the cloth"); Row(x2, ref y2, "Double", "Walk to that ball and get down"); y2 += 14;
        Head(x2, y2, "At any time"); y2 += 34; Row(x2, ref y2, "R", "Take the last shot back"); Row(x2, ref y2, "V", "Replay the contact slowly"); Row(x2, ref y2, "G", "Aiming guide"); Row(x2, ref y2, "P", "Place the white, or balls in Angles"); Row(x2, ref y2, "H", "Hide everything"); Row(x2, ref y2, "F", "Full screen"); Row(x2, ref y2, "Esc", "This cabinet");
    }

    void HonoursTab(float x, float y, float wide, float a)
    {
        var o = Game.opt; float lw = 330, x2 = x + lw + 50, rw = wide - lw - 50;
        // The big board: gold leaf on dark wood.
        var board = new Rect2(x, y, lw, 300); DrawColoredPolygon(Cut(board, 12), new Color(.09f, .04f, .02f, .72f * a)); Outline(Cut(board, 12), A(Brass, a * .8f), 1.4f); Outline(Cut(board.Grow(-7), 9), A(Brass, a * .25f), 1);
        Caps(board.GetCenter().X, y + 44, "Highest break", 14, A(Mute, a), .5f); T(board.GetCenter().X, y + 148, o.Best[0].ToString(), 148, A(Brass, a), .5f, display); Divider(new V(x + 60, y + 236), new V(x + lw - 60, y + 236), a);
        T(board.GetCenter().X, y + 264, o.Best[0] >= 100 ? "A century" : o.Best[0] >= 50 ? "A half century" : "Full frame", 17, A(Mute, a), .5f);
        void Entry(float ey, string label, string value)
        {
            T(x2, ey, label, 18, A(Ivory, a)); T(x2 + rw, ey, value, 24, A(Brass, a), 1, display); float from = x2 + Wide(label, 18) + 12, to = x2 + rw - Wide(value, 24, display) - 12;
            for (float q = from; q < to; q += 9) Disc(new V(q, ey + 5), 1, A(Dim, a * .9f));
        }
        string[][] rows = { new[] { "Centuries", o.Centuries.ToString() }, new[] { "Half centuries", o.Fifties.ToString() }, new[] { "Best line-up", o.Best[1].ToString() }, new[] { "Best colours", o.Best[2].ToString() }, new[] { "Frames finished", o.Frames.ToString() }, new[] { "Shots played", o.Shots.ToString() }, new[] { "Pot rate", o.Shots > 0 ? $"{100.0 * o.Pots / o.Shots:0} %" : "–" } };
        for (int i = 0; i < rows.Length; i++) Entry(y + 18 + i * 44, rows[i][0], rows[i][1]);
        float by = y + 336; Caps(x, by, "Recent breaks", 14, A(Brass, a)); Line(new V(x + 190, by), new V(x + wide, by), A(Brass, a * .28f), 1);
        if (o.Recent.Count == 0) { T(x, by + 52, "Breaks of ten or more are written up here.", 17, A(Faint, a)); return; }
        int max = Max(30, o.Recent.Max()), best = o.Recent.IndexOf(o.Recent.Max()); float reach = wide - 74, step = reach / 24f, floor = by + 146;
        for (int i = 0; i < o.Recent.Count; i++)
        {
            float bh = Max(4, 104f * o.Recent[i] / max), bx = x + i * step; var r = new Rect2(bx + 5, floor - bh, step - 12, bh); bool top = i == best;
            DrawPolygon(new[] { r.Position, new V(r.End.X, r.Position.Y), r.End, new V(r.Position.X, r.End.Y) }, new[] { top ? new Color(1.05f, 1.05f, 1.02f, a) : new Color(.52f, .50f, .46f, a * .9f) }, new[] { new V(.2f, 0), new V(.25f, 0), new V(.25f, 1), new V(.2f, 1) }, plate);
            T(r.GetCenter().X, r.Position.Y - 11, o.Recent[i].ToString(), top ? 17 : 13, A(top ? Brass : Faint, a), .5f, top ? display : text);
        }
        Line(new V(x, floor + 1), new V(x + reach, floor + 1), A(Brass, a * .6f), 1.6f);
    }

    void Over(float a)
    {
        var g = Game; var f = g.frame; float pw = 760, ph = 560, x = (w - pw) / 2, y = (h - ph) / 2 + 18 * (1 - a), cx = x + pw / 2;
        DrawColoredPolygon(Cut(new Rect2(x + 6, y + 14, pw, ph), 6), new Color(0, 0, 0, .45f * a)); DrawTextureRect(walnutSmall, new Rect2(x, y, pw, ph), false, new Color(1, 1, 1, a)); areas.Add((new Rect2(x, y, pw, ph), "none"));
        Caps(cx, y + 92, Modes[(int)f.Mode].name + "  ·  finished", 14, A(Mute, a), .5f); T(cx, y + 190, f.High.ToString(), 140, A(f.Record ? Brass : Ivory, a), .5f, display);
        T(cx, y + 282, f.Record ? "A new personal best" : "High break this frame", 20, A(f.Record ? Brass : Mute, a), .5f, display); Divider(new V(x + 150, y + 318), new V(x + pw - 150, y + 318), a);
        string[] v = { f.Score.ToString(), f.Visits.ToString(), f.Shots > 0 ? $"{100.0 * f.Pots / f.Shots:0} %" : "–", f.Penalty.ToString() }, l = { "Points", "Visits", "Pot rate", "Given away" };
        for (int i = 0; i < 4; i++) { float q = x + 148 + i * (pw - 296) / 3; T(q, y + 352, v[i], 28, A(Ivory, a), .5f, display); Caps(q, y + 380, l[i], 11, A(Faint, a), .5f); }
        Plate(new Rect2(x + 152, y + ph - 142, 218, 50), "Leave the table", "", "title", false, a, 18); Plate(new Rect2(x + pw - 370, y + ph - 142, 218, 50), "Play again", "", "again", true, a, 18);
    }
}
