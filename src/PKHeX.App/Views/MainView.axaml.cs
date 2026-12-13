using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using PKHeX.App.ViewModels;

namespace PKHeX.App.Views;

public partial class MainView : UserControl
{
    private readonly MainViewModel _vm = new();
    private IStorageFile? _openedFile;

    public MainView()
    {
        InitializeComponent();
        DataContext = _vm;
    }

    private static async Task<byte[]> ReadAllAsync(IStorageFile file)
    {
        await using var stream = await file.OpenReadAsync();
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms);
        return ms.ToArray();
    }

    private async Task<IStorageFile?> PickAsync(string title)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top is null) return null;
        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
        });
        return files.Count > 0 ? files[0] : null;
    }

    private async void OnOpenClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var file = await PickAsync("Selecciona un save");
            if (file is null) return;
            var data = await ReadAllAsync(file);
            if (_vm.LoadSave(data, file.Name))
                _openedFile = file;
        }
        catch (Exception ex)
        {
            _vm.Status = $"Error al abrir: {ex.Message}";
        }
    }

    private async void OnLoadGiftClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var file = await PickAsync("Selecciona un evento");
            if (file is null) return;
            _vm.LoadGift(await ReadAllAsync(file), file.Name);
        }
        catch (Exception ex)
        {
            _vm.GiftInfo = $"Error al abrir: {ex.Message}";
        }
    }

    private async void OnImportNamesClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var file = await PickAsync("Selecciona la lista de nombres de banderas");
            if (file is null) return;
            var text = System.Text.Encoding.UTF8.GetString(await ReadAllAsync(file));
            _vm.ImportFlagNames(text, file.Name);
        }
        catch (Exception ex)
        {
            _vm.FlagResult = $"Error al importar: {ex.Message}";
        }
    }

    private async void OnLoadRefClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var file = await PickAsync("Selecciona el save de referencia");
            if (file is null) return;
            _vm.LoadReference(await ReadAllAsync(file), file.Name);
        }
        catch (Exception ex)
        {
            _vm.RefInfo = $"Error al abrir: {ex.Message}";
        }
    }

    private async void OnSaveClick(object? sender, RoutedEventArgs e)
    {
        var bytes = _vm.ExportSave();
        if (bytes is null) return;

        // 1) Intentar sobrescribir el archivo original
        if (_openedFile is not null)
        {
            try
            {
                await using var s = await _openedFile.OpenWriteAsync();
                try { s.SetLength(0); } catch { /* algunos proveedores no lo permiten */ }
                await s.WriteAsync(bytes);
                await s.FlushAsync();
                _vm.Status = "Guardado en el archivo original.";
                return;
            }
            catch
            {
                // sin permiso de escritura: seguimos con "Guardar como"
            }
        }

        // 2) Guardar como...
        try
        {
            var top = TopLevel.GetTopLevel(this);
            if (top is null) return;
            var target = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Guardar como",
                SuggestedFileName = _vm.FileName,
            });
            if (target is null) return;

            await using var s = await target.OpenWriteAsync();
            try { s.SetLength(0); } catch { }
            await s.WriteAsync(bytes);
            await s.FlushAsync();
            _vm.Status = $"Guardado como {target.Name}.";
        }
        catch (Exception ex)
        {
            _vm.Status = $"Error al guardar: {ex.Message}";
        }
    }
}
