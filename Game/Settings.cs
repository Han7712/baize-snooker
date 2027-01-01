using Godot;
using System.Collections.Generic;
using System.Linq;

/// Preferences, records and the unfinished frame. One plain file in user data.
public sealed class Settings
{
    public string Path = "user://baize4.cfg";
    readonly ConfigFile file = new();
    public bool Disabled;

    public bool Guide, Report = true, Follow = true, Grain = true;
    public int After = 0;               // 0 stand and face a ball, 1 go straight down, 2 table view
    public float Volume = .9f, Sight = .95f, Fine = 1f, Fast = 1f, Lean = .05f;
    public int Shots, Pots, Frames, Fifties, Centuries;
    public int[] Best = new int[3];
    public List<int> Recent = new();    // latest breaks of 10 or more
    public bool Seen;
    public string[] Saved = { "", "", "" };   // unfinished frame of each mode

    public void Load()
    {
        if (Disabled || file.Load(Path) != Error.Ok) return;
        T Get<[MustBeVariant] T>(string key, T d) => file.GetValue("v", key, Variant.From(d)).As<T>();
        Guide = Get("guide", Guide); Report = Get("report", Report); Follow = Get("follow", Follow); Grain = Get("grain", Grain);
        After = Get("after", After); Volume = Get("volume", Volume); Sight = Get("sight", Sight); Fine = Get("aim", Fine); Fast = Get("fast", Fast);
        Lean = Get("lean", Lean); Shots = Get("shots", 0); Pots = Get("pots", 0); Frames = Get("frames", 0);
        Fifties = Get("fifties", 0); Centuries = Get("centuries", 0); Seen = Get("seen", false); var saved = Get("unfinished", System.Array.Empty<string>()); if (saved.Length == 3) Saved = saved;
        var best = Get("best", new int[3]); if (best.Length == 3) Best = best;
        Recent = Get("recent", System.Array.Empty<int>()).ToList();
    }

    public void Save()
    {
        if (Disabled) return;
        void Set(string key, Variant v) => file.SetValue("v", key, v);
        Set("guide", Guide); Set("report", Report); Set("follow", Follow); Set("grain", Grain);
        Set("after", After); Set("volume", Volume); Set("sight", Sight); Set("aim", Fine); Set("fast", Fast); Set("lean", Lean);
        Set("shots", Shots); Set("pots", Pots); Set("frames", Frames); Set("fifties", Fifties); Set("centuries", Centuries);
        Set("seen", Seen); Set("unfinished", Saved); Set("best", Best); Set("recent", Recent.ToArray());
        file.Save(Path);
    }

    /// The full frame first, otherwise whichever practice was left open.
    public int Unfinished => System.Array.FindIndex(Saved, s => s != "");

    public void Record(int points)
    {
        if (points >= 10) { Recent.Add(points); if (Recent.Count > 24) Recent.RemoveAt(0); }
        if (points >= 100) Centuries++; else if (points >= 50) Fifties++;
    }
}
