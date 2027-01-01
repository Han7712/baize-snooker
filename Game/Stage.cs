using Godot;
using Baize;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;
using V2 = Godot.Vector2;

/// The room, the balls, the cue and where we look at them from.
public partial class Main
{
    public Camera3D cam;
    CameraAttributesPractical lens;
    readonly CameraRig rig = new();
    Node3D cue;
    readonly MeshInstance3D[] orbs = new MeshInstance3D[22];
    readonly ShaderMaterial[] skins = new ShaderMaterial[22];
    readonly List<ShaderMaterial> tableSkins = new();
    readonly List<(MeshInstance3D mesh, ShaderMaterial mat)> canopy = new();
    readonly Vector4[] ballData = new Vector4[22];
    readonly float[] drop = new float[22];
    float canopyFade = 1;
    Transform3D ears = Transform3D.Identity;

    public static Vector3 P(double x, double y, double h = R) => new((float)x, (float)h, -(float)y);
    public static Vector3 P(Ball b) => P(b.X, b.Y, b.Z + R);
    public static Color C(string hex) => Color.FromHtml(hex);
    public static readonly string[] Paint = { "f2ead6", "c4101c", "eab308", "0a7a46", "7a3c1c", "1552b8", "ef8fa6", "121114" };
    public static int Hue(int id) => id <= 7 ? id : 1;
    static ShaderMaterial Mat(string path) => new() { Shader = GD.Load<Shader>("res://" + path + ".gdshader") };
    Basis RandomTurn() => Basis.FromEuler(new Vector3(dice.NextSingle() * 6.28f, dice.NextSingle() * 6.28f, dice.NextSingle() * 6.28f));

    public Vector3 Dir => CameraRig.Forward(angle);
    Vector3 RightDir => new(Mathf.Cos(angle), 0, Mathf.Sin(angle));

    void BuildStage()
    {
        var maps = new (string uniform, Texture2D map)[] { ("wool", GD.Load<Texture2D>("res://Wool.png")) }
            .Concat(new[] { "Wood", "Wear", "Leather", "Felt", "Bed", "Damask", "Prints" }.Select(k => (k.ToLower(), GD.Load<Texture2D>($"res://Surface/{k}.png")))).ToArray();

        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = C("050607"),
            AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = C("8c95ad"), AmbientLightEnergy = .05f,
            GlowEnabled = true, GlowIntensity = .62f, GlowStrength = 1.05f, GlowBloom = .015f, GlowHdrThreshold = 1.15f, GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Softlight,
            TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.0f,
            AdjustmentEnabled = true, AdjustmentContrast = 1.06f, AdjustmentSaturation = 1.04f, AdjustmentBrightness = 1.0f
        };
        env.Set("tonemap_agx_contrast", 1.32f);
        AddChild(new WorldEnvironment { Environment = env });

        cam = new Camera3D { Near = .03f, Far = 30, Fov = 30 };
        lens = new CameraAttributesPractical { DofBlurFarEnabled = true, DofBlurAmount = .055f };
        cam.Attributes = lens;
        RenderingServer.CameraAttributesSetDofBlurQuality(RenderingServer.DofBlurQuality.Low, false);
        AddChild(cam); cam.Current = true;

        var club = GD.Load<PackedScene>("res://Art/Club.glb").Instantiate<Node3D>();
        AddChild(club);
        foreach (var child in club.FindChildren("*", "MeshInstance3D", true, false))
        {
            var mesh = (MeshInstance3D)child;
            mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
            {
                string name = (mesh.GetActiveMaterial(i) as StandardMaterial3D)?.ResourceName ?? "";
                int mode = name switch
                {
                    "Baize" => 1, "Cushion" => 2, "Walnut" => 3, "WalnutLong" => 4, "Brass" => 5, "Chalk" => 6, "Leather" => 7, "Net" => 8, "Pocket" => 9,
                    "Lamp" => 10, "WallLamp" => 11, "Carpet" => 12, "Oak" => 13, "Velvet" => 14, "Glass" => 15, "Roof" => 16, "Rig" => 17, "Diffuser" => 18,
                    "Rug" => 19, "Marquetry" => 20, "Indigo" => 21, "Foot" => 22, "Panel" => 23, "Iron" => 24,
                    "Strip" => 25, "Slate" => 26, "Print" => 27, "Gilt" => 28, "Whisky" => 29, "Ivory" => 30, "Parquet" => 12, _ => 0
                };
                var mat = Mat(mode is 1 or 2 or 6 ? "Cloth" : mode == 18 ? "Canopy" : mode == 15 ? "Glass" : "Club");
                foreach (var (uniform, map) in maps) mat.SetShaderParameter(uniform, map);
                mat.SetShaderParameter("mode", mode);
                mesh.SetSurfaceOverrideMaterial(i, mat);
                if (mode == 6) mesh.Visible = false;   // lines and spots are drawn by the cloth itself
                if (mode is 1 or 2 or 6) tableSkins.Add(mat);
                if (mode is >= 16 and <= 18) { mesh.Layers = 4; canopy.Add((mesh, mat)); }
            }
        }
        AddChild(new ReflectionProbe { Position = new Vector3(0, .45f, 0), Size = new Vector3(8.3f, 4.9f, 10.2f), OriginOffset = Vector3.Zero, BoxProjection = true, CullMask = 1, Intensity = 1, MaxDistance = 12, UpdateMode = ReflectionProbe.UpdateModeEnum.Once });

        var sphere = new SphereMesh { Radius = R, Height = R * 2, RadialSegments = 96, Rings = 64 };
        for (int i = 0; i < 22; i++)
        {
            skins[i] = Mat("Resin");
            skins[i].SetShaderParameter("cue", i == 0); skins[i].SetShaderParameter("self", i);
            skins[i].SetShaderParameter("tint", C(Paint[Hue(i)]));
            orbs[i] = new MeshInstance3D { Layers = 2, Mesh = sphere, MaterialOverride = skins[i], CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(orbs[i]);
        }
        BuildCue();
    }

    ShaderMaterial cueSkin;

    /// One lathe-turned mesh. Each run of the profile is smooth; a new run starts a crisp edge.
    /// The ash radii are repeated in Tools/surfaces.py, where the taper shapes the grain.
    void BuildCue()
    {
        cueSkin = Mat("Cue");
        foreach (var (uniform, map) in new[] { ("ash", "Ash"), ("wood", "Wood"), ("wear", "Wear") }) cueSkin.SetShaderParameter(uniform, GD.Load<Texture2D>($"res://Surface/{map}.png"));
        const int around = 64;
        var tool = new SurfaceTool(); tool.Begin(Mesh.PrimitiveType.Triangles);
        int count = 0;
        void Turn(params (float Z, float R)[] run)
        {
            for (int i = 0; i < run.Length; i++)
            {
                var (z0, r0) = run[Max(0, i - 1)]; var (z1, r1) = run[Min(run.Length - 1, i + 1)];
                var slope = new V2(z1 - z0, r0 - r1).Normalized();
                for (int k = 0; k <= around; k++)
                {
                    float a = Mathf.Tau * k / around; var side = new Vector3(Mathf.Sin(a), -Mathf.Cos(a), 0);
                    tool.SetNormal(side * slope.X + Vector3.Back * slope.Y); tool.SetUV(new V2((float)k / around, run[i].Z));
                    tool.AddVertex(side * run[i].R + Vector3.Back * run[i].Z);
                }
                if (i == 0) continue;
                int b = count + i * (around + 1), t = b - around - 1;
                for (int k = 0; k < around; k++) { foreach (int x in new[] { t + k, b + k, t + k + 1, t + k + 1, b + k, b + k + 1 }) tool.AddIndex(x); }
            }
            count += run.Length * (around + 1);
        }
        const float mm = .001f;
        // Domed tip, pressed slightly wider than the ferrule by use.
        Turn(Enumerable.Range(0, 13).Select(i => i / 12f).Select(t => (1.7f * mm * (1 - Mathf.Sqrt(1 - .96f * t * t)) / .8f, 4.62f * mm * t)).Concat(new[] { (1.95f * mm, 4.80f * mm), (2.7f * mm, 4.86f * mm), (3.8f * mm, 4.80f * mm), (4.8f * mm, 4.70f * mm) }).ToArray());
        Turn((4.8f * mm, 4.62f * mm), (4.95f * mm, 4.76f * mm), (5.3f * mm, 4.80f * mm), (14.0f * mm, 4.88f * mm), (14.5f * mm, 4.86f * mm));
        float Ash(float z) => Mathf.Lerp(4.9f, 11.7f, (z - .0145f) / 1.0055f) * mm;
        Turn(Enumerable.Range(0, 23).Select(i => Mathf.Lerp(.0145f, 1.106f, i / 22f)).Select(z => (z, Ash(z))).ToArray());
        Turn((1.106f, Ash(1.106f) + .05f * mm), (1.113f, Ash(1.113f) + .05f * mm));
        Turn(Enumerable.Range(0, 9).Select(i => Mathf.Lerp(1.113f, 1.443f, i / 8f)).Select(z => (z, Mathf.Lerp(Ash(1.113f), 14.6f * mm, Mathf.SmoothStep(0, 1, (z - 1.113f) / .33f)))).ToArray());
        Turn((1.443f, 14.4f * mm), (1.4535f, 14.2f * mm), (1.4575f, 13.2f * mm), (1.4595f, 11.0f * mm), (1.460f, 8f * mm), (1.460f, 0));
        cue = new MeshInstance3D { Layers = 2, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Mesh = tool.Commit(), MaterialOverride = cueSkin };
        AddChild(cue);
    }

    void ShowBalls(bool shuffle)
    {
        for (int i = 0; i < 22; i++)
        {
            orbs[i].Visible = false; drop[i] = 0;
            if (shuffle) orbs[i].Basis = RandomTurn();
        }
    }

    void SpinBalls(float dt)
    {
        foreach (var b in sim.Balls)
        {
            if (b.Potted) continue;
            var axis = P(b.WX, b.WY, b.WZ); float rate = axis.Length();
            if (rate > .005f) orbs[b.Id].Basis = orbs[b.Id].Basis.Rotated(axis / rate, dt * rate).Orthonormalized();
        }
    }

    // ---- Viewpoints ---------------------------------------------------------------------

    public float lean = .55f;           // 0 chin on the cue, 1 standing upright
    float orbitYaw = Mathf.Pi / 2, orbitTilt = 1.13f, orbitZoom = 1;
    float titleYaw = .7f, titleLift = .22f, titleZoom = 1;
    float kick;
    public bool Settled => rig.Settled;
    float Aspect => GetViewport().GetVisibleRect().Size.Aspect();

    static float NearestSide(float yaw) => Mathf.Sin(yaw) >= 0 ? Mathf.Pi / 2 : -Mathf.Pi / 2;

    float RailPressure(Vector3 white, Vector3 dir)
    {
        float gap = 0;
        if (white.X * dir.X < 0) gap = Mathf.Max(gap, Mathf.SmoothStep(.66f, .855f, Mathf.Abs(white.X)) * Mathf.SmoothStep(.1f, .45f, Mathf.Abs(dir.X)));
        if (white.Z * dir.Z < 0) gap = Mathf.Max(gap, Mathf.SmoothStep(1.555f, 1.75f, Mathf.Abs(white.Z)) * Mathf.SmoothStep(.1f, .45f, Mathf.Abs(dir.Z)));
        return gap;
    }

    /// Down on the shot the eye is 0.95 m behind the white, straight above the cue. The lens is
    /// narrow so the object ball is seen at close to its true relative size. Moving further back
    /// keeps the white the same size on screen and flattens the perspective.
    Pose Address(Vector3 white, float yaw, float l)
    {
        float s = Mathf.Pow(l, 1.2f), z0 = opt.Sight;
        float back = Mathf.Lerp(z0, 1.55f + .35f * z0, l);
        float rise = Mathf.Lerp(.168f * Mathf.Sqrt(z0 / .95f), 1.02f, s) + .085f * RailPressure(white, CameraRig.Forward(yaw)) * (1 - s);
        rise = Mathf.Max(rise, MinLift(white, CameraRig.Forward(yaw)) * back + .105f);
        float low = 2 * Mathf.RadToDeg(Mathf.Atan(.2285f / z0));
        float fov = Mathf.Lerp(low, 43, Mathf.SmoothStep(0, 1, l));
        float elev = Mathf.Atan2(rise, back);
        return new Pose
        {
            Pivot = white, Yaw = yaw, Elev = elev, Dist = Mathf.Sqrt(back * back + rise * rise),
            Pitch = elev - Mathf.DegToRad(fov) * Mathf.Lerp(.215f, .25f, l), Fov = fov
        };
    }

    Pose Above(Vector3 centre, float yaw, float tilt, float halfWidth)
    {
        const float fov = 42;
        float tan = Mathf.Tan(Mathf.DegToRad(fov / 2));
        float across = Mathf.Max(halfWidth / (tan * Aspect) + .75f * Mathf.Cos(tilt), halfWidth * .56f * Mathf.Sin(tilt) / tan);
        return new Pose { Pivot = centre, Yaw = yaw, Elev = tilt, Pitch = tilt, Dist = across * orbitZoom, Fov = fov };
    }

    Pose LookFrom(Vector3 eye, Vector3 at, float fov)
    {
        var d = at - eye; float flat = new V2(d.X, d.Z).Length();
        float down = Mathf.Atan2(-d.Y, flat);
        return new Pose { Pivot = at, Yaw = Mathf.Atan2(d.X, -d.Z), Elev = down, Pitch = down, Dist = d.Length(), Fov = fov };
    }

    /// Choose the goal viewpoint for the current state. The rig glides there.
    public void SetView(float smooth = .32f)
    {
        rig.Smooth = smooth;
        switch (state)
        {
            case State.Title: break;
            case State.InHand:
                rig.Goal = Above(P(0, Table.Baulk + .08, 0), orbitYaw, orbitTilt, .92f); break;
            case State.Place:
                rig.Goal = Above(new Vector3(0, 0, .03f), orbitYaw, orbitTilt, 2.12f); break;
            case State.Aim when overview:
                rig.Goal = Above(new Vector3(0, 0, .03f), orbitYaw, orbitTilt, 2.12f); break;
            case State.Aim:
                rig.Goal = Address(P(sim.Cue), angle, lean); break;
        }
    }

    Pose? fixedView;
    void Watch()
    {
        if (fixedView.HasValue) { rig.Goal = fixedView.Value; return; }
        if (state == State.Title)
        {
            float a = titleYaw, far = Mathf.Min(3.0f / Mathf.Max(.01f, Mathf.Abs(Mathf.Sin(a))), 3.7f / Mathf.Max(.01f, Mathf.Abs(Mathf.Cos(a))));
            far = Mathf.Lerp(2.3f, far * .93f, titleZoom) * (1 - .05f * Mathf.Sin(a * 4) * Mathf.Sin(a * 4));
            rig.Goal = LookFrom(new Vector3(-Mathf.Sin(a) * far, .30f + titleLift * 1.0f, Mathf.Cos(a) * far), new Vector3(0, .20f - .10f * titleLift, 0), 48);
            rig.Smooth = .5f;
            return;
        }
        if (state == State.Replay) { ReplayView(); return; }
        if (state is not (State.Stroke or State.Rolling)) return;
        if (overview) { rig.Goal = Above(new Vector3(0, 0, .03f), orbitYaw, orbitTilt, 2.12f); return; }
        // Stay down through the shot, then come up and follow the balls that matter.
        float l = Mathf.Min(lean, .3f);
        if (!opt.Follow || elapsed < .42f) { rig.Goal = Address(anchor, shotAngle, elapsed > 0 && !opt.Follow ? lean : lean); return; }
        Vector3 sum = Vector3.Zero; float weight = 0;
        foreach (var b in sim.Balls)
        {
            if (b.Potted) continue;
            bool mine = b.Id == 0 || sim.First != null && b.Id == sim.First.Id;
            float w = (mine ? 1.4f : .12f) * (float)(Sqrt(b.Speed2) + (b.Id == 0 ? .55 : .04));
            if (!mine && b.Speed2 < .01) continue;
            sum += P(b.X, b.Y) * w; weight += w;
        }
        var at = weight > 0 ? sum / weight : P(sim.Cue);
        var f = CameraRig.Forward(shotAngle);
        var eye = anchor - f * 1.5f + Vector3.Up * .98f;
        at = at.Lerp(anchor + f * 1.2f, .25f); at.Y = 0;
        // Never look nearly straight down at a ball under our feet.
        if ((at - eye).Dot(f) < 1.1f) at += f * (1.1f - (at - eye).Dot(f));
        rig.Goal = LookFrom(eye, at, 46);
        rig.Smooth = .62f;
    }

    void ReplayView()
    {
        // First the contact from just above the line, slowed right down; then the pocket.
        var first = sim.First;
        float gapToHit = 99;
        if (first == null && struck)
        {
            foreach (var b in sim.Balls) if (b.Id != 0 && !b.Potted) gapToHit = Min(gapToHit, (float)Sqrt(Pow(b.X - sim.Cue.X, 2) + Pow(b.Y - sim.Cue.Y, 2)) - 2 * R);
        }
        var hitBall = replayBall > 0 ? sim.Find(replayBall) : null;
        if (hitBall == null) { rig.Goal = Above(new Vector3(0, 0, .03f), NearestSide(angle), 1.05f, 2.12f); replayRate = 1; return; }
        var spot = before.Layout.First(s => s.Id == replayBall);
        var centre = P(spot.X, spot.Y);
        bool near = first != null ? P(first.CueX, first.CueY).DistanceTo(P(sim.Cue)) < .10f && P(hitBall).DistanceTo(centre) < .22f : gapToHit < .16f;
        bool contactShot = first == null || near;
        replayRate = near ? .09f : first == null ? .8f : .55f;
        if (contactShot)
        {
            rig.Goal = new Pose { Pivot = centre - CameraRig.Forward(angle) * .03f, Yaw = angle, Elev = .80f, Pitch = .80f, Dist = .62f, Fov = 26 };
            rig.Smooth = .12f;
        }
        else
        {
            var (px, py) = Table.Pockets[Max(0, replayPocket)];
            var hole = P(px, py); var ball = hitBall.Potted ? hole : P(hitBall);
            var back = (hole - centre); back.Y = 0; back = back.Normalized();
            rig.Goal = LookFrom(hole + back * .62f + Vector3.Up * .42f, hole.Lerp(ball, .45f) with { Y = 0 }, 40);
            rig.Smooth = .22f;
        }
    }

    void View(float dt)
    {
        Array.Fill(ballData, new Vector4(0, -10, 0, 0));
        double lead = state is State.Rolling or State.Replay && sim.Moving ? accum : 0;
        foreach (var b in sim.Balls)
        {
            var orb = orbs[b.Id];
            orb.Visible = !b.Potted;
            if (b.Potted) continue;
            drop[b.Id] = Max(0, drop[b.Id] - dt * 2.6f);
            float fall = drop[b.Id] * drop[b.Id] * .16f;
            // Draw where the ball is now, not at the last solver tick.
            var p = P(b.X + b.VX * lead, b.Y + b.VY * lead, b.Z + R + fall);
            orb.Position = p;
            ballData[b.Id] = new Vector4(p.X, p.Y, p.Z, Hue(b.Id));
        }
        if (state == State.Title && panel == "") titleYaw += dt * .035f;
        Watch();
        rig.Update(dt);
        kick = Max(0, kick - dt * 3.4f);
        float shake = .0016f * kick * kick * Mathf.Sin(time * 95);
        rig.Apply(cam, shake, charging ? power * 1.1f : kick * .5f);

        bool roofless = cam.Position.Y > 1.18f;
        canopyFade = Mathf.MoveToward(canopyFade, roofless ? 0 : 1, dt * 5);
        foreach (var (mesh, mat) in canopy) { mesh.Visible = canopyFade > .01f; mat.SetShaderParameter("fade", canopyFade); }

        // Sharp everywhere in play. Blur is kept for the slow-motion replay.
        lens.DofBlurFarEnabled = state == State.Replay;
        lens.DofBlurFarDistance = rig.Cur.Dist + .25f; lens.DofBlurFarTransition = .9f;

        PlaceCue(dt);
        foreach (var m in tableSkins) { m.SetShaderParameter("centres", ballData); m.SetShaderParameter("cue_a", cueA); m.SetShaderParameter("cue_b", cueB); }
        foreach (var b in sim.Balls) if (!b.Potted) skins[b.Id].SetShaderParameter("centres", ballData);
        if (cue.Visible) cueSkin.SetShaderParameter("centres", ballData);

        var head = state is State.Aim or State.Stroke or State.Rolling ? P(sim.Cue) : Vector3.Zero;
        if (state == State.Rolling) head = anchor;
        ears = new Transform3D(Basis.Identity, head - Dir * .66f + Vector3.Up * .365f).LookingAt(head, Vector3.Up);
    }

    Vector4 cueA = new(0, -9, 0, 0), cueB = new(0, -9, 0, 0);
    float cueShow;

    void PlaceCue(float dt)
    {
        bool want = (state is State.Aim or State.Stroke or State.Replay || state == State.Rolling && swing - strokeTime < .42f) && !sim.Cue.Potted && panel != "over";
        if (state is State.Replay && struck && swing - strokeTime > .2f) want = false;
        if (frame.Phase == Phase.Over) want = false;
        cueShow = Mathf.MoveToward(cueShow, want ? 1 : 0, dt * (want ? 3.2f : 4.5f));
        cue.Visible = cueShow > .01f;
        cueA.Y = cueB.Y = -9;
        if (!cue.Visible) return;
        bool shooting = state is State.Stroke or State.Rolling or State.Replay;
        var white = shooting ? anchor : P(sim.Cue);
        float yaw = shooting ? shotAngle : angle;
        var dir = CameraRig.Forward(yaw); var right = new Vector3(Mathf.Cos(yaw), 0, Mathf.Sin(yaw));
        float lift = shooting ? swingLift : MinLift(white, dir);
        var stick = (dir * Mathf.Cos(lift) - Vector3.Up * Mathf.Sin(lift)).Normalized();
        var off = (right * side + right.Cross(stick) * spin) * R * (float)Simulation.TipLimit;
        float back = Mathf.Sqrt(R * R - off.LengthSquared());
        // Idle: the tip feathers very slightly, like a player settling.
        float idle = .046f + (charging ? 0 : .006f * Mathf.Sin(time * 2.1f));
        currentGap = charging ? Mathf.Lerp(currentGap, ChargeGap, 1 - Mathf.Exp(-dt * 30)) : Mathf.Lerp(currentGap, idle, 1 - Mathf.Exp(-dt * 11));
        float gap = (shooting ? strokeGap : currentGap) + .5f * (1 - Mathf.SmoothStep(0, 1, cueShow));
        cue.Position = white + off - stick * (back + gap);
        cue.LookAt(cue.Position + stick);
        var tail = cue.Position - stick * 1.46f;
        cueA = new Vector4(cue.Position.X, cue.Position.Y, cue.Position.Z, .0049f);
        cueB = new Vector4(tail.X, tail.Y, tail.Z, .0146f);
    }

    /// Smallest butt elevation that clears the cushion behind and any ball under the shaft.
    float MinLift(Vector3 white, Vector3 dir)
    {
        float floor = R + spin * R * (float)Simulation.TipLimit, lift = .045f;
        float rx = dir.X >= 0 ? white.X + W : W - white.X, rz = dir.Z >= 0 ? white.Z + H : H - white.Z;
        float reach = Mathf.Min(rx / Mathf.Max(.0001f, Mathf.Abs(dir.X)), rz / Mathf.Max(.0001f, Mathf.Abs(dir.Z)));
        lift = Mathf.Max(lift, (.053f - floor) / Mathf.Max(.05f, reach));
        var right = new Vector3(-dir.Z, 0, dir.X);
        foreach (var b in sim.Balls)
        {
            if (b.Id == 0 || b.Potted) continue;
            var d = white + right * (side * R * .54f) - P(b.X, b.Y); float along = d.Dot(dir), across = Mathf.Abs(d.Dot(right));
            if (along > .03f && along < 1.4f && across < .036f)
                lift = Mathf.Max(lift, (R + Mathf.Sqrt(.036f * .036f - across * across) - floor) / along);
        }
        return Mathf.Min(.7f, lift);
    }
}
