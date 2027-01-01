using System;
using System.Collections.Generic;
using System.Linq;

namespace Baize;

public enum Mode { Frame, LineUp, Colours, Angles }
public enum Phase { Red, Colour, Clearance, Over }

/// What one stroke meant under the rules.
public sealed class Verdict
{
    public int Points, Penalty;
    public bool Foul, BreakEnded, InHand, FrameOver, FreeBall, NewBest;
    public int BreakScore;
    public string Text = "";
    public List<int> Respots = new();
    public List<int> Potted = new();
}

/// Single-player snooker frame. The player is always at the table: a miss ends the break
/// and the next visit starts from where the balls lie. Penalty points are kept apart.
public sealed class SnookerFrame
{
    public Mode Mode;
    public Phase Phase = Phase.Red;
    public int Next = 2;
    public bool FreeBall, Tainted, Record;
    public int Break, High, Score, Penalty, Visits = 1, Shots, Pots, Fouls;
    public List<int> BreakBalls = new();

    public static readonly string[] Names = { "White", "Red", "Yellow", "Green", "Brown", "Blue", "Pink", "Black" };
    public static string Name(int id) => Names[Table.IsRed(id) ? 1 : id];

    public void Start(Mode mode, Simulation sim)
    {
        Mode = mode;
        Phase = mode == Mode.Colours ? Phase.Clearance : Phase.Red;
        Next = 2; FreeBall = Tainted = Record = false;
        Break = High = Score = Penalty = Shots = Pots = Fouls = 0; Visits = 1; BreakBalls.Clear();
        Rack(mode, sim);
    }

    public static void Rack(Mode mode, Simulation sim)
    {
        const double pitch = 2 * Table.R + .00004;
        var (cx, cy) = mode == Mode.Frame ? (-.145, -1.19) : mode == Mode.LineUp ? (.20, .45) : (.13, -.80);
        sim.Add(0, cx, cy);
        for (int id = 2; id <= 7; id++) { var (x, y) = Table.Spot(id); sim.Add(id, x, y); }
        if (mode == Mode.Frame)
        {
            int n = 0;
            double apex = Table.PinkY + pitch + .0006;
            for (int row = 0; row < 5; row++)
                for (int j = 0; j <= row; j++, n++)
                    sim.Add(n == 0 ? 1 : 7 + n, (j - row * .5) * pitch, apex + row * pitch * Math.Sqrt(.75));
        }
        else if (mode == Mode.LineUp)
        {
            // All fifteen reds up the middle: six blue-pink, six pink-black, three behind the black.
            int n = 0;
            void Run(double from, double to, int count)
            {
                for (int i = 1; i <= count; i++, n++) sim.Add(n == 0 ? 1 : 7 + n, 0, from + (to - from) * i / (count + 1));
            }
            Run(0, Table.PinkY, 6);
            Run(Table.PinkY, Table.BlackY, 6);
            Run(Table.BlackY, Table.H - Table.R, 3);
        }
    }

    public int Reds(Simulation sim) => sim.Balls.Count(b => !b.Potted && Table.IsRed(b.Id));

    public bool IsOn(int id)
    {
        if (id == 0) return false;
        if (Mode == Mode.Angles) return true;
        if (FreeBall) return true;
        return Phase switch
        {
            Phase.Red => Table.IsRed(id),
            Phase.Colour => !Table.IsRed(id),
            Phase.Clearance => id == Next,
            _ => false
        };
    }

    public string OnText => Phase switch
    {
        _ when FreeBall => "Free ball",
        Phase.Red => "Red",
        Phase.Colour => "Any colour",
        Phase.Clearance => Name(Next),
        _ => "Frame over"
    };

    /// Most points still on the table from here, continuing the current break.
    public int Remaining(Simulation sim)
    {
        int reds = Reds(sim), colours = 0;
        if (Phase == Phase.Over) return 0;
        for (int id = Phase == Phase.Clearance ? Next : 2; id <= 7; id++) colours += id;
        return reds * 8 + colours + (Phase == Phase.Colour ? 7 : 0);
    }

    /// Called once everything has stopped. Applies respots to the simulation.
    public Verdict Judge(Simulation sim, int best, bool touching = false)
    {
        var v = new Verdict { Potted = sim.PottedOrder.ToList() };
        Shots++;
        int first = sim.First?.Id ?? -1;
        int onValue = Phase == Phase.Clearance ? Next : Phase == Phase.Colour && first >= 2 && first <= 7 ? first : 1;
        bool white = v.Potted.Contains(0);
        var objects = v.Potted.Where(i => i != 0).ToList();
        bool free = FreeBall && first > 0 && !(Phase == Phase.Red ? Table.IsRed(first) : first == Next);

        int nominated = Phase == Phase.Colour || free ? first : -1;
        bool Legal(int id) => free && id == first || Phase switch
        {
            Phase.Red => Table.IsRed(id),
            Phase.Colour => id == nominated,
            _ => id == Next
        };

        string foul = "";
        int penalty = Math.Max(4, onValue);
        if (first < 0 && !touching) foul = "no ball hit";
        else if (first >= 0 && !IsOn(first)) { foul = $"{Name(first).ToLower()} hit first"; penalty = Math.Max(penalty, Table.Value(first)); }
        foreach (int id in objects.Where(i => !Legal(i)))
        {
            penalty = Math.Max(penalty, Table.Value(id));
            if (foul == "") foul = $"{Name(id).ToLower()} potted";
        }
        if (white) foul = foul == "" ? "in-off" : foul + ", in-off";

        bool wasRed = Phase == Phase.Red, wasColour = Phase == Phase.Colour, clearance = Phase == Phase.Clearance;
        FreeBall = false;
        bool nextDown = clearance && objects.Contains(Next);
        foreach (int id in objects)
        {
            if (Table.IsRed(id)) continue;
            bool stays = foul == "" && clearance && id == Next;
            if (!stays) v.Respots.Add(id);
        }

        if (foul == "")
        {
            int made = objects.Count(Legal);
            if (made > 0)
            {
                foreach (int id in objects)
                {
                    int value = free && id == first ? (clearance ? Next : 1) : Table.Value(id);
                    v.Points += value; BreakBalls.Add(Table.IsRed(id) || free && id == first && !clearance ? 1 : id);
                }
                Pots++;
                Break += v.Points; Score += v.Points;
                if (Break > High) High = Break;
                v.NewBest = !Tainted && Break > best; Record |= v.NewBest;
            }
            else v.BreakEnded = true;

            if (wasRed && made > 0) Phase = Phase.Colour;
            else if (wasRed || wasColour) Phase = Reds(sim) > 0 ? Phase.Red : Phase.Clearance;
            else if (nextDown && ++Next > 7) { Phase = Phase.Over; v.FrameOver = true; }
            v.Text = made > 0 ? (objects.Count == 1 ? $"{Name(objects[0])}  +{v.Points}" : $"{objects.Count} balls  +{v.Points}") : "No pot";
        }
        else
        {
            v.Foul = v.BreakEnded = true; v.Penalty = penalty; v.InHand = white;
            Penalty += penalty; Fouls++;
            v.Text = $"Foul, {foul}  ·  {penalty} away";
            if (wasColour || wasRed) Phase = Reds(sim) > 0 ? Phase.Red : Phase.Clearance;
            // The frame ends on a foul only when the black is the last ball.
            if (clearance && Next == 7) { Phase = Phase.Over; v.FrameOver = true; }
        }
        v.BreakScore = Break;
        // Highest values first claim their spots.
        foreach (int id in v.Respots.Distinct().OrderByDescending(i => i)) sim.Respot(id);
        if (v.Foul && !v.FrameOver && !v.InHand && Snookered(sim)) FreeBall = v.FreeBall = true;
        if (v.BreakEnded || v.FrameOver) EndBreak();
        return v;
    }

    void EndBreak()
    {
        if (Phase != Phase.Over) { Break = 0; BreakBalls.Clear(); Visits++; }
    }

    /// True when no ball on can be hit on both its edges in a straight line.
    /// Balls on never snooker each other, so a tight pack of reds is not a snooker.
    public bool Snookered(Simulation sim)
    {
        var white = sim.Cue;
        if (white.Potted) return false;
        bool On(int id) => Phase == Phase.Red ? Table.IsRed(id) : Phase == Phase.Clearance ? id == Next : !Table.IsRed(id);
        foreach (var b in sim.Balls)
        {
            if (b.Potted || b.Id == 0 || !On(b.Id)) continue;
            if (Aim.EdgeOpen(sim, white, b, -1, On) && Aim.EdgeOpen(sim, white, b, 1, On)) return false;
        }
        return true;
    }
}
