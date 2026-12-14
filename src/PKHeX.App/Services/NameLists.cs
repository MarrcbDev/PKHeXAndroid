using System.Collections;
using PKHeX.Core;

namespace PKHeX.App.Services;

/// <summary>Nombres de objetos/movimientos/especies (inglés), cargados por reflexión desde GameInfo.</summary>
public static class NameLists
{
    private static string[]? _items;
    private static string[]? _moves;
    private static string[]? _abilities;

    public static string Item(int id) => Get(ref _items, id, "itemlist", "Item");
    public static string Move(int id) => Get(ref _moves, id, "movelist", "Move");
    public static string Ability(int id) => Get(ref _abilities, id, "abilitylist", "Ability");

    public static readonly string[] Natures =
    [
        "Fuerte (Hardy)", "Huraña (Lonely) +Atq −Def", "Audaz (Brave) +Atq −Vel", "Firme (Adamant) +Atq −AtEsp", "Pícara (Naughty) +Atq −DefEsp",
        "Osada (Bold) +Def −Atq", "Dócil (Docile)", "Plácida (Relaxed) +Def −Vel", "Agitada (Impish) +Def −AtEsp", "Floja (Lax) +Def −DefEsp",
        "Miedosa (Timid) +Vel −Atq", "Activa (Hasty) +Vel −Def", "Seria (Serious)", "Alegre (Jolly) +Vel −AtEsp", "Ingenua (Naive) +Vel −DefEsp",
        "Modesta (Modest) +AtEsp −Atq", "Afable (Mild) +AtEsp −Def", "Mansa (Quiet) +AtEsp −Vel", "Tímida (Bashful)", "Furiosa (Rash) +AtEsp −DefEsp",
        "Serena (Calm) +DefEsp −Atq", "Amable (Gentle) +DefEsp −Def", "Grosera (Sassy) +DefEsp −Vel", "Cauta (Careful) +DefEsp −AtEsp", "Rara (Quirky)",
    ];

    public static string Species(int id)
    {
        try { return SpeciesName.GetSpeciesName((ushort)id, 2); }
        catch { return $"#{id}"; }
    }

    private static string Get(ref string[]? cache, int id, params string[] members)
    {
        cache ??= Load(members);
        return id >= 0 && id < cache.Length && cache[id].Length > 0 ? cache[id] : $"#{id}";
    }

    private static string[] Load(string[] members)
    {
        try
        {
            var m = typeof(GameInfo).GetMethod("GetStrings", new Type[] { typeof(string) });
            var strings = m?.Invoke(null, new object[] { "en" });
            if (strings is null) return Array.Empty<string>();
            var t = strings.GetType();
            foreach (var name in members)
            {
                object? v = t.GetField(name)?.GetValue(strings) ?? t.GetProperty(name)?.GetValue(strings);
                if (v is IEnumerable e)
                    return e.Cast<object?>().Select(x => x?.ToString() ?? "").ToArray();
            }
        }
        catch
        {
            // sin nombres: se mostrará #id
        }
        return Array.Empty<string>();
    }
}
