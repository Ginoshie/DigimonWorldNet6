using Avalonia;
using Avalonia.Headless;
using DigimonWorld.Frontend.Handheld;
using Frontend.Handheld.Tests;

[assembly: AvaloniaTestApplication(typeof(TestAppBuilder))]

namespace Frontend.Handheld.Tests;

public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}