using System.Diagnostics;
using System.Drawing;

namespace P4ThermalGuard;

internal sealed class TrayAppContext : ApplicationContext
{
    private readonly AppConfig _config = AppConfig.Load();
    private readonly NvidiaSmiMonitor _monitor = new();
    private readonly TemperatureController _controller;
    private readonly TemperatureOverlay _overlay;
    private readonly NotifyIcon _tray;
    private readonly ToolStripMenuItem _statusItem = new("正在检测...") { Enabled = false };
    private readonly ToolStripMenuItem _overlayItem;
    private readonly ToolStripMenuItem _startupItem;
    private readonly System.Windows.Forms.Timer _timer = new();
    private readonly CancellationTokenSource _shutdown = new();
    private bool _checking;
    private DateTime _lastReminder = DateTime.MinValue;

    public TrayAppContext()
    {
        _controller = new TemperatureController(_config);
        _overlay = new TemperatureOverlay(_config);
        var menu = new ContextMenuStrip();
        menu.Items.Add(_statusItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("立即检测", null, async (_, _) => await CheckAsync());
        _overlayItem = new ToolStripMenuItem("显示浮窗") { Checked = _config.ShowOverlay, CheckOnClick = true };
        _overlayItem.CheckedChanged += (_, _) =>
        {
            _config.ShowOverlay = _overlayItem.Checked;
            if (_overlayItem.Checked) _overlay.ShowOverlay(); else _overlay.HideOverlay();
            _config.Save();
        };
        menu.Items.Add(_overlayItem);
        _startupItem = new ToolStripMenuItem("开机自启动")
        {
            Checked = StartupManager.IsEnabled(),
            CheckOnClick = true
        };
        _startupItem.CheckedChanged += StartupItemCheckedChanged;
        menu.Items.Add(_startupItem);
        menu.Items.Add("测试警报", null, (_, _) => ShowAlert("测试警报", "声音和通知工作正常。", ToolTipIcon.Warning));
        menu.Items.Add("打开配置目录", null, (_, _) => OpenConfigDirectory());
        menu.Items.Add("重新加载配置", null, async (_, _) => await ReloadConfigAsync());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出", null, (_, _) => ExitThread());

        _tray = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "P4 温度监控 · 正在检测",
            ContextMenuStrip = menu,
            Visible = true
        };
        _timer.Interval = _config.PollIntervalSeconds * 1000;
        _timer.Tick += async (_, _) => await CheckAsync();
        _timer.Start();
        if (_config.ShowOverlay) _overlay.ShowOverlay();
        _ = CheckAsync();
    }

    private async Task CheckAsync()
    {
        if (_checking) return;
        _checking = true;
        try
        {
            var readings = await _monitor.ReadAsync(_shutdown.Token);
            var gpu = SelectGpu(readings) ?? throw new InvalidOperationException("没有找到 Tesla P4。 ");
            if (string.IsNullOrEmpty(_config.GpuUuid)) { _config.GpuUuid = gpu.Uuid; _config.Save(); }
            var previous = _controller.State;
            var state = _controller.Update(gpu.Temperature);
            UpdateDisplay(gpu, state);
            NotifyIfNeeded(gpu, state, previous);
        }
        catch (OperationCanceledException) when (_shutdown.IsCancellationRequested) { }
        catch (Exception ex)
        {
            _controller.MarkUnavailable();
            _statusItem.Text = "监控不可用：" + Shorten(ex.Message, 70);
            _tray.Text = "P4 温度监控 · 不可用";
            _overlay.ShowUnavailable();
        }
        finally { _checking = false; }
    }

    private GpuReading? SelectGpu(IReadOnlyList<GpuReading> readings)
    {
        if (!string.IsNullOrEmpty(_config.GpuUuid))
            return readings.FirstOrDefault(x => x.Uuid.Equals(_config.GpuUuid, StringComparison.OrdinalIgnoreCase));
        return readings.FirstOrDefault(x => x.Name.Contains("Tesla P4", StringComparison.OrdinalIgnoreCase));
    }

    private void UpdateDisplay(GpuReading gpu, ThermalState state)
    {
        var stateText = StateText(state);
        _statusItem.Text = $"{gpu.Name}：{gpu.Temperature}°C · {stateText}";
        _tray.Text = Shorten($"P4 温度监控 · {gpu.Temperature}°C · {stateText}", 63);
        _overlay.UpdateReading(gpu.Name, gpu.Temperature, state);
    }

    private void NotifyIfNeeded(GpuReading gpu, ThermalState state, ThermalState previous)
    {
        var now = DateTime.Now;
        var changedToAlert = state != previous && state is ThermalState.Warning or ThermalState.Critical or ThermalState.Emergency;
        var repeated = state is ThermalState.Critical or ThermalState.Emergency && now - _lastReminder >= TimeSpan.FromSeconds(_config.ReminderSeconds);
        if (!changedToAlert && !repeated) return;
        var instruction = state == ThermalState.Warning ? "请检查风道并提高外接风扇转速。" : "请立即提高风扇转速，必要时停止 GPU 任务。";
        ShowAlert($"Tesla P4 {StateText(state)}", $"当前温度：{gpu.Temperature}°C\n{instruction}", state == ThermalState.Warning ? ToolTipIcon.Warning : ToolTipIcon.Error);
        _lastReminder = now;
    }

    private void ShowAlert(string title, string message, ToolTipIcon icon)
    {
        if (_config.PlaySound) System.Media.SystemSounds.Exclamation.Play();
        _tray.ShowBalloonTip(8000, title, message, icon);
    }

    private void UpdateStartupSetting()
    {
        try
        {
            StartupManager.SetEnabled(_startupItem.Checked);
        }
        catch (Exception ex)
        {
            _startupItem.CheckedChanged -= StartupItemCheckedChanged;
            _startupItem.Checked = StartupManager.IsEnabled();
            _startupItem.CheckedChanged += StartupItemCheckedChanged;
            _tray.ShowBalloonTip(5000, "无法修改开机自启动", Shorten(ex.Message, 120), ToolTipIcon.Error);
        }
    }

    private void StartupItemCheckedChanged(object? sender, EventArgs e) => UpdateStartupSetting();

    private async Task ReloadConfigAsync()
    {
        try
        {
            var loaded = AppConfig.ReadFromFile();
            _config.ApplyFrom(loaded);
            _timer.Interval = _config.PollIntervalSeconds * 1000;
            _overlay.ApplyConfig(_config);
            if (_overlayItem.Checked != _config.ShowOverlay)
                _overlayItem.Checked = _config.ShowOverlay;
            else if (_config.ShowOverlay)
                _overlay.ShowOverlay();
            else
                _overlay.HideOverlay();

            _lastReminder = DateTime.MinValue;
            await CheckAsync();
            _tray.ShowBalloonTip(3000, "配置已重新加载", "新设置已经生效。", ToolTipIcon.Info);
        }
        catch (Exception ex)
        {
            _tray.ShowBalloonTip(5000, "无法重新加载配置", Shorten(ex.Message, 120), ToolTipIcon.Error);
        }
    }

    private static string StateText(ThermalState state) => state switch
    {
        ThermalState.Normal => "正常", ThermalState.Warning => "警告", ThermalState.Critical => "危险",
        ThermalState.Emergency => "紧急", _ => "不可用"
    };

    private static string Shorten(string value, int length) => value.Length <= length ? value : value[..(length - 1)] + "…";

    private static void OpenConfigDirectory()
    {
        Process.Start(new ProcessStartInfo { FileName = AppConfig.DirectoryPath, UseShellExecute = true });
    }

    protected override void ExitThreadCore()
    {
        _timer.Stop();
        _shutdown.Cancel();
        _config.OverlayX = _overlay.Location.X;
        _config.OverlayY = _overlay.Location.Y;
        _config.Save();
        _overlay.Close();
        _overlay.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        _timer.Dispose();
        _shutdown.Dispose();
        base.ExitThreadCore();
    }
}
