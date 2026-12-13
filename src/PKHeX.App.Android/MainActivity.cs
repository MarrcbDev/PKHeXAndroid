using Android.App;
using Android.Content.PM;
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
    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
        => base.CustomizeAppBuilder(builder);
}
