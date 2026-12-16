using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using PKHeX.Core;

namespace PKHeX.App.Views;

/// <summary>Selector con búsqueda por nombre que entrega el ID elegido.</summary>
public class IdPicker : AutoCompleteBox
{
    public static readonly StyledProperty<IReadOnlyList<ComboItem>?> OptionsProperty =
        AvaloniaProperty.Register<IdPicker, IReadOnlyList<ComboItem>?>(nameof(Options));

    public static readonly StyledProperty<int> ValueProperty =
        AvaloniaProperty.Register<IdPicker, int>(nameof(Value), defaultBindingMode: BindingMode.TwoWay);

    private readonly Dictionary<string, int> _ids = new(StringComparer.OrdinalIgnoreCase);
    private bool _syncing;

    public IReadOnlyList<ComboItem>? Options { get => GetValue(OptionsProperty); set => SetValue(OptionsProperty, value); }
    public int Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

    protected override Type StyleKeyOverride => typeof(AutoCompleteBox);

    public IdPicker()
    {
        FilterMode = AutoCompleteFilterMode.Contains;
        MinimumPrefixLength = 0;
        MaxDropDownHeight = 240;
        Watermark = "Escribe para buscar…";
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == OptionsProperty)
        {
            _ids.Clear();
            foreach (var o in Options ?? [])
                _ids.TryAdd(o.Text, o.Value);
            _syncing = true;
            ItemsSource = _ids.Keys.ToList();
            _syncing = false;
            ShowValue();
        }
        else if (change.Property == ValueProperty)
        {
            ShowValue();
        }
        else if (change.Property == TextProperty && !_syncing && _ids.TryGetValue(Text ?? "", out var id))
        {
            Value = id;
        }
    }

    private void ShowValue()
    {
        // No reescribir si el texto ya corresponde al valor.
        if (_ids.TryGetValue(Text ?? "", out var cur) && cur == Value) return;
        _syncing = true;
        Text = _ids.FirstOrDefault(p => p.Value == Value).Key ?? (Value == 0 ? "" : $"#{Value}");
        _syncing = false;
    }
}
