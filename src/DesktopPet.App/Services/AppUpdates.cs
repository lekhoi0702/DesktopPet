using System.Reflection;
using System.Windows;
using Velopack;
using Velopack.Sources;
using MessageBox = System.Windows.MessageBox;

namespace DesktopPet.App.Services;

internal sealed class AppUpdates : IDisposable
{
    private readonly TrayIconService _tray;
    private readonly Func<bool> _save;
    private readonly UpdateManager _manager;
    private readonly CancellationTokenSource _shutdown = new();
    private readonly string _label;

    public bool IsInstalled => _manager.IsInstalled;

    public AppUpdates(TrayIconService tray, Func<bool> save)
    {
        _tray = tray;
        _save = save;
        var assembly = typeof(App).Assembly;
        var url = assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "UpdateRepository").Value!;
        _manager = new UpdateManager(new GithubSource(url, null, false));
        var version = _manager.CurrentVersion?.ToString() ?? assembly.GetName().Version?.ToString(3);
        _label = $"Kiểm tra cập nhật (v{version})";
        tray.UpdateItem.Text = _label;
        tray.UpdateItem.Click += async (_, _) => await CheckAsync(automatic: false);
        var history = tray.HistoryItem;
        history.Click += (_, _) =>
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url + "/releases")
                    { UseShellExecute = true });
            }
            catch { tray.ShowBalloon("DesktopPet", "Không mở được trình duyệt."); }
        };
    }

    public async Task CheckAsync(bool automatic)
    {
        var item = _tray.UpdateItem;
        if (!item.Enabled) return;
        if (!IsInstalled)
        {
            if (!automatic)
                _tray.ShowBalloon("DesktopPet", "Hãy cài bản Setup từ Lịch sử cập nhật để nhận bản mới.");
            return;
        }

        var token = _shutdown.Token;
        item.Enabled = false;
        item.Text = "Đang kiểm tra cập nhật…";
        var idleText = _label;
        try
        {
            var pending = _manager.UpdatePendingRestart;
            var update = pending == null ? await _manager.CheckForUpdatesAsync() : null;
            if (token.IsCancellationRequested) return;
            var target = pending ?? update?.TargetFullRelease;
            if (target == null)
            {
                if (!automatic) _tray.ShowBalloon("DesktopPet", "Bạn đang dùng phiên bản mới nhất.");
                return;
            }

            idleText = $"Cập nhật lên v{target.Version}";
            if (automatic)
            {
                _tray.ShowBalloon("DesktopPet", $"Đã có bản {target.Version}. Chọn “{idleText}” trong khay hệ thống.");
                return;
            }

            if (MessageBox.Show($"Cập nhật DesktopPet lên {target.Version}? Ứng dụng sẽ lưu dữ liệu và khởi động lại.",
                    "DesktopPet", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No)
                != MessageBoxResult.Yes || token.IsCancellationRequested) return;

            if (update != null)
            {
                var progress = new Progress<int>(percent =>
                {
                    if (!token.IsCancellationRequested && !item.Enabled)
                        item.Text = $"Đang tải cập nhật… {percent}%";
                });
                await _manager.DownloadUpdatesAsync(update, ((IProgress<int>)progress).Report, token);
            }
            if (token.IsCancellationRequested) return;
            if (!_save())
            {
                _tray.ShowBalloon("DesktopPet", "Chưa lưu được dữ liệu pet. Đã hoãn cập nhật.");
                return;
            }
            _manager.WaitExitThenApplyUpdates(target, silent: false, restart: true);
            System.Windows.Application.Current.Shutdown();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.WriteLine(ex);
            if (!automatic && !token.IsCancellationRequested)
                _tray.ShowBalloon("DesktopPet", "Không thể cập nhật. Hãy kiểm tra kết nối và thử lại sau.");
        }
        finally
        {
            if (!token.IsCancellationRequested)
            {
                item.Text = idleText;
                item.Enabled = true;
            }
        }
    }

    public void Dispose()
    {
        _shutdown.Cancel();
        _shutdown.Dispose();
    }
}
