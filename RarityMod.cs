using Meitou.Data.Fcs;
using Meitou.Modding;

namespace RarityRecolor;

/// <summary>
/// The mod's entry, named by "entry" in meitou.json.
/// </summary>
public sealed class RarityMod : IMod
{
    /// <summary>
    /// The record ids of weapons (graded by the weapon makers), of armour, crossbows and limbs (graded as armour), and of crossbows alone.
    /// </summary>
    internal static readonly HashSet<string> Weapons = [], Armours = [], Crossbows = [];

    /// <summary>
    /// Registers the patch and reads which records are weapons and armour.
    /// </summary>
    public void Initialize(ModContext context)
    {
        foreach (var r in context.Data.OfType(FcsRecordType.Weapon)) Weapons.Add(r.StringId);

        foreach (var r in context.Data.OfType(FcsRecordType.Crossbow))
        {
            Armours.Add(r.StringId);
            Crossbows.Add(r.StringId);
        }

        foreach (var type in new[] { FcsRecordType.Armour, FcsRecordType.LimbReplacement })
        {
            foreach (var r in context.Data.OfType(type)) Armours.Add(r.StringId);
        }

        ItemBorder.Apply(context);
        TextColour.Apply(context);
        context.Log($"RarityRecolor loaded: {Weapons.Count} weapons, {Armours.Count} armours and crossbows.");
    }
}
