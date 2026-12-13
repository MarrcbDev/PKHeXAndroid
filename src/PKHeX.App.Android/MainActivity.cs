using Android.App;
using Android.Content.PM;
using Android.Graphics;
using Android.OS;
using Android.Runtime;
using Android.Util;
using Android.Widget;
using Avalonia;
using Avalonia.Android;
using PKHeX.App;

namespace PKHeX.App.Android;

[Activity(
    Label = "PKHeX",
    Theme = "@style/MyTheme.NoActionBar",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public class MainActivity : AvaloniaMainActivity<App>
{
    private const string Tag = "PKHeX";

    private static string CrashFile
        => System.IO.Path.Combine(global::Android.App.Application.Context.FilesDir!.AbsolutePath, "crash.txt");

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) => SaveCrash(e.ExceptionObject?.ToString());
        TaskScheduler.UnobservedTaskException += (_, e) => SaveCrash(e.Exception?.ToString());
        AndroidEnvironment.UnhandledExceptionRaiser += (_, e) => SaveCrash(e.Exception?.ToString());

        string? error = null;
        try
        {
            base.OnCreate(savedInstanceState);
        }
        catch (Exception ex)
        {
            error = ex.ToString();
            SaveCrash(error);
        }

        // Si la ejecución anterior se cerró por un error, lo mostramos aquí.
        if (error is null && File.Exists(CrashFile))
        {
            error = "Error de la ejecución anterior:\n\n" + File.ReadAllText(CrashFile);
            File.Delete(CrashFile);
        }

        if (error is not null)
            ShowError(error);
    }

    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
        => base.CustomizeAppBuilder(builder);

    private static void SaveCrash(string? text)
    {
        try
        {
            Log.Error(Tag, text ?? "(sin detalle)");
            File.WriteAllText(CrashFile, $"{DateTime.Now:u}\n{text}");
        }
        catch
        {
            // nada más que hacer
        }
    }

    private void ShowError(string text)
    {
        var tv = new TextView(this) { Text = text, TextSize = 12f };
        tv.SetTextColor(Color.White);
        tv.SetPadding(24, 48, 24, 24);
        tv.SetTextIsSelectable(true);

        var scroll = new ScrollView(this);
        scroll.SetBackgroundColor(Color.Black);
        scroll.AddView(tv);
        SetContentView(scroll);
    }
}
