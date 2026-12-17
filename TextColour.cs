using System.Collections;
using System.Globalization;
using System.Numerics;
using System.Reflection;
using HarmonyLib;
using Meitou.Modding;

namespace RarityRecolor;

/// <summary>
/// The grade colours on text: a weapon's grade line in its tooltip (<c>TooltipRuntime.AddGradeRows</c>) and a ground item's name label
/// (<c>GroundItemPicks.ItemLabelColour</c>). Both are patched by reflection; a game whose code has changed gets no patch and a line in the log.
/// </summary>
static class TextColour
{
    /// <summary>
    /// The patched methods.
    /// </summary>
    const string GradeRows = "Meitou.Game.Ui.TooltipRuntime:AddGradeRows", LabelColour = "Meitou.Game.Ui.GroundItemPicks:ItemLabelColour";

    /// <summary>
    /// Members read by reflection, found once.
    /// </summary>
    static PropertyInfo? s_tipLevel, s_tipRecord, s_keyColour, s_groundType, s_groundLevel, s_groundRecord;

    /// <summary>
    /// <c>ItemInstance.GearLevelOf(type, level)</c>.
    /// </summary>
    static MethodInfo? s_gearLevel;

    /// <summary>
    /// Applies the patches; a failure is logged and leaves that text as it is.
    /// </summary>
    public static void Apply(ModContext context)
    {
        Patch(context, GradeRows, nameof(AfterGradeRows), "tooltip grade line");
        Patch(context, LabelColour, nameof(AfterLabelColour), "ground label");
    }

    /// <summary>
    /// Puts postfix <paramref name="postfix"/> on <paramref name="method"/>.
    /// </summary>
    static void Patch(ModContext context, string method, string postfix, string what)
    {
        try
        {
            var target = AccessTools.Method(method);
            if (target is null)
            {
                context.LogError($"{what}: code not found; not recoloured");
                return;
            }

            context.Harmony.Patch(target, postfix: new HarmonyMethod(typeof(TextColour), postfix));
            context.Log($"{what} recolour patched in");
        }
        catch (Exception e)
        {
            context.LogError($"{what} not patched: " + e);
        }
    }

    /// <summary>
    /// After <c>AddGradeRows(lines, t, type, model, research)</c>: a weapon's or crossbow's grade line (the last line added) in its colour.
    /// </summary>
    static void AfterGradeRows(IList lines, object t, string? model)
    {
        try
        {
            if (lines.Count == 0) return;

            s_tipLevel ??= t.GetType().GetProperty("Level");
            s_tipRecord ??= t.GetType().GetProperty("Record");
            if (s_tipLevel?.GetValue(t) is not int level || s_tipRecord?.GetValue(t) is not string record) return;
            if (model is null ? !RarityMod.Crossbows.Contains(record) : !RarityMod.Weapons.Contains(record)) return;

            if (Look(record, level) is not { } colour) return;

            object last = lines[lines.Count - 1]!;
            s_keyColour ??= last.GetType().GetProperty("KeyColour");
            if (s_keyColour is null) return;

            object copy = last.GetType().GetMethod("<Clone>$")?.Invoke(last, null) ?? last;
            s_keyColour.SetValue(copy, Ink(colour));
            lines[lines.Count - 1] = copy;
        }
        catch (Exception)
        {
            // A tooltip line that cannot be recoloured keeps the game's colour.
        }
    }

    /// <summary>
    /// After <c>ItemLabelColour(ground)</c>: a weapon's or armour's label in its grade colour.
    /// </summary>
#pragma warning disable IDE1006 // Harmony finds the result by this exact name
    static void AfterLabelColour(object g, ref string __result)
#pragma warning restore IDE1006
    {
        try
        {
            s_groundType ??= g.GetType().GetProperty("Type");
            s_groundLevel ??= g.GetType().GetProperty("Level");
            s_groundRecord ??= g.GetType().GetProperty("Record");
            s_gearLevel ??= AccessTools.TypeByName("Meitou.Simulation.Items.ItemInstance")?.GetMethod("GearLevelOf");
            if (s_groundRecord?.GetValue(g) is not string record || s_gearLevel is null) return;
            if (s_gearLevel.Invoke(null, [s_groundType?.GetValue(g), s_groundLevel?.GetValue(g)]) is not int level) return;

            if (Look(record, level) is { } colour) __result = Ink(colour);
        }
        catch (Exception)
        {
            // A label that cannot be recoloured keeps the game's colour.
        }
    }

    /// <summary>
    /// The colour of a weapon or armour of <paramref name="level"/> (shimmering for the top weapon grade); null for anything else.
    /// </summary>
    static Vector4? Look(string record, int level)
    {
        bool weapon = RarityMod.Weapons.Contains(record);
        if (!weapon && !RarityMod.Armours.Contains(record)) return null;

        if ((weapon ? Grades.Weapon(level) : Grades.Armour(level)) is not { } look) return null;

        return weapon && level >= Grades.Top ? Grades.Shimmer(look.Colour) : look.Colour;
    }

    /// <summary>
    /// A colour as MyGUI's "r g b".
    /// </summary>
    static string Ink(Vector4 c) => string.Join(' ', new[] { c.X, c.Y, c.Z }.Select(f => f.ToString("0.###", CultureInfo.InvariantCulture)));
}
