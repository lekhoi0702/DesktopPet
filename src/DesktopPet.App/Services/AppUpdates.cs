using System.Reflection;
using Velopack;

namespace DesktopPet.App.Services;

internal sealed class AppUpdates : IDisposable
{
    private readonly TrayIconService _tray;
    private readonly Func<bool> _save;
    private readonly UpdateManager? _manager;
    private readonly CancellationTokenSource _shutdown = new();
    private readonly string _label;

    public bool IsInstalled => _manager?.IsInstalled == true;

    public AppUpdates(TrayIconService tray, Func<bool> save)
    {
        _tray = tray;
        _save = save;
        var assembly = typeof(App).Assembly;
        var key = assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .SingleOrDefault(a => a.Key == "LanKey")?.Value;
        _manager = string.IsNullOrWhiteSpace(key) ? null : new UpdateManager(new LanSource(key));
        var version = _manager?.CurrentVersion?.ToString() ?? assembly.GetName().Version?.ToString(3);
        _label = $"Cập nhật phiên bản (v{version})";
        tray.UpdateItem.Text = _label;
        tray.UpdateItem.ToolTipText = "Nếu có bản mới, DesktopPet sẽ tự tải, lưu dữ liệu và khởi động lại.";
        tray.UpdateItem.Click += async (_, _) => await CheckAsync(automatic: false);
        var history = tray.HistoryItem;
        history.Available = !IsInstalled;
        history.Click += (_, _) =>
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(LanSource.Site)
                    { UseShellExecute = true });
            }
            catch { tray.ShowBalloon("DesktopPet", "Không mở được trình duyệt."); }
        };
    }

    public async Task CheckAsync(bool automatic)
    {
        var item = _tray.UpdateItem;
        if (!item.Enabled) return;
        if (_manager is null || !IsInstalled)
        {
            if (!automatic)
                _tray.ShowBalloon("DesktopPet", "Hãy cài bản Setup từ Trang tải DesktopPet để nhận cập nhật tự động.");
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

            idleText = $"Cập nhật phiên bản lên v{target.Version}";
            if (automatic)
            {
                _tray.ShowBalloon("DesktopPet", $"Đã có bản {target.Version}. Chọn “{idleText}” trong khay hệ thống.");
                return;
            }

            if (update != null)
            {
                item.Text = $"Đang tải v{target.Version}…";
                _tray.ShowBalloon("DesktopPet", $"Đang tải v{target.Version}. Ứng dụng sẽ lưu dữ liệu và tự khởi động lại.");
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
            item.Text = "Đang cài cập nhật…";
            _manager.WaitExitThenApplyUpdates(target, silent: true, restart: true);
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
