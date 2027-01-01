using Godot;
using Baize;
using System;
using System.Collections.Generic;

/// The original club sound from the third version, note for note: same recordings, same
/// mixing rules. Only the plumbing changed, so the game can drive it from outside.
public partial class Soundscape : Node
{
    public bool Muted;
    public float Volume = 1f;

    readonly Dictionary<string, AudioStreamWav[]> bank = new();
    readonly Dictionary<string, int> lastTake = new();
    readonly AudioStreamPlayer3D[] voices = new AudioStreamPlayer3D[32], rolls = new AudioStreamPlayer3D[22], slides = new AudioStreamPlayer3D[22];
    readonly List<(Impact e, float tip)> contacts = new(48);
    readonly float[] entrySpeeds = new float[22];
    AudioStreamPlayer ambience;
    AudioStreamPlayer3D bridge;
    AudioListener3D ears;
    int channel, drawFrames;
    float burst, masterFade, ambienceFade, held;
    bool closed, slow, live;

    const float R = .02625f;
    static Vector3 P(double x, double y, double h = R) => new((float)x, (float)h, -(float)y);
    static AudioStreamWav Wav(string path) => GD.Load<AudioStreamWav>("res://Sound/" + path + ".wav");
    static AudioStreamWav Loop(string name, int samples)
    {
        var a = Wav(name); a.LoopMode = AudioStreamWav.LoopModeEnum.Forward; a.LoopBegin = 0; a.LoopEnd = samples; return a;
    }
    AudioStreamPlayer3D Voice(AudioStreamWav loop = null)
    {
        var v = new AudioStreamPlayer3D { AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.Disabled, PanningStrength = 1.18f, MaxDb = 0, VolumeDb = -80, AttenuationFilterDb = 0 };
        if (loop != null) v.Stream = loop;
        AddChild(v);
        return v;
    }

    public override void _Ready()
    {
        void Bank(string key, int n) { var list = bank[key] = new AudioStreamWav[n]; for (int i = 0; i < n; i++) list[i] = Wav(key + i); }
        foreach (var key in new[] { "cue", "ball", "rail", "jaw", "drop", "net" }) Bank(key, 6);
        Bank("cluster", 3); Bank("tip", 2); Bank("swish", 2);
        AudioServer.AddBusEffect(0, new AudioEffectReverb { RoomSize = .39f, Damping = .67f, Spread = .83f, PredelayMsec = 14, Dry = 1, Wet = .079f });
        AudioServer.AddBusEffect(0, new AudioEffectHardLimiter { CeilingDb = -1.25f });
        ears = new AudioListener3D(); AddChild(ears); ears.MakeCurrent();
        for (int i = 0; i < voices.Length; i++) voices[i] = Voice();
        var roll = Loop("roll", 144000); var slide = Loop("slide", 144000);
        for (int i = 0; i < 22; i++) { rolls[i] = Voice(roll); slides[i] = Voice(slide); }
        bridge = Voice(Loop("draw", 144000));
        ambience = new AudioStreamPlayer { Stream = Loop("room", 768000), VolumeDb = -80 };
        AddChild(ambience);
        AudioServer.SetBusVolumeDb(0, -80);
        ambience.Play();
    }

    public void Silence()
    {
        foreach (var v in voices) v.Stop();
        foreach (var v in rolls) v.Stop();
        foreach (var v in slides) v.Stop();
        bridge.Stop(); burst = 0; contacts.Clear(); Array.Clear(entrySpeeds);
    }
    public void Shutdown() { closed = true; Silence(); ambience.Stop(); }
    public void Ui(string kind) { }

    public void Contact(Impact e, float tipOffset)
    {
        if (e.Kind == "drop") entrySpeeds[e.A] = (float)e.Speed;
        if (!Muted && (e.Speed > .018 || e.Kind == "drop")) contacts.Add((e, tipOffset));
    }

    float DistanceLoss(Vector3 pos) => Mathf.LinearToDb(1 + .31f * Math.Max(0, pos.DistanceTo(ears.Position) - .78f));

    void OneShot(string kind, Vector3 pos, float db, float rate, int layer = 0)
    {
        int take = layer;
        if (kind != "cluster")
        {
            take += GD.RandRange(0, 1);
            if (lastTake.TryGetValue(kind, out int prev) && take == prev) take ^= 1;
            lastTake[kind] = take;
        }
        var player = voices[channel];
        channel = (channel + 1) % voices.Length;
        player.Stream = bank[kind][take];
        player.Position = pos;
        player.PitchScale = rate * (float)GD.RandRange(.982, 1.018) * (slow ? .82f : 1);
        player.VolumeDb = Math.Min(-1.8f, db - DistanceLoss(pos));
        player.Play();
    }

    void Play(Impact e, float tip, float trim = 0)
    {
        float s = (float)e.Speed;
        if (e.Kind == "net") s = 1.05f + .34f * Math.Min(entrySpeeds[e.A], 3.2f);
        if (e.Kind == "drop") s = Math.Max(.23f, s);
        float reference = e.Kind switch { "cue" => 2.60f, "drop" => 1.48f, "net" => 1.55f, _ => 1.8f };
        float force = Math.Clamp(s / reference, .01f, 2.1f);
        float level = e.Kind switch { "cue" => -5.8f, "ball" => -2f, "rail" => -10.8f, "jaw" => -10f, "drop" => -5.9f, _ => -15f };
        float db = level + trim + Mathf.LinearToDb(Mathf.Pow(force, force > 1 ? .41f : .68f));
        int layer = force < .55f ? 0 : force < 1.27f ? 2 : 4;
        float rate = .966f + .038f * Mathf.Sqrt(force);
        var point = P(e.X, e.Y);
        if (e.Kind == "net") point.Y -= .146f;
        if (e.Kind == "cue")
        {
            float offset = Math.Min(1, tip);
            rate *= 1 - .041f * offset;
            OneShot("tip", point, db - 22 + offset * 10, 1.02f + .08f * offset);
        }
        OneShot(e.Kind, point, db, rate, layer);
    }

    void Mix(float dt)
    {
        burst *= Mathf.Exp(-dt / .065f);
        if (contacts.Count == 0) return;
        Impact main = default, runner = default; int count = 0;
        foreach (var (e, tip) in contacts)
        {
            if (e.Kind != "ball") { Play(e, tip); continue; }
            if (e.Speed < .038) continue;
            count++;
            if (e.Speed > main.Speed) { runner = main; main = e; } else if (e.Speed > runner.Speed) runner = e;
        }
        if (count > 0)
        {
            float headroom = Mathf.LinearToDb(1 + .46f * burst);
            Play(main, 0, -headroom - (count > 1 ? 1.6f : 0));
            if (count == 2) Play(runner, 0, -headroom - 4.5f);
            else if (count > 2)
            {
                float gain = Mathf.LinearToDb(Math.Clamp((float)runner.Speed / 1.8f, .03f, 1.55f)) * .57f;
                OneShot("cluster", P(runner.X, runner.Y), -7.4f + gain - headroom, 1, count < 6 ? 0 : count < 12 ? 1 : 2);
            }
            burst = Math.Min(4, burst + Math.Min(2.1f, count * .31f));
        }
        contacts.Clear();
    }

    static float Ease(float current, float target, float dt, float tau) => Mathf.Lerp(current, target, 1 - Mathf.Exp(-dt / tau));

    void Friction(AudioStreamPlayer3D v, Vector3 pos, float target, float pitch, float phase, float dt)
    {
        bool on = v.Playing;
        if (!on && target <= .00018f) return;
        target *= Mathf.DbToLinear(-DistanceLoss(pos));
        float old = on ? Mathf.DbToLinear(v.VolumeDb) : 0, level = Ease(old, target, dt, target > old ? .018f : .039f);
        if (level < .00014f && target <= 0) { v.Stop(); return; }
        if (target > 0) v.Position = pos;
        v.VolumeDb = Mathf.LinearToDb(Math.Max(level, .0001f));
        v.PitchScale = on ? Ease(v.PitchScale, pitch, dt, .042f) : pitch;
        if (!on) v.Play(phase);
    }

    public void Swish(float power, Vector3 at) { if (!Muted) OneShot("swish", at, -36 + power * 12, .79f + .44f * power); }

    public void Drawing(bool on, float power, Vector3 at)
    {
        float dt = (float)GetProcessDeltaTime();
        held = on ? held + dt : 0;
        float gain = on && !Muted ? .023f * Mathf.SmoothStep(0, .14f, held) * (1 - Mathf.SmoothStep(.81f, 1, power)) : 0;
        Friction(bridge, at, gain, .78f + .25f * power, .3f, dt);
    }

    public void Frame(float dt, IReadOnlyList<Ball> balls, bool rolling, Transform3D listener, float timeScale)
    {
        if (closed) return;
        slow = timeScale < .95f; live = rolling;
        ears.Transform = listener;
        float goal = Muted ? 0 : Volume * Volume / .81f;      // .9 on the slider is the original level
        masterFade = Ease(masterFade, goal, dt, .033f);
        AudioServer.SetBusVolumeDb(0, Mathf.LinearToDb(Math.Max(masterFade, .0001f)));
        AudioServer.SetBusMute(0, masterFade < .0004f && goal <= 0);
        ambienceFade = Ease(ambienceFade, live ? .76f : 1, dt, .26f);
        ambience.VolumeDb = -27 + Mathf.LinearToDb(Math.Max(.001f, ambienceFade));
        Mix(dt);
        float fold = 1 / Mathf.Sqrt(1 + .33f * burst);
        foreach (var b in balls)
        {
            var roll = rolls[b.Id]; var slide = slides[b.Id];
            bool on = live && !Muted && b.Live;
            if (!on && !roll.Playing && !slide.Playing) continue;
            float speed = on ? (float)Math.Sqrt(b.Speed2) : 0;
            double sx = b.VX - Simulation.R * b.WY, sy = b.VY + Simulation.R * b.WX;
            float slip = on ? (float)Math.Sqrt(sx * sx + sy * sy) : 0;
            float rollGain = .068f * Mathf.Pow(Math.Clamp(speed * .50f, 0, 1.42f), .76f) * fold;
            float slideGain = .043f * Mathf.Pow(Math.Clamp(slip * .52f, 0, 1.7f), .63f) * fold;
            float stretch = slow ? .79f : 1;
            var at = P(b.X, b.Y, b.Z + R);
            Friction(roll, at, rollGain, stretch * Math.Min(1.57f, .46f + .41f * Mathf.Sqrt(speed)), b.Id * 1.618f % 2.5f, dt);
            Friction(slide, at, slideGain, stretch * Math.Min(1.46f, .63f + .27f * Mathf.Sqrt(slip)), (b.Id * 1.317f + .62f) % 2.7f, dt);
        }
    }
}
