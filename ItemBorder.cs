using System.Numerics;
using System.Reflection;
using HarmonyLib;
using Meitou.Data.Ui;
using Meitou.Modding;

namespace RarityRecolor;

/// <summary>
/// A coloured frame, a light tint and rank pips on the item cells of the inventory, trader and machine grids: a postfix on <c>ItemCells.AddItemCell</c> adds
/// controls to the list the cell was built into.
/// </summary>
static class ItemBorder
{
    /// <summary>
    /// The frame colour of every item but a Meitou weapon.
    /// </summary>
    static readonly Vector4 Neutral = new(0.80f, 0.75f, 0.60f, 1f);

    /// <summary>
    /// The patched method.
    /// </summary>
    const string Cell = "Meitou.Game.Ui.ItemCells:AddItemCell";

    /// <summary>
    /// The item tip's <c>Level</c> property, found once.
    /// </summary>
    static PropertyInfo? s_level;

    /// <summary>
    /// Applies the patch; a failure is logged and leaves the cells as they are.
    /// </summary>
    public static void Apply(ModContext context)
    {
        try
        {
            var target = AccessTools.Method(Cell);
            if (target is null)
            {
                context.LogError("ItemCells.AddItemCell was not found; no item borders");
                return;
            }

            context.Harmony.Patch(target, postfix: new HarmonyMethod(typeof(ItemBorder), nameof(After)));
            context.Log("item borders patched in");
        }
        catch (Exception e)
        {
            context.LogError("item borders not patched: " + e);
        }
    }

    /// <summary>
    /// After <c>AddItemCell</c>: the frame and pips of a weapon or armour cell.
    /// </summary>
    static void After(List<UiControl> controls, string name, UiRect area, string record, object? tip, UiRect? clip)
    {
        if (tip is null) return;

        s_level ??= tip.GetType().GetProperty("Level");
        if (s_level?.GetValue(tip) is not int level) return;

        var look = RarityMod.Weapons.Contains(record) ? Grades.Weapon(level) : RarityMod.Armours.Contains(record) ? Grades.Armour(level) : null;
        if (look is not { } l) return;

        if (level >= Grades.Top && RarityMod.Weapons.Contains(record)) l = (Grades.Shimmer(l.Colour), l.Pips);

        const float edge = 2f, tint = 0.10f;
        bool meitou = level >= Grades.Top && RarityMod.Weapons.Contains(record);
        var frame = meitou ? l.Colour : Neutral;

        // The tint goes right after the cell's dark ground, under the icon.
        int ground = controls.FindIndex(c => c.Name == name + "-background");
        controls.Insert(ground + 1, new(name + "-rr-tint", "Widget", area, "", "", "", true, new Dictionary<string, string>(),
            new Vector4(l.Colour.X, l.Colour.Y, l.Colour.Z, tint), Pickable: false, Clip: clip));
        Add(controls, name + "-rr-t", new(area.X, area.Y, area.Width, edge), frame, clip);
        Add(controls, name + "-rr-b", new(area.X, area.Y + area.Height - edge, area.Width, edge), frame, clip);
        Add(controls, name + "-rr-l", new(area.X, area.Y, edge, area.Height), frame, clip);
        Add(controls, name + "-rr-r", new(area.X + area.Width - edge, area.Y, edge, area.Height), frame, clip);
        if (meitou) AddMeitou(controls, name, area, clip);

        AddStars(controls, name, area, l.Pips, clip);
    }

    /// <summary>
    /// The gold of the rank stars: one colour for every maker, so the rank reads at a glance (the maker is the frame's colour).
    /// </summary>
    static readonly Vector4 Gold = new(1f, 0.85f, 0.22f, 1f);

    /// <summary>
    /// The rank as gold slashes (/, //, ///) in the top left corner of a cell: lettering, so the strokes are smooth, with a soft shadow under it and a pale
    /// edge of light on top for body; no plate and no border.
    /// </summary>
    static void AddStars(List<UiControl> controls, string name, UiRect area, int count, UiRect? clip)
    {
        if (count <= 0) return;

        string text = new('/', count);
        var box = new UiRect(area.X + 5, area.Y + 1, 12 + count * 11, 24);

        // Text colours must be opaque (a see-through colour is drawn black): a dark shadow, the bright gold body, and a pale highlight a half pixel up and left, which leaves a thin gold edge on the lower right.
        Layer(controls, name + "-rr-sh", new(box.X + 1.5f, box.Y + 2f, box.Width, box.Height), text, new(0.08f, 0.05f, 0.02f, 1f), clip);
        Layer(controls, name + "-rr-gold", box, text, Gold, clip);
        Layer(controls, name + "-rr-lit", new(box.X - 0.6f, box.Y - 0.6f, box.Width, box.Height), text, new(1f, 0.97f, 0.72f, 1f), clip);
    }

    /// <summary>
    /// One layer of the rank lettering.
    /// </summary>
    static void Layer(List<UiControl> controls, string name, UiRect rect, string text, Vector4 colour, UiRect? clip)
    {
        var font = new Dictionary<string, string>
        {
            ["FontName"] = "Kenshi_StandardFont_Medium",
            ["TextAlign"] = "Left VCenter",
            ["TextColour"] = FormattableString.Invariant($"{colour.X} {colour.Y} {colour.Z}"),
        };
        controls.Add(new(name, "TextBox", rect, text, "", "", true, font, Vector4.Zero, TextColour: colour, Pickable: false, TextScale: 1.9f, Clip: clip));
    }

    /// <summary>
    /// The one-of-a-kind show of a Meitou weapon: a white comet that streaks down the icon at a random place every 4 seconds, with a fading tail, and three sparkles that twinkle at random places on it.
    /// </summary>
    static void AddMeitou(List<UiControl> controls, string name, UiRect area, UiRect? clip)
    {
        long now = Environment.TickCount64;
        float w = area.Width, h = area.Height;
        long shot = now / 4000;
        float phase = now % 4000 / 900f;
        if (phase < 1f)
        {
            uint a = Hash(name, shot, 1);
            float x0 = area.X + 4 + a % 1000 / 1000f * Math.Max(1, w - 8), drift = (a / 1000 % 1000 / 1000f - 0.5f) * Math.Min(w, 24f);
            var from = new Vector2(x0, area.Y + 2);
            var to = new Vector2(Math.Clamp(x0 + drift, area.X + 3, area.X + w - 3), area.Y + h - 2);
            const int tail = 8;
            for (int i = 0; i < tail; i++)
            {
                float p = phase - i * 0.04f;
                if (p < 0) continue;

                var at = Vector2.Lerp(from, to, p);
                float fade = (1f - i / (float)tail) * (1f - phase * phase);
                Add(controls, $"{name}-rr-c{i}", new(at.X - 2, at.Y - 2, 4, 4), new(1f, 0.95f - i * 0.08f, 0.8f - i * 0.1f, fade), clip);
            }
        }

        for (int i = 0; i < 3; i++)
        {
            long bucket = (now + i * 233) / 700;
            uint hash = Hash(name, bucket, 10 + i);
            float a = MathF.Sin((now + i * 233) % 700 / 700f * MathF.PI);
            float x = area.X + 3 + hash % 1000 / 1000f * Math.Max(1, w - 9);
            float y = area.Y + 3 + hash / 1000 % 1000 / 1000f * Math.Max(1, h - 9);
            var white = new Vector4(1, 1, 1, a);
            Add(controls, $"{name}-rr-s{i}h", new(x - 3, y, 7, 1), white, clip);
            Add(controls, $"{name}-rr-s{i}v", new(x, y - 3, 1, 7), white, clip);
        }
    }

    /// <summary>
    /// A pseudo-random number from a cell's name, a time bucket and a slot.
    /// </summary>
    static uint Hash(string name, long bucket, int slot) => unchecked((uint)(name.GetHashCode() * 31 + bucket * 2654435761L + slot * 40503));

    /// <summary>
    /// A filled, unpickable rectangle.
    /// </summary>
    static void Add(List<UiControl> controls, string name, UiRect rect, Vector4 colour, UiRect? clip) =>
        controls.Add(new(name, "Widget", rect, "", "", "", true, new Dictionary<string, string>(), colour, Pickable: false, Clip: clip));
}
