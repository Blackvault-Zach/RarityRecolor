using System.Numerics;

namespace RarityRecolor;

/// <summary>
/// Maps an item's gear level to its maker's colour and its rank within the maker.
/// </summary>
static class Grades
{
    /// <summary>
    /// The weapon makers, worst first: the first level each one covers and its colour (RGB).
    /// </summary>
    static readonly (int From, Vector3 Colour)[] s_weaponMakers =
    [
        (0, new(0.55f, 0.55f, 0.55f)),   // Unknown: Rusted Junk, Rusting Blade, Mid-Grade Salvage (5 to 15)
        (20, new(0.80f, 0.62f, 0.38f)),  // Ancient: Old Refitted Blade, Refitted Blade (20, 25)
        (30, new(0.35f, 0.85f, 0.45f)),  // Catun No.1 to 3 (30 to 40)
        (50, new(0.30f, 0.65f, 1.00f)),  // Skeleton Smiths Mk I to III (50 to 60)
        (70, new(1.00f, 0.55f, 0.15f)),  // Edgewalkers (orange) Edge Type 1 to 3 (70 to 80)
        (100, new(1.00f, 0.15f, 0.15f)), // Meitou (100)
    ];

    /// <summary>
    /// The armour grades, worst first: the first level each covers and its colour.
    /// </summary>
    static readonly (int From, Vector3 Colour)[] s_armourGrades =
    [
        (0, new(0.45f, 0.45f, 0.45f)),   // Prototype (5)
        (20, new(0.75f, 0.70f, 0.62f)),  // Shoddy (20)
        (40, new(0.25f, 0.60f, 0.80f)),  // Standard (40)
        (60, new(0.40f, 0.95f, 0.50f)),  // High (60)
        (80, new(1.00f, 0.92f, 0.10f)),  // Specialist (80)
        (95, new(0.75f, 0.45f, 1.00f)),  // Masterwork (95)
    ];

    /// <summary>
    /// The level of the top weapon grade (Meitou), whose border shimmers.
    /// </summary>
    public const int Top = 100;

    /// <summary>
    /// The shimmer's colour now: the grade's colour (red) fading to white and back over three seconds.
    /// </summary>
    public static Vector4 Shimmer(Vector4 colour)
    {
        float t = (Environment.TickCount64 % 3000) / 3000f;
        float k = 0.5f - 0.5f * MathF.Cos(t * MathF.Tau);
        return Vector4.Lerp(colour, Vector4.One, k);
    }

    /// <summary>
    /// The border colour and pips (0 for none) of a weapon of <paramref name="level"/>; none (null) for level 0.
    /// </summary>
    public static (Vector4 Colour, int Pips)? Weapon(int level)
    {
        if (level <= 0) return null;

        int maker = Index(s_weaponMakers, level);
        int first = s_weaponMakers[maker].From;
        int rank = maker is 0 or 5 ? 0 : (level - first) / 5 + 1;
        return (Shade(s_weaponMakers[maker].Colour, rank), Math.Min(rank, 3));
    }

    /// <summary>
    /// The border colour of armour of <paramref name="level"/>; none (null) for level 0.
    /// </summary>
    public static (Vector4 Colour, int Pips)? Armour(int level) =>
        level <= 0 ? null : (Shade(s_armourGrades[Index(s_armourGrades, level)].Colour, 0), 0);

    /// <summary>
    /// The last entry whose start is at or below <paramref name="level"/>.
    /// </summary>
    static int Index((int From, Vector3 Colour)[] table, int level)
    {
        int at = 0;
        for (int i = 0; i < table.Length; i++)
        {
            if (table[i].From <= level) at = i;
        }

        return at;
    }

    /// <summary>
    /// A colour a step brighter for each rank within its maker (rank 0: as it is).
    /// </summary>
    static Vector4 Shade(Vector3 c, int rank)
    {
        float k = rank switch { 1 => 0.8f, 2 => 0.92f, 3 => 1.05f, _ => 1f };
        var v = Vector3.Clamp(c * k, Vector3.Zero, Vector3.One);
        return new(v, 1f);
    }
}
