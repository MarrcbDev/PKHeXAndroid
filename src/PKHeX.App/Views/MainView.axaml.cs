using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using PKHeX.App.ViewModels;

namespace PKHeX.App.Views;

public partial class MainView : UserControl
{
    private readonly MainViewModel _vm = new();

    public MainView()
    {
        InitializeComponent();
        DataContext = _vm;
    }

    private async void OnOpenClick(object? sender, RoutedEventArgs e)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top is null) return;

        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Selecciona un save",
            AllowMultiple = false,
        });
        if (files.Count == 0) return;

        await using var stream = await files[0].OpenReadAsync();
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms);
        _vm.LoadSave(ms.ToArray(), files[0].Name);
    }
}
