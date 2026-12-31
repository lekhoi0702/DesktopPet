using System.Windows;
using DesktopPet.App.Interop;
using DesktopPet.App.Services;
using DesktopPet.Core.Abstractions;
using DesktopPet.Core.Storage;

namespace DesktopPet.App;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        Velopack.VelopackApp.Build().SetAutoApplyOnStartup(false).Run();
        var app = new App();
        app.InitializeComponent();
        app.Run();
    }
}

public partial class App : System.Windows.Application
{
    private SingleInstanceGuard? _singleInstanceGuard;
    private DesktopAppController? _controller;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Enforce single instance (FR-014, NFR-006, EX-002)
        _singleInstanceGuard = new SingleInstanceGuard();
        if (!_singleInstanceGuard.TryAcquire())
        {
            SingleInstanceGuard.SignalPrimaryInstance();
            Shutdown(0);
            return;
        }

        var clock = new SystemClock();
        var repository = new JsonStateRepository(JsonStateRepository.GetDefaultFilePath());
        var autoStart = new WindowsAutoStartService();

        _controller = new DesktopAppController(clock, repository, autoStart);
        AppDomain.CurrentDomain.ProcessExit += (_, _) => _controller?.SaveStateSafe();
        _singleInstanceGuard.StartActivationListener(() =>
        {
            Dispatcher.BeginInvoke(() => _controller?.BringPetsToAttention());
        });

        _controller.Start();
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        _controller?.SaveStateSafe();
        base.OnSessionEnding(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _controller?.Dispose();
        _singleInstanceGuard?.Dispose();
        base.OnExit(e);
    }
}
