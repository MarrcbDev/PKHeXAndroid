using PKHeX.Core;

namespace PKHeX.App.Services;

/// <summary>Nombres de objetos/movimientos/especies (inglés) según el juego del save.</summary>
public static class NameLists
{
    private static string[] _items = [];
    private static string[] _moves = [];
    private static string[] _abilities = [];

    public static IReadOnlyList<ComboItem> ItemOptions { get; private set; } = [];
    public static IReadOnlyList<ComboItem> MoveOptions { get; private set; } = [];
    public static IReadOnlyList<ComboItem> AbilityList { get; private set; } = [];

    /// <summary>Carga nombres y opciones válidas para el juego del save abierto.</summary>
    public static void Load(SaveFile sav)
    {
        var strings = GameInfo.GetStrings("en");
        var filtered = new FilteredGameDataSource(sav, new GameDataSource(strings));
        // Los IDs de objetos cambian según la generación.
        _items = strings.GetItemStrings(sav.Context, sav.Version).ToArray();
        _moves = strings.movelist;
        _abilities = strings.abilitylist;
        ItemOptions = filtered.Items.ToList();
        MoveOptions = filtered.Moves.ToList();
        AbilityList = filtered.Abilities.ToList();
    }

    public static string Item(int id) => Get(_items, id);
    public static string Move(int id) => Get(_moves, id);
    public static string Ability(int id) => Get(_abilities, id);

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

    private static string Get(string[] names, int id)
        => id >= 0 && id < names.Length && names[id].Length > 0 ? names[id] : $"#{id}";
}
