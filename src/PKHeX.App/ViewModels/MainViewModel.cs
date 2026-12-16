using System.Collections;
using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PKHeX.App.Services;
using PKHeX.Core;

namespace PKHeX.App.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private SaveFile? _sav;
    private PKM? _editing;
    private int _editingSlot;
    private MysteryGift? _gift;
    private object? _bag;

    public string FileName { get; private set; } = "save.sav";

    [ObservableProperty] private string _info = "Abre un archivo de guardado (.sav / .bin)";
    [ObservableProperty] private string _status = "";
    [ObservableProperty] private bool _canEdit;

    // ---------- Cajas ----------
    [ObservableProperty] private int _boxIndex;
    [ObservableProperty] private string _boxTitle = "";
    [ObservableProperty] private int _selectedSlot = -1;
    public ObservableCollection<string> Slots { get; } = [];

    // ---------- Editor de Pokémon ----------
    [ObservableProperty] private bool _editorOpen;
    [ObservableProperty] private int _speciesId;
    [ObservableProperty] private string _speciesLabel = "";
    [ObservableProperty] private string _nickname = "";
    [ObservableProperty] private int _level;
    [ObservableProperty] private int _heldItem;
    [ObservableProperty] private string _heldItemLabel = "";
    [ObservableProperty] private int _move1;
    [ObservableProperty] private int _move2;
    [ObservableProperty] private int _move3;
    [ObservableProperty] private int _move4;
    [ObservableProperty] private string _movesLabel = "";
    [ObservableProperty] private int _ivHp;
    [ObservableProperty] private int _ivAtk;
    [ObservableProperty] private int _ivDef;
    [ObservableProperty] private int _ivSpa;
    [ObservableProperty] private int _ivSpd;
    [ObservableProperty] private int _ivSpe;
    [ObservableProperty] private int _evHp;
    [ObservableProperty] private int _evAtk;
    [ObservableProperty] private int _evDef;
    [ObservableProperty] private int _evSpa;
    [ObservableProperty] private int _evSpd;
    [ObservableProperty] private int _evSpe;
    [ObservableProperty] private int _natureIndex;
    [ObservableProperty] private int _abilityId;
    [ObservableProperty] private string _abilityLabel = "";
    [ObservableProperty] private int _abilitySlot = -1;
    [ObservableProperty] private int _pp1;
    [ObservableProperty] private int _pp2;
    [ObservableProperty] private int _pp3;
    [ObservableProperty] private int _pp4;
    [ObservableProperty] private int _ppUp1;
    [ObservableProperty] private int _ppUp2;
    [ObservableProperty] private int _ppUp3;
    [ObservableProperty] private int _ppUp4;
    [ObservableProperty] private int _shinyIndex;
    [ObservableProperty] private int _formIndex;
    public ObservableCollection<string> FormOptions { get; } = [];
    public string[] ShinyOptions => FormShiny.ShinyOptions;
    private int _origShiny;
    public string[] NatureNames => NameLists.Natures;
    public ObservableCollection<string> AbilityOptions { get; } = [];
    private int[] _abilityOptionIds = [];
    private bool _loading;

    // ---------- Listas según el juego ----------
    [ObservableProperty] private IReadOnlyList<ComboItem> _moveChoices = [];
    [ObservableProperty] private IReadOnlyList<ComboItem> _itemChoices = [];
    [ObservableProperty] private IReadOnlyList<ComboItem> _abilityChoices = [];
    [ObservableProperty] private IReadOnlyList<ComboItem> _bagChoices = [];
    [ObservableProperty] private bool _isBdsp;

    // ---------- Objetos ----------
    public ObservableCollection<string> PouchNames { get; } = [];
    public ObservableCollection<string> ItemRows { get; } = [];
    [ObservableProperty] private int _selectedPouch = -1;
    [ObservableProperty] private int _itemId;
    [ObservableProperty] private int _itemCount = 1;
    [ObservableProperty] private string _itemLabel = "";

    // ---------- Eventos ----------
    [ObservableProperty] private string _giftInfo = "Ningún evento cargado";

    // ---------- Entrenador ----------
    [ObservableProperty] private string _otName = "";
    [ObservableProperty] private int _money;

    // =====================================================================
    // Carga / guardado
    // =====================================================================

    public bool LoadSave(byte[] data, string? fileName)
    {
        if (!SaveUtil.TryGetSaveFile(data, out var sav, fileName))
        {
            Info = "Formato de save no reconocido (¿está cifrado con claves de consola?).";
            return false;
        }

        _sav = sav;
        // Descartar datos del save anterior.
        _editing = null;
        _ref = null;
        _diffs = [];
        _bag = null;
        DiffRows.Clear();
        RefInfo = "Sin save de referencia";
        ItemId = 0;
        NameLists.Load(sav);
        MoveChoices = NameLists.MoveOptions;
        ItemChoices = NameLists.ItemOptions;
        AbilityChoices = NameLists.AbilityList;
        IsBdsp = sav is SAV8BS;
        FileName = string.IsNullOrWhiteSpace(fileName) ? "save.sav" : fileName;
        CanEdit = true;
        EditorOpen = false;
        Info = $"{sav.Version} · Gen {sav.Generation} · OT: {sav.OT} · Cajas: {sav.BoxCount}";
        Status = "Save cargado.";

        BoxIndex = 0;
        RefreshBox();
        LoadTrainer();
        LoadItems();
        FlagNames.EnsureLoaded();
        FlagNamesInfo = FlagNames.Info;
        return true;
    }

    /// <summary>Devuelve los bytes del save con todos los cambios aplicados.</summary>
    public byte[]? ExportSave()
    {
        if (_sav is null) return null;
        try
        {
            return _sav.Write().ToArray();
        }
        catch (Exception ex)
        {
            Status = $"Error al exportar: {ex.Message}";
            return null;
        }
    }

    // =====================================================================
    // Cajas
    // =====================================================================

    [RelayCommand]
    private void NextBox()
    {
        if (_sav is null) return;
        BoxIndex = (BoxIndex + 1) % _sav.BoxCount;
        RefreshBox();
    }

    [RelayCommand]
    private void PrevBox()
    {
        if (_sav is null) return;
        BoxIndex = (BoxIndex - 1 + _sav.BoxCount) % _sav.BoxCount;
        RefreshBox();
    }

    private void RefreshBox()
    {
        SelectedSlot = -1;
        Slots.Clear();
        if (_sav is null) return;

        BoxTitle = $"Caja {BoxIndex + 1} / {_sav.BoxCount}";
        var data = _sav.GetBoxData(BoxIndex);
        for (int i = 0; i < data.Length; i++)
        {
            var pk = data[i];
            string text = pk.Species == 0
                ? "—"
                : $"{NameLists.Species(Refl.GetInt(pk, "Species"))}  Nv.{pk.CurrentLevel}";
            Slots.Add($"{i + 1:00}  {text}");
        }
    }

    partial void OnSelectedSlotChanged(int value)
    {
        if (value >= 0) OpenEditor(value);
    }

    // =====================================================================
    // Editor de Pokémon
    // =====================================================================

    private void OpenEditor(int slot)
    {
        if (_sav is null) return;
        var pk = _sav.GetBoxData(BoxIndex)[slot];
        if (pk.Species == 0)
        {
            Status = "Slot vacío. Usa la pestaña Eventos para añadir un Pokémon.";
            SelectedSlot = -1;
            return;
        }

        _editing = pk;
        _editingSlot = slot;

        SpeciesId = Refl.GetInt(pk, "Species");
        Nickname = pk.Nickname;
        Level = Refl.GetInt(pk, "CurrentLevel");
        HeldItem = Refl.GetInt(pk, "HeldItem");
        Move1 = Refl.GetInt(pk, "Move1");
        Move2 = Refl.GetInt(pk, "Move2");
        Move3 = Refl.GetInt(pk, "Move3");
        Move4 = Refl.GetInt(pk, "Move4");
        IvHp = Refl.GetInt(pk, "IV_HP");
        IvAtk = Refl.GetInt(pk, "IV_ATK");
        IvDef = Refl.GetInt(pk, "IV_DEF");
        IvSpa = Refl.GetInt(pk, "IV_SPA");
        IvSpd = Refl.GetInt(pk, "IV_SPD");
        IvSpe = Refl.GetInt(pk, "IV_SPE");
        EvHp = Refl.GetInt(pk, "EV_HP");
        EvAtk = Refl.GetInt(pk, "EV_ATK");
        EvDef = Refl.GetInt(pk, "EV_DEF");
        EvSpa = Refl.GetInt(pk, "EV_SPA");
        EvSpd = Refl.GetInt(pk, "EV_SPD");
        EvSpe = Refl.GetInt(pk, "EV_SPE");

        _loading = true;
        NatureIndex = Math.Clamp(Refl.GetInt(pk, "Nature"), 0, 24);
        AbilityId = Refl.GetInt(pk, "Ability");
        BuildAbilityOptions(pk);
        _origShiny = FormShiny.GetKind(pk);
        ShinyIndex = _origShiny;
        int form = Refl.GetInt(pk, "Form");
        BuildFormOptions(pk, SpeciesId, form);
        FormIndex = form;
        Pp1 = Refl.GetInt(pk, "Move1_PP"); PpUp1 = Refl.GetInt(pk, "Move1_PPUps");
        Pp2 = Refl.GetInt(pk, "Move2_PP"); PpUp2 = Refl.GetInt(pk, "Move2_PPUps");
        Pp3 = Refl.GetInt(pk, "Move3_PP"); PpUp3 = Refl.GetInt(pk, "Move3_PPUps");
        Pp4 = Refl.GetInt(pk, "Move4_PP"); PpUp4 = Refl.GetInt(pk, "Move4_PPUps");
        _loading = false;
        EditorOpen = true;
    }

    partial void OnSpeciesIdChanged(int value)
    {
        SpeciesLabel = NameLists.Species(value);
        if (!_loading && _editing is not null)
        {
            BuildFormOptions(_editing, value, 0);
            FormIndex = 0;
        }
    }

    private void BuildFormOptions(object pk, int species, int currentForm)
    {
        FormOptions.Clear();
        foreach (var n in FormShiny.FormNames(pk, species, currentForm)) FormOptions.Add(n);
    }
    partial void OnHeldItemChanged(int value) => HeldItemLabel = value == 0 ? "(ninguno)" : NameLists.Item(value);
    partial void OnMove1Changed(int value) { UpdateMovesLabel(); if (!_loading) Pp1 = MaxPp(value, PpUp1); }
    partial void OnMove2Changed(int value) { UpdateMovesLabel(); if (!_loading) Pp2 = MaxPp(value, PpUp2); }
    partial void OnMove3Changed(int value) { UpdateMovesLabel(); if (!_loading) Pp3 = MaxPp(value, PpUp3); }
    partial void OnMove4Changed(int value) { UpdateMovesLabel(); if (!_loading) Pp4 = MaxPp(value, PpUp4); }
    partial void OnPpUp1Changed(int value) { if (!_loading) Pp1 = MaxPp(Move1, value); }
    partial void OnPpUp2Changed(int value) { if (!_loading) Pp2 = MaxPp(Move2, value); }
    partial void OnPpUp3Changed(int value) { if (!_loading) Pp3 = MaxPp(Move3, value); }
    partial void OnPpUp4Changed(int value) { if (!_loading) Pp4 = MaxPp(Move4, value); }
    partial void OnAbilityIdChanged(int value) => AbilityLabel = value == 0 ? "(ninguna)" : NameLists.Ability(value);

    partial void OnAbilitySlotChanged(int value)
    {
        if (_loading || value < 0 || value >= _abilityOptionIds.Length) return;
        AbilityId = _abilityOptionIds[value];
    }

    private int MaxPp(int move, int ups)
    {
        if (_editing is null || move <= 0) return 0;
        var r = Refl.Invoke(_editing, "GetMovePP", move, Math.Clamp(ups, 0, 3));
        try { return r is null ? 0 : Convert.ToInt32(r); } catch { return 0; }
    }

    private void BuildAbilityOptions(object pk)
    {
        AbilityOptions.Clear();
        var ids = new List<int>();
        var pi = Refl.GetObj(pk, "PersonalInfo");
        if (pi is not null)
        {
            for (int i = 0; i < 3; i++)
            {
                var r = Refl.Invoke(pi, "GetAbilityAtIndex", i);
                if (r is null) continue;
                int id; try { id = Convert.ToInt32(r); } catch { continue; }
                ids.Add(id);
                string tag = i == 2 ? "Oculta" : $"Hab. {i + 1}";
                AbilityOptions.Add($"{tag}: {NameLists.Ability(id)}");
            }
        }
        _abilityOptionIds = ids.ToArray();
        int cur = Array.IndexOf(_abilityOptionIds, AbilityId);
        AbilitySlot = cur;
    }

    private void UpdateMovesLabel()
        => MovesLabel = string.Join(" · ", new[] { Move1, Move2, Move3, Move4 }.Select(NameLists.Move));

    [RelayCommand]
    private void ApplyEditor()
    {
        if (_sav is null || _editing is null) return;
        try
        {
            var pk = _editing;
            Refl.SetInt(pk, "Species", SpeciesId);
            if (!string.IsNullOrWhiteSpace(Nickname) && Nickname != pk.Nickname)
            {
                pk.Nickname = Nickname;
                pk.IsNicknamed = true;
            }
            Refl.SetInt(pk, "CurrentLevel", Math.Clamp(Level, 1, 100));
            Refl.SetInt(pk, "HeldItem", HeldItem);
            Refl.SetInt(pk, "Move1", Move1);
            Refl.SetInt(pk, "Move2", Move2);
            Refl.SetInt(pk, "Move3", Move3);
            Refl.SetInt(pk, "Move4", Move4);
            Refl.SetInt(pk, "IV_HP", Math.Clamp(IvHp, 0, 31));
            Refl.SetInt(pk, "IV_ATK", Math.Clamp(IvAtk, 0, 31));
            Refl.SetInt(pk, "IV_DEF", Math.Clamp(IvDef, 0, 31));
            Refl.SetInt(pk, "IV_SPA", Math.Clamp(IvSpa, 0, 31));
            Refl.SetInt(pk, "IV_SPD", Math.Clamp(IvSpd, 0, 31));
            Refl.SetInt(pk, "IV_SPE", Math.Clamp(IvSpe, 0, 31));
            Refl.SetInt(pk, "EV_HP", Math.Clamp(EvHp, 0, 252));
            Refl.SetInt(pk, "EV_ATK", Math.Clamp(EvAtk, 0, 252));
            Refl.SetInt(pk, "EV_DEF", Math.Clamp(EvDef, 0, 252));
            Refl.SetInt(pk, "EV_SPA", Math.Clamp(EvSpa, 0, 252));
            Refl.SetInt(pk, "EV_SPD", Math.Clamp(EvSpd, 0, 252));
            Refl.SetInt(pk, "EV_SPE", Math.Clamp(EvSpe, 0, 252));

            if (FormIndex >= 0) Refl.SetInt(pk, "Form", FormIndex);
            FormShiny.SetKind(pk, ShinyIndex);

            int nat = Math.Clamp(NatureIndex, 0, 24);
            Refl.SetInt(pk, "Nature", nat);
            Refl.SetInt(pk, "StatNature", nat);

            Refl.SetInt(pk, "Ability", AbilityId);
            int slotIdx = Array.IndexOf(_abilityOptionIds, AbilityId);
            if (slotIdx >= 0) Refl.SetInt(pk, "AbilityNumber", 1 << slotIdx);

            Refl.SetInt(pk, "Move1_PPUps", Math.Clamp(PpUp1, 0, 3));
            Refl.SetInt(pk, "Move2_PPUps", Math.Clamp(PpUp2, 0, 3));
            Refl.SetInt(pk, "Move3_PPUps", Math.Clamp(PpUp3, 0, 3));
            Refl.SetInt(pk, "Move4_PPUps", Math.Clamp(PpUp4, 0, 3));
            Refl.SetInt(pk, "Move1_PP", Math.Clamp(Pp1, 0, 99));
            Refl.SetInt(pk, "Move2_PP", Math.Clamp(Pp2, 0, 99));
            Refl.SetInt(pk, "Move3_PP", Math.Clamp(Pp3, 0, 99));
            Refl.SetInt(pk, "Move4_PP", Math.Clamp(Pp4, 0, 99));

            // El juego usa las stats guardadas (nivel y stats calculadas), no solo EXP/IVs:
            // hay que recalcularlas o el cambio de nivel/IVs/naturaleza no se nota.
            int lvl = Math.Clamp(Level, 1, 100);
            Refl.SetInt(pk, "Stat_Level", lvl);
            Refl.Invoke(pk, "ForcePartyData");
            Refl.Invoke(pk, "ResetPartyStats");
            Refl.Invoke(pk, "RefreshChecksum");

            _sav.SetBoxSlotAtIndex(pk, BoxIndex, _editingSlot);

            // Verificación: releer del save y comparar.
            var back = _sav.GetBoxData(BoxIndex)[_editingSlot];
            var bad = new List<string>();
            void Chk(string label, string prop, int expected)
            {
                int got = Refl.GetInt(back, prop);
                if (got != expected) bad.Add($"{label}: pediste {expected}, quedó {got}");
            }
            Chk("Nivel", "CurrentLevel", lvl);
            Chk("IV HP", "IV_HP", Math.Clamp(IvHp, 0, 31));
            Chk("IV Atq", "IV_ATK", Math.Clamp(IvAtk, 0, 31));
            Chk("IV Def", "IV_DEF", Math.Clamp(IvDef, 0, 31));
            Chk("IV AtEsp", "IV_SPA", Math.Clamp(IvSpa, 0, 31));
            Chk("IV DefEsp", "IV_SPD", Math.Clamp(IvSpd, 0, 31));
            Chk("IV Vel", "IV_SPE", Math.Clamp(IvSpe, 0, 31));
            Chk("Naturaleza", "Nature", nat);
            if (FormIndex >= 0) Chk("Forma", "Form", FormIndex);
            if (FormShiny.GetKind(back) != ShinyIndex) bad.Add("Shiny: no quedó como pediste");
            Chk("Habilidad", "Ability", AbilityId);
            Chk("PP1", "Move1_PP", Math.Clamp(Pp1, 0, 99));
            Chk("PP2", "Move2_PP", Math.Clamp(Pp2, 0, 99));
            Chk("PP3", "Move3_PP", Math.Clamp(Pp3, 0, 99));
            Chk("PP4", "Move4_PP", Math.Clamp(Pp4, 0, 99));

            Status = bad.Count == 0
                ? "Pokémon actualizado y verificado (recuerda pulsar Guardar)."
                : "Pokémon actualizado, pero estos campos no quedaron como pediste: " + string.Join("; ", bad);
            EditorOpen = false;
            RefreshBox();
        }
        catch (Exception ex)
        {
            Status = $"Error al aplicar: {ex.Message}";
        }
    }

    [RelayCommand]
    private void CancelEditor()
    {
        EditorOpen = false;
        SelectedSlot = -1;
    }

    // =====================================================================
    // Entrenador
    // =====================================================================

    private void LoadTrainer()
    {
        if (_sav is null) return;
        OtName = _sav.OT;
        Money = Refl.GetInt(_sav, "Money");
    }

    [RelayCommand]
    private void ApplyTrainer()
    {
        if (_sav is null) return;
        try
        {
            _sav.OT = OtName;
            Refl.SetInt(_sav, "Money", Math.Max(0, Money));
            Info = $"{_sav.Version} · Gen {_sav.Generation} · OT: {_sav.OT} · Cajas: {_sav.BoxCount}";
            Status = "Datos del entrenador actualizados.";
        }
        catch (Exception ex)
        {
            Status = $"Error: {ex.Message}";
        }
    }

    // =====================================================================
    // Objetos
    // =====================================================================

    private void LoadItems()
    {
        PouchNames.Clear();
        ItemRows.Clear();
        if (_sav is null) return;
        try
        {
            int n = 0;
            _bag = _sav.Inventory;
            foreach (var p in BagAccess.Pouches(_bag))
            {
                n++;
                PouchNames.Add(Refl.GetObj(p, "Type")?.ToString() ?? $"Bolsa {n}");
            }
            SelectedPouch = PouchNames.Count > 0 ? 0 : -1;
            RefreshItems();
        }
        catch (Exception ex)
        {
            Status = $"Inventario no disponible: {ex.Message}";
        }
    }

    private bool Commit()
    {
        var error = BagAccess.Commit(_bag!, _sav!);
        if (error is null) return true;
        Status = error;
        return false;
    }

    partial void OnSelectedPouchChanged(int value) => RefreshItems();
    partial void OnItemIdChanged(int value) => ItemLabel = value == 0 ? "" : NameLists.Item(value);

    private void RefreshItems()
    {
        ItemRows.Clear();
        if (_sav is null || _bag is null || SelectedPouch < 0) return;
        try
        {
            var p = BagAccess.Pouches(_bag!).ElementAt(SelectedPouch);
            // Solo los objetos que admite esta bolsa.
            BagChoices = Refl.GetObj(p, "LegalItems") is IEnumerable legal
                ? legal.Cast<object>().Select(Convert.ToInt32).Where(id => id > 0)
                    .Select(id => new ComboItem(NameLists.Item(id), id)).OrderBy(c => c.Text).ToList()
                : ItemChoices;
            if (BagChoices.Count == 0) BagChoices = ItemChoices;
            if (Refl.GetObj(p, "Items") is not Array items) return;
            for (int i = 0; i < items.Length; i++)
            {
                var it = items.GetValue(i);
                if (it is null) continue;
                int count = Refl.GetInt(it, "Count");
                if (count <= 0) continue;
                int id = Refl.GetInt(it, "Index");
                ItemRows.Add($"{NameLists.Item(id)} (#{id}) ×{count}");
            }
        }
        catch (Exception ex)
        {
            Status = $"Error leyendo bolsa: {ex.Message}";
        }
    }

    [RelayCommand]
    private void SetItem()
    {
        if (_sav is null || _bag is null || SelectedPouch < 0) return;
        try
        {
            var p = BagAccess.Pouches(_bag!).ElementAt(SelectedPouch);
            if (Refl.GetObj(p, "Items") is not Array items) return;

            int target = -1, empty = -1;
            for (int i = 0; i < items.Length; i++)
            {
                var it = items.GetValue(i);
                if (it is null) continue;
                int count = Refl.GetInt(it, "Count");
                int id = Refl.GetInt(it, "Index");
                if (count > 0 && id == ItemId) { target = i; break; }
                if (count <= 0 && empty < 0) empty = i;
            }
            if (target < 0) target = empty;
            if (target < 0)
            {
                Status = "La bolsa está llena.";
                return;
            }

            var slot = items.GetValue(target)!;
            Refl.SetInt(slot, "Index", ItemId);
            Refl.SetInt(slot, "Count", Math.Max(1, ItemCount));
            items.SetValue(slot, target);
            if (!Commit()) return;

            RefreshItems();
            Status = $"{NameLists.Item(ItemId)} ×{ItemCount} añadido.";
        }
        catch (Exception ex)
        {
            Status = $"Error: {ex.Message}";
        }
    }

    [RelayCommand]
    private void FillPouch()
    {
        if (_sav is null || _bag is null || SelectedPouch < 0) return;
        try
        {
            var p = BagAccess.Pouches(_bag!).ElementAt(SelectedPouch);
            if (Refl.GetObj(p, "Items") is not Array items) return;
            var legal = Refl.GetObj(p, "LegalItems") as IEnumerable;
            if (legal is null)
            {
                Status = "No pude obtener la lista de objetos válidos de esta bolsa.";
                return;
            }

            int max = Refl.GetInt(p, "MaxCount", 99);
            if (max <= 0) max = 99;

            int n = 0;
            foreach (var o in legal)
            {
                if (n >= items.Length) break;
                var slot = items.GetValue(n);
                if (slot is null) { n++; continue; }
                Refl.SetInt(slot, "Index", Convert.ToInt32(o));
                Refl.SetInt(slot, "Count", max);
                items.SetValue(slot, n);
                n++;
            }
            if (!Commit()) return;
            RefreshItems();
            Status = $"Bolsa llenada con {n} objetos.";
        }
        catch (Exception ex)
        {
            Status = $"Error: {ex.Message}";
        }
    }

    [RelayCommand]
    private void ClearPouch()
    {
        if (_sav is null || _bag is null || SelectedPouch < 0) return;
        try
        {
            var p = BagAccess.Pouches(_bag!).ElementAt(SelectedPouch);
            if (Refl.GetObj(p, "Items") is not Array items) return;
            for (int i = 0; i < items.Length; i++)
            {
                var slot = items.GetValue(i);
                if (slot is null) continue;
                Refl.SetInt(slot, "Index", 0);
                Refl.SetInt(slot, "Count", 0);
                items.SetValue(slot, i);
            }
            if (!Commit()) return;
            RefreshItems();
            Status = "Bolsa vaciada.";
        }
        catch (Exception ex)
        {
            Status = $"Error: {ex.Message}";
        }
    }

    // =====================================================================
    // Eventos (mystery gifts)
    // =====================================================================

    public void LoadGift(byte[] data, string fileName)
    {
        try
        {
            var ext = Path.GetExtension(fileName);
            var gift = MysteryGift.GetMysteryGift(data, ext);
            if (gift is null)
            {
                GiftInfo = "Archivo de evento no reconocido.";
                _gift = null;
                return;
            }
            _gift = gift;
            GiftInfo = $"{gift.GetType().Name} · {gift.CardTitle}\n" +
                       (gift.IsEntity ? "Contiene un Pokémon." : "No es un Pokémon (objeto u otro).");
        }
        catch (Exception ex)
        {
            GiftInfo = $"Error al leer el evento: {ex.Message}";
            _gift = null;
        }
    }

    [RelayCommand]
    private void InjectGiftToBox()
    {
        if (_sav is null || _gift is null)
        {
            Status = "Carga un save y un evento primero.";
            return;
        }
        try
        {
            if (!_gift.IsEntity)
            {
                Status = "Este evento no es un Pokémon; prueba 'Inyectar en álbum'.";
                return;
            }

            var pk = _gift.ConvertToPKM(_sav);
            for (int b = 0; b < _sav.BoxCount; b++)
            {
                var data = _sav.GetBoxData(b);
                for (int s = 0; s < data.Length; s++)
                {
                    if (data[s].Species != 0) continue;
                    _sav.SetBoxSlotAtIndex(pk, b, s);
                    Status = $"Pokémon del evento colocado en caja {b + 1}, slot {s + 1}.";
                    RefreshBox();
                    return;
                }
            }
            Status = "No hay slots vacíos en las cajas.";
        }
        catch (Exception ex)
        {
            Status = $"Error: {ex.Message}";
        }
    }

    [RelayCommand]
    private void InjectGiftToAlbum()
    {
        if (_sav is null || _gift is null)
        {
            Status = "Carga un save y un evento primero.";
            return;
        }
        Status = GiftInjector.TryInject(_sav, _gift);
    }

    // =====================================================================
    // Banderas (event flags / system flags / work)
    // =====================================================================

    private SaveFile? _ref;
    private List<FlagService.Diff> _diffs = [];

    [ObservableProperty] private int _flagKind;
    [ObservableProperty] private string _flagQuery = "";
    [ObservableProperty] private int _selectedMatch = -1;
    [ObservableProperty] private string _flagNamesInfo = "";
    public ObservableCollection<string> FlagMatches { get; } = [];
    private List<FlagNames.Entry> _matchEntries = [];
    [ObservableProperty] private int _flagValue;
    [ObservableProperty] private string _flagResult = "";
    [ObservableProperty] private string _refInfo = "Sin save de referencia";
    public ObservableCollection<string> DiffRows { get; } = [];

    private object? CurrentFlags()
    {
        if (_sav is null) { FlagResult = "Abre un save primero."; return null; }
        var fw = FlagService.Find(_sav);
        if (fw is null) FlagResult = $"Este juego ({_sav.GetType().Name}) no expone FlagWork.";
        return fw;
    }

    private bool _pickingMatch;

    partial void OnFlagQueryChanged(string value)
    {
        if (_pickingMatch) return;
        FlagMatches.Clear();
        _matchEntries = [];
        var q = value.Trim();
        if (q.Length < 2 || char.IsDigit(q[0])) return;

        FlagNames.EnsureLoaded();
        FlagNamesInfo = FlagNames.Info;
        if (FlagNames.Exact(q) is not null) return;

        _matchEntries = FlagNames.Find(q, 8);
        foreach (var e in _matchEntries)
            FlagMatches.Add($"{e.Name}  ({FlagService.KindNames[e.Kind]} #{e.Index})");
    }

    partial void OnSelectedMatchChanged(int value)
    {
        if (_pickingMatch || value < 0 || value >= _matchEntries.Count) return;
        var e = _matchEntries[value];
        _pickingMatch = true;
        FlagKind = e.Kind;
        FlagQuery = e.Name;
        // No tocar la colección mientras el ListBox aún procesa el clic:
        // se limpia después, en el siguiente ciclo del dispatcher.
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            SelectedMatch = -1;
            FlagMatches.Clear();
            _matchEntries = [];
            _pickingMatch = false;
        });
    }

    /// <summary>Acepta un número (decimal o 0x..) o un nombre de constante.</summary>
    private bool ResolveFlag(out int index)
    {
        index = 0;
        var q = FlagQuery.Trim();
        if (q.Length == 0)
        {
            FlagResult = "Escribe un número o un nombre (p. ej. HAIHUEVENT_ID_D30).";
            return false;
        }
        if (int.TryParse(q, out index)) return true;
        if (q.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(q.AsSpan(2), NumberStyles.HexNumber, null, out index))
            return true;

        FlagNames.EnsureLoaded();
        FlagNamesInfo = FlagNames.Info;
        var e = FlagNames.Exact(q);
        if (e is null)
        {
            var m = FlagNames.Find(q, 2);
            if (m.Count == 1) e = m[0];
        }
        if (e is null)
        {
            FlagResult = FlagNames.Count == 0
                ? "No hay nombres cargados: importa una lista (.txt/.csv) con 'NOMBRE número'."
                : $"No encontré '{q}' (o hay varias coincidencias).";
            return false;
        }

        FlagKind = e.Kind;
        index = e.Index;
        return true;
    }

    public void ImportFlagNames(string text, string fileName)
    {
        int n = FlagNames.Import(text, FlagKind);
        FlagNamesInfo = FlagNames.Info;
        FlagResult = $"{n} nombres importados desde {fileName}.";
    }

    [RelayCommand]
    private void ReadFlag()
    {
        var fw = CurrentFlags();
        if (fw is null || !ResolveFlag(out var index)) return;
        if (FlagService.TryGet(fw, FlagKind, index, out var v, out var err))
        {
            FlagValue = v;
            FlagResult = $"{FlagQuery.Trim()} → {FlagService.KindNames[FlagKind]} #{index} = {v}";
        }
        else FlagResult = err ?? "Error.\n" + FlagService.Describe(fw);
    }

    [RelayCommand]
    private void WriteFlag()
    {
        var fw = CurrentFlags();
        if (fw is null || !ResolveFlag(out var index)) return;
        int value = FlagKind == 2 ? FlagValue : (FlagValue != 0 ? 1 : 0);
        if (FlagService.TrySet(fw, FlagKind, index, value, out var err))
            FlagResult = $"{FlagQuery.Trim()} → {FlagService.KindNames[FlagKind]} #{index} ← {value} (recuerda pulsar Guardar)";
        else FlagResult = err ?? "Error.\n" + FlagService.Describe(fw);
    }

    [RelayCommand]
    private void ActivateDarkrai()
    {
        var fw = CurrentFlags();
        if (fw is null) return;
        // HAIHUEVENT_ID_D30 = Work #275 (Carné de socio / Darkrai). Se escribe por índice,
        // porque ese nombre no viene en la lista de nombres de PKHeX.Core.
        const int kind = 2, index = 275;
        if (FlagService.TrySet(fw, kind, index, 1, out var err))
        {
            FlagKind = kind;
            FlagQuery = index.ToString();
            FlagValue = 1;
            FlagResult = "HAIHUEVENT_ID_D30 → Work #275 ← 1. Pulsa Guardar. " +
                         "Recuerda: también necesitas el Carné de socio y haber hecho el evento de Cresselia.";
        }
        else FlagResult = err ?? "Error.\n" + FlagService.Describe(fw);
    }

    public void LoadReference(byte[] data, string? fileName)
    {
        if (_sav is null) { RefInfo = "Abre primero tu save."; return; }
        if (!SaveUtil.TryGetSaveFile(data, out var other, fileName))
        {
            RefInfo = "Save de referencia no reconocido.";
            return;
        }
        if (other.GetType() != _sav.GetType())
        {
            RefInfo = $"La referencia es de otro juego ({other.GetType().Name}).";
            return;
        }
        _ref = other;
        ScanDiff();
    }

    private void ScanDiff()
    {
        DiffRows.Clear();
        _diffs = [];
        if (_sav is null || _ref is null) return;
        var cur = FlagService.Find(_sav);
        var old = FlagService.Find(_ref);
        if (cur is null || old is null)
        {
            RefInfo = "Este juego no expone FlagWork.";
            return;
        }

        _diffs = FlagService.Compare(cur, old);
        RefInfo = $"Referencia cargada: {_diffs.Count} diferencias.";
        foreach (var d in _diffs.Take(400))
            DiffRows.Add($"{FlagService.KindNames[d.Kind]} #{d.Index}: referencia={d.Reference} · actual={d.Current}");
        if (_diffs.Count > 400)
            DiffRows.Add($"... y {_diffs.Count - 400} más");
    }

    [RelayCommand]
    private void RecoverFlags()
    {
        if (_sav is null || _ref is null) { Status = "Carga un save de referencia primero."; return; }
        var cur = FlagService.Find(_sav);
        if (cur is null) return;
        int n = 0;
        foreach (var d in _diffs.Where(d => d.Kind < 2 && d.Reference == 1 && d.Current == 0))
            if (FlagService.TrySet(cur, d.Kind, d.Index, 1, out _)) n++;
        Status = $"{n} banderas activas en la referencia fueron recuperadas (recuerda pulsar Guardar).";
        ScanDiff();
    }

    [RelayCommand]
    private void CopyAllFromReference()
    {
        if (_sav is null || _ref is null) { Status = "Carga un save de referencia primero."; return; }
        var cur = FlagService.Find(_sav);
        if (cur is null) return;
        int n = 0;
        foreach (var d in _diffs)
            if (FlagService.TrySet(cur, d.Kind, d.Index, d.Reference, out _)) n++;
        Status = $"{n} valores copiados desde la referencia (recuerda pulsar Guardar).";
        ScanDiff();
    }
}
