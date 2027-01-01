namespace Baize;

/// Single source of truth for the table. Tools/Art/club.py parses the constants
/// in this file, so the visible cushions and the physical cushions cannot drift apart.
/// Metres. Origin at the blue spot, +Y towards the black, +X to the right seen from baulk.
public static class Table
{
    public const double R = 0.02625;
    public const double W = 0.889;
    public const double H = 1.7845;

    // Cushion noses end at Gap from the pocket and continue as an arc of radius Jaw.
    // Corner throat: sqrt2*(Gap+Jaw)-2*Jaw = 86 mm. Middle throat: 2*(Gap-Jaw) = 88 mm.
    public const double CornerJaw = 0.070;
    public const double CornerGap = 0.08981;
    public const double MiddleJaw = 0.030;
    public const double MiddleGap = 0.074;

    // Edge of the slate: a circle whose centre sits outside the playing area.
    public const double CornerDropOut = 0.028;
    public const double CornerDrop = 0.048;
    public const double MiddleDropOut = 0.062;
    public const double MiddleDrop = 0.050;

    // Leather at the back of the pocket, centred on the cushion line intersection.
    public const double CornerBack = 0.066;
    public const double MiddleBack = 0.062;

    public const double Baulk = -1.0475;
    public const double DRadius = 0.292;
    public const double PinkY = 0.89225;
    public const double BlackY = 1.4605;
    public const double NoseHeight = 0.03675;   // 7R/5, Mathavan et al. 2010

    public static readonly (double X, double Y)[] Pockets =
    {
        (-W, -H), (W, -H), (-W, 0), (W, 0), (-W, H), (W, H)
    };
    public static readonly string[] PocketNames = { "Left baulk pocket", "Right baulk pocket", "Left middle", "Right middle", "Top left pocket", "Top right pocket" };

    public static (double X, double Y) Spot(int id) => id switch
    {
        2 => (DRadius, Baulk),
        3 => (-DRadius, Baulk),
        4 => (0, Baulk),
        5 => (0, 0),
        6 => (0, PinkY),
        7 => (0, BlackY),
        _ => (0, 0)
    };
    public static bool IsRed(int id) => id == 1 || id > 7;
    public static int Value(int id) => id is >= 2 and <= 7 ? id : 1;
}
