using Godot;
using Baize;
using System;
using System.Linq;
using static System.Math;
using V2 = Godot.Vector2;

/// Keyboard, mouse and trackpad.
public partial class Main
{
    string drag = "";
    bool blind;
    int picked = -1;
    V2 grab, pressedAt;
    float moved;
    float keyHeld;

    // Two fingers are for the hand on the cue: finger movement only, no inertia, and a ceiling on
    // speed so a careless flick cannot throw the line away. Three fingers (macOS turns them into a
    // drag) or click-and-drag swing the whole view round quickly.
    char axis = ' ';
    V2 pan, panStart; bool panFine; int panCount;
    float panIdle = 1;
    public float stanceShown = 9;       // seconds since the eye height last changed by hand

    void PanUpdate(float dt)
    {
        V2 d, glide = V2.Zero; bool fine = panFine;
        if (Trackpad.Active) { d = Trackpad.Fingers; glide = Trackpad.Glide; Trackpad.Fingers = Trackpad.Glide = V2.Zero; fine = Input.IsKeyPressed(Key.Shift); }
        else { d = pan * .5f; pan = V2.Zero; }          // the engine reports every gesture twice
        bool orbit = overview || state is State.Title or State.InHand or State.Place or State.Rolling;
        if (d == V2.Zero)
        {
            if ((panIdle += dt) > .12f) { axis = ' '; panStart = V2.Zero; }
            // Inertia is welcome when only the view moves, never when the cue does.
            if (orbit && glide != V2.Zero && panel == "") { if (Abs(glide.X) > Abs(glide.Y)) TurnBy(glide.X * OrbitGain); else Raise(glide.Y * RaiseGain); }
            return;
        }
        panIdle = 0; cursorAwake = 0;
        if (axis == ' ')
        {
            // Wait for a few points of travel, then commit: aiming wins unless the swipe is clearly vertical.
            panStart += d;
            if (panStart.Length() < 3) return;
            axis = Abs(panStart.Y) > Abs(panStart.X) * 1.8f ? 'y' : 'x'; d = panStart;
        }
        float amount = axis == 'x' ? d.X : d.Y, speed = Abs(amount) / Max(dt, .004f);
        if (axis == 'y') Raise(amount * RaiseGain / (1 + speed / 2600));
        else TurnBy(orbit ? amount * OrbitGain : amount * FineGain(fine) / (1 + speed / 1100));
    }

    const float RaiseGain = .0030f;
    float OrbitGain => .0030f * opt.Fast;

    /// Radians per point of finger travel. 100 points down on the shot move the line by about 1.4
    /// degrees at most, half a ball at one metre. Standing, the hand is a little freer.
    float FineGain(bool finest) => (finest ? .00006f : Mathf.Lerp(.00025f, .00045f, Mathf.Clamp(lean * 1.4f, 0, 1))) * rig.Cur.Fov / 27f * opt.Fine;

    /// Radians per screen point of a three-finger or mouse drag, the same in any window size.
    /// A brisk sweep across the pad turns about 80 degrees, two of them face the other way.
    float FastGain(float speed) => .00085f * (1 + .9f * Mathf.SmoothStep(300, 2200, speed)) * opt.Fast;
    float Points => 1 / Mathf.Max(1, DisplayServer.ScreenGetScale(GetWindow().CurrentScreen));

    // The pointer stays out of sight while playing. Moving the mouse on purpose brings it back.
    float cursorAwake, nudge, nudgeIdle;
    public bool Playing => panel == "" && !overview && !angleDone && state is State.Aim or State.Stroke or State.Rolling or State.Replay;
    public bool CursorHidden => Input.MouseMode != Input.MouseModeEnum.Visible;

    void CursorUpdate(float dt)
    {
        cursorAwake = Max(0, cursorAwake - dt);
        if ((nudgeIdle += dt) > .25f) nudge = 0;
        if (drag != "" && Input.MouseMode == Input.MouseModeEnum.Captured) return;
        var want = Playing && cursorAwake <= 0 && drag == "" ? Input.MouseModeEnum.Hidden : Input.MouseModeEnum.Visible;
        if (Input.MouseMode != want) Input.MouseMode = want;
    }

    void TurnBy(float a)
    {
        if (charging || panel != "") return;
        if (state == State.Title) { titleYaw += a; return; }
        if (overview || state is State.Rolling or State.InHand or State.Place) { orbitYaw += a; rig.Turn(a); return; }
        if (state != State.Aim) return;
        angle += a; rig.Turn(a);
        if (target > 0 && Abs(a) > 0 && OffTarget() > .16f) target = -1;
    }
    float OffTarget()
    {
        var b = sim.Find(target); var w = sim.Cue;
        return b == null ? 9 : Abs(CameraRig.Wrap((float)Atan2(b.X - w.X, b.Y - w.Y) - angle));
    }

    void Raise(float a)
    {
        if (panel != "" || charging) return;
        if (state == State.Title) { titleLift = Mathf.Clamp(titleLift + a * .5f, 0, 1); return; }
        if (overview || state is State.InHand or State.Place) { orbitTilt = Mathf.Clamp(orbitTilt + a * .9f, .62f, 1.53f); SetView(.2f); return; }
        lean = Mathf.Clamp(lean + a, 0, 1); stanceShown = 0;
        SetView(.16f);
    }

    void Zoom(float f)
    {
        if (overview || state is State.InHand or State.Place) { orbitZoom = Mathf.Clamp(orbitZoom * f, .55f, 1.25f); SetView(); }
        else if (state == State.Title) titleZoom = Mathf.Clamp(titleZoom * f, .55f, 1);
        else if (state == State.Aim) { opt.Sight = Mathf.Clamp(opt.Sight * f, .70f, 1.7f); SetView(); }
    }

    public void ToggleOverview()
    {
        if (state is not (State.Aim or State.Rolling) || charging) return;
        if (overview) overview = false; else TableView();
        SetView(.40f);
    }
    /// The whole table from the nearer long side.
    void TableView() { overview = true; orbitTilt = 1.13f; orbitZoom = 1; orbitYaw = NearestSide(rig.Cur.Yaw); }
    void GetDown() { lean = lean > .3f ? Mathf.Min(opt.Lean, .2f) : .55f; SetView(); }

    void HoldKeys(float dt)
    {
        if (panel != "" || charging || hud == null) { keyHeld = 0; return; }
        bool l = Input.IsKeyPressed(Key.Left), r = Input.IsKeyPressed(Key.Right), u = Input.IsKeyPressed(Key.Up), d = Input.IsKeyPressed(Key.Down);
        if (!(l || r || u || d)) { keyHeld = 0; return; }
        bool first = keyHeld == 0;
        keyHeld += dt;
        bool fine = Input.IsKeyPressed(Key.Shift);
        if (l != r)
        {
            // A tap nudges by a hair, holding accelerates.
            float rate = fine ? .0035f : .012f + Mathf.Min(1.9f, Mathf.Pow(Max(0, keyHeld - .22f), 2.1f) * 1.5f);
            TurnBy((r ? 1 : -1) * (first ? (fine ? .00012f : .0005f) : keyHeld < .2f ? 0 : rate * dt));
        }
        if (u != d) Raise((u ? 1 : -1) * dt * .55f);
    }

    V2 OnBed(V2 screen)
    {
        var p = cam.ProjectRayOrigin(screen); var d = cam.ProjectRayNormal(screen);
        if (d.Y > -.001f) return new V2(99, 99);
        var hit = p + d * ((R - p.Y) / d.Y);
        return new V2(hit.X, -hit.Z);
    }

    public int BallUnder(V2 screen, float slack = 9)
    {
        int best = -1; float near = 1e9f;
        foreach (var b in sim.Balls)
        {
            if (b.Potted || cam.IsPositionBehind(P(b))) continue;
            var at = cam.UnprojectPosition(P(b));
            float radius = at.DistanceTo(cam.UnprojectPosition(P(b) + cam.Basis.X * R)) + slack, d = at.DistanceTo(screen);
            float depth = P(b).DistanceTo(cam.Position);
            if (d < radius && depth < near) { near = depth; best = b.Id; }
        }
        return best;
    }

    void SetSpin(float x, float y) { var v = new V2(x, y).LimitLength(1); side = v.X; spin = v.Y; hud.SpinTouched(); }

    public void Command(string id)
    {
        if (id != "spin" && id != "none" && id != "") sound.Ui(id is "menu" or "close" ? "open" : "tick");
        switch (id)
        {
            case "menu": panel = panel == "" ? "menu" : ""; if (panel != "") hud.Tab = 0; break;
            case "help": panel = "menu"; hud.Tab = 2; break;
            case "close": panel = ""; break;
            case "view": ToggleOverview(); break;
            case "down": GetDown(); break;
            case "retry": Retry(); break;
            case "replay": Replay(); break;
            case "place": TogglePlace(); break;
            case "confirm": if (state == State.InHand) ConfirmInHand(); else TogglePlace(); break;
            case "center": spin = side = 0; break;
            case "resume": Resume(); break;
            case "title": Store(); opt.Save(); panel = ""; overview = false; charging = false; state = State.Title; sound.Silence(); SetView(); break;
            case "again": StartMode(frame.Mode); break;
            case "next": NewAngle(); break;
            case "angle": if (angleWon) NewAngle(); else Retry(); break;
            case "full": GetWindow().Mode = GetWindow().Mode == Window.ModeEnum.Fullscreen ? Window.ModeEnum.Windowed : Window.ModeEnum.Fullscreen; break;
            case "quit": CloseGame(); break;
            case "guide": opt.Guide = !opt.Guide; Say(opt.Guide ? "Aiming guide on" : "Aiming guide off"); break;
            case "report": opt.Report = !opt.Report; break;
            case "follow": opt.Follow = !opt.Follow; break;
            case "sound": opt.Volume = opt.Volume > .01f ? 0 : .9f; Say(opt.Volume > 0 ? "Sound on" : "Muted"); break;
            default:
                if (id.StartsWith("tab")) hud.Tab = id[3] - '0';
                else if (id.StartsWith("after")) opt.After = id[5] - '0';
                else if (id.StartsWith("mode")) StartMode((Mode)(id[4] - '0'));
                else if (id.StartsWith("vol")) opt.Volume = int.Parse(id[3..]) / 10f;
                else if (id.StartsWith("sight")) { opt.Sight = int.Parse(id[5..]) / 100f; SetView(); }
                else if (id.StartsWith("speed")) opt.Fast = int.Parse(id[5..]) / 100f;
                break;
        }
        if (!test && id is "guide" or "report" or "follow" or "sound" || id.StartsWith("after") || id.StartsWith("vol") || id.StartsWith("sight") || id.StartsWith("speed")) opt.Save();
    }

    public override void _Input(InputEvent ev)
    {
        if (hud == null || closing) return;
        switch (ev)
        {
            case InputEventKey k: Keys(k); break;
            case InputEventPanGesture p when panel == "": panCount++; pan += p.Delta; heard += p.Delta; heardCount++; panFine = p.ShiftPressed; break;
            case InputEventMagnifyGesture m when panel == "": Zoom(1 / Mathf.Clamp(m.Factor, .5f, 2f)); break;
            case InputEventMouseMotion m: Motion(m); break;
            case InputEventMouseButton b: Button(b); break;
        }
    }

    void Keys(InputEventKey k)
    {
        var key = k.Keycode;
        if (key == Key.Space)
        {
            if (k.Echo) return;
            if (!k.Pressed) { Charge(false); return; }
            if (panel == "" && state == State.InHand) { ConfirmInHand(); return; }
            if (panel == "" && state == State.Replay) { EndReplay(); return; }
            if (panel == "" && angleDone) { Command("angle"); return; }
            Charge(true);
            return;
        }
        if (!k.Pressed) return;
        cursorAwake = 0;
        if (charging) { if (key == Key.Escape) Cancel("Shot cancelled"); return; }
        if (key == Key.Escape)
        {
            if (panel == "over") return;
            if (panel != "") { Command("close"); return; }
            if (state == State.Replay) { EndReplay(); return; }
            if (bare) { bare = false; return; }
            if (overview) { ToggleOverview(); return; }
            if (state == State.Place) { TogglePlace(); return; }
            if (state != State.Title) Command("menu");
            return;
        }
        if (k.Echo && key is not (Key.W or Key.A or Key.S or Key.D)) return;
        if (key == Key.F) { Command("full"); return; }
        if (panel != "") { if (panel != "over" && key is (Key.M or Key.Slash)) Command("close"); else if (panel == "menu" && key == Key.Tab) hud.Tab = (hud.Tab + 1) % 4; return; }
        if (state == State.Title)
        {
            if (key == Key.Enter && !Resume()) StartMode(Mode.Frame);
            else if (key >= Key.Key1 && key <= Key.Key4) StartMode((Mode)(key - Key.Key1));
            return;
        }
        switch (key)
        {
            case Key.Tab: Command("view"); break;
            case Key.Q: CycleTarget(-1); break;
            case Key.E: CycleTarget(1); break;
            case Key.W: SetSpin(side, spin + .08f); break;
            case Key.S: SetSpin(side, spin - .08f); break;
            case Key.A: SetSpin(side - .08f, spin); break;
            case Key.D: SetSpin(side + .08f, spin); break;
            case Key.C: SetSpin(0, 0); break;
            case Key.R: Command("retry"); break;
            case Key.V: Command("replay"); break;
            case Key.G: Command("guide"); break;
            case Key.P: Command("place"); break;
            case Key.N: if (frame.Mode == Mode.Angles && state is State.Aim or State.Rolling) Command("next"); break;
            case Key.H: bare = !bare; break;
            case Key.M: Command("menu"); break;
            case Key.Slash: Command("help"); break;
            case Key.Enter or Key.KpEnter:
                if (angleDone) Command("angle");
                else if (state is State.InHand or State.Place) Command("confirm");
                else if (overview) ToggleOverview();
                else if (state == State.Aim) Command("down");
                break;
        }
    }

    void Motion(InputEventMouseMotion m)
    {
        if (drag == "")
        {
            nudge += m.ScreenRelative.Length() * Points; nudgeIdle = 0;
            if (cursorAwake > 0 || nudge > 22) cursorAwake = hud.Hit(m.Position) != "" ? 2.5f : 1.3f;
            return;
        }
        switch (drag)
        {
            case "spin": hud.SpinFrom(m.Position, out float x, out float y); SetSpin(x, y); break;
            case "slider": hud.Slide(m.Position); break;
            case "ball": DragBall(OnBed(m.Position) + grab); break;
            case "white": MoveWhite(OnBed(m.Position) + grab); break;
            case "turn" or "look":
                if (!Trackpad.Active) Swing(m.ScreenRelative * Points, m.ScreenVelocity.Length() * Points, m.ShiftPressed);
                break;
        }
    }

    /// Three fingers, or a held button: turn the view, or the cue when aiming, in big strides.
    void Swing(V2 go, float speed, bool fine)
    {
        moved += go.Length();
        if (drag == "turn" && moved < 5) return;
        // Let the swing continue past the edge of the screen.
        if (Input.MouseMode != Input.MouseModeEnum.Captured && !test) Input.MouseMode = Input.MouseModeEnum.Captured;
        bool orbit = overview || state is State.Title or State.InHand or State.Place;
        TurnBy(fine ? go.X * .00006f : go.X * FastGain(speed) * (orbit ? 1.4f : 1));
        if (orbit || drag == "look") Raise(go.Y * .0016f);
    }
    void DragUpdate(float dt)
    {
        var go = Trackpad.Drag; Trackpad.Drag = V2.Zero;
        if (Trackpad.Active && go != V2.Zero && drag is "turn" or "look" && go != V2.Zero) Swing(go, go.Length() / Max(dt, .004f), Input.IsKeyPressed(Key.Shift));
    }

    void Button(InputEventMouseButton b)
    {
        if (b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
        {
            if (b.Pressed && panel == "") Raise((b.ButtonIndex == MouseButton.WheelUp ? 1 : -1) * .035f * Max(.3f, b.Factor));
            return;
        }
        if (b.ButtonIndex == MouseButton.Right)
        {
            if (b.Pressed && charging) { Cancel("Shot cancelled"); return; }
            if (!b.Pressed) EndDrag(); else if (panel == "") drag = "look";
            return;
        }
        if (b.ButtonIndex != MouseButton.Left) return;
        if (!b.Pressed)
        {
            if (drag == "slider") opt.Save();
            if (drag == "turn" && moved < 5 && panel == "") { if (blind) cursorAwake = 1.6f; else Tap(b.Position); }
            EndDrag();
            return;
        }
        pressedAt = b.Position; moved = 0;
        if (charging) return;
        // A three-finger swipe starts wherever the unseen pointer happens to be. Never press a button with it.
        if (Playing && CursorHidden) { blind = true; drag = "turn"; return; }
        blind = false;
        string hit = hud.Hit(b.Position);
        if (hit != "")
        {
            if (hit == "spin") { drag = "spin"; hud.SpinFrom(b.Position, out float x, out float y); SetSpin(x, y); }
            else if (hit.StartsWith("slide")) { drag = "slider"; hud.Grab(hit); hud.Slide(b.Position); }
            else Command(hit);
            return;
        }
        if (panel != "") { if (panel != "over") Command("close"); return; }
        if (state is State.Place or State.InHand)
        {
            int id = BallUnder(b.Position, 14);
            if (id >= 0 && (state == State.Place || id == 0))
            {
                picked = id; var ball = sim.Find(id);
                grab = new V2((float)ball.X, (float)ball.Y) - OnBed(b.Position);
                drag = state == State.Place ? "ball" : "white";
                return;
            }
            if (state == State.InHand) { var at = OnBed(b.Position); if (InD(at.X, at.Y)) { grab = V2.Zero; MoveWhite(at); drag = "white"; return; } }
        }
        if (b.DoubleClick && state == State.Aim) { int id = BallUnder(b.Position); if (id > 0) { AimAt(id); overview = false; lean = Mathf.Min(opt.Lean, .2f); SetView(); return; } }
        drag = "turn";
    }

    void EndDrag() { drag = ""; picked = -1; if (Input.MouseMode == Input.MouseModeEnum.Captured) Input.MouseMode = Playing ? Input.MouseModeEnum.Hidden : Input.MouseModeEnum.Visible; }

    /// A click that did not become a drag: choose a ball, or mark where the white should finish.
    void Tap(V2 at)
    {
        if (state != State.Aim) return;
        int id = BallUnder(at);
        if (id > 0) { AimAt(id); sound.Ui("tick"); if (!overview && lean > .3f) lean = Mathf.Min(opt.Lean, .2f); SetView(.24f); return; }
        if (!overview) return;
        var p = OnBed(at);
        if (Abs(p.X) > W - R || Abs(p.Y) > H - R) return;
        mark = mark.HasValue && mark.Value.DistanceTo(p) < .07f ? null : p;
        sound.Ui("tick");
    }
}
