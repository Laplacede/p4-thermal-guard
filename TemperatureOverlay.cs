using System.Drawing;

namespace P4ThermalGuard;

internal sealed class TemperatureOverlay : Form
{
    private readonly Label _nameLabel;
    private readonly Label _temperatureLabel;
    private Point _dragStart;

    public TemperatureOverlay(AppConfig config)
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        Size = new Size(104, 48);
        BackColor = Color.FromArgb(70, 70, 70);
        Opacity = config.OverlayOpacity / 100.0;
        Padding = new Padding(3);

        var area = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 720);
        Location = config.OverlayX >= area.Left && config.OverlayX < area.Right - Width
            && config.OverlayY >= area.Top && config.OverlayY < area.Bottom - Height
            ? new Point(config.OverlayX, config.OverlayY)
            : new Point(area.Right - Width - 16, area.Top + 16);

        _nameLabel = new Label
        {
            Text = "Tesla P4",
            ForeColor = Color.Gainsboro,
            Font = new Font("Segoe UI", 8F),
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.Top,
            Height = 16,
            AutoEllipsis = true,
            BackColor = Color.Transparent
        };
        _temperatureLabel = new Label
        {
            Text = "--°C",
            ForeColor = Color.LightGray,
            Font = new Font("Segoe UI", 14F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent
        };
        Controls.Add(_temperatureLabel);
        Controls.Add(_nameLabel);

        foreach (Control control in new Control[] { this, _nameLabel, _temperatureLabel })
        {
            control.MouseDown += BeginDrag;
            control.MouseMove += Drag;
        }
    }

    protected override bool ShowWithoutActivation => true;

    public void ApplyConfig(AppConfig config)
    {
        Opacity = config.OverlayOpacity / 100.0;
    }

    public void ShowOverlay()
    {
        Show();
    }

    public void HideOverlay()
    {
        Hide();
    }

    public void UpdateReading(string deviceName, int temperature, ThermalState state)
    {
        _nameLabel.Text = deviceName;
        _nameLabel.Tag = deviceName;
        _temperatureLabel.Text = $"{temperature}°C";
        _temperatureLabel.ForeColor = state switch
        {
            ThermalState.Normal => Color.LightGreen,
            ThermalState.Warning => Color.Orange,
            ThermalState.Critical => Color.OrangeRed,
            ThermalState.Emergency => Color.Red,
            _ => Color.LightGray
        };
    }

    public void ShowUnavailable()
    {
        _temperatureLabel.Text = "--°C";
        _temperatureLabel.ForeColor = Color.LightGray;
    }

    private void BeginDrag(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) _dragStart = Cursor.Position;
    }

    private void Drag(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        var current = Cursor.Position;
        Location = new Point(Location.X + current.X - _dragStart.X, Location.Y + current.Y - _dragStart.Y);
        _dragStart = current;
    }

}
