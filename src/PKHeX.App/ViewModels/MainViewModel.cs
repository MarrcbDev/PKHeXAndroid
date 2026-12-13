using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PKHeX.Core;

namespace PKHeX.App.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private SaveFile? _sav;

    [ObservableProperty] private string _info = "Abre un archivo de guardado (.sav)";
    [ObservableProperty] private int _boxIndex;
    [ObservableProperty] private string _boxTitle = "";

    public ObservableCollection<string> Slots { get; } = [];

    /// <summary>Carga un save desde bytes (leídos vía SAF).</summary>
    public bool LoadSave(byte[] data, string? fileName)
    {
        var sav = SaveUtil.GetVariantSAV(data, fileName);
        if (sav is null)
        {
            Info = "Formato de save no reconocido (¿está cifrado con claves de consola?).";
            return false;
        }

        _sav = sav;
        Info = $"{sav.Version} · Gen {sav.Generation} · OT: {sav.OT} · Cajas: {sav.BoxCount}";
        BoxIndex = 0;
        RefreshBox();
        return true;
    }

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
        Slots.Clear();
        if (_sav is null) return;

        BoxTitle = $"Caja {BoxIndex + 1} / {_sav.BoxCount}";
        var data = _sav.GetBoxData(BoxIndex);
        for (int i = 0; i < data.Length; i++)
        {
            var pk = data[i];
            string text = pk.Species == 0
                ? "—"
                : $"{SpeciesName.GetSpeciesName(pk.Species, 2)}  Nv.{pk.CurrentLevel}";
            Slots.Add($"{i + 1:00}  {text}");
        }
    }
}
