using System.Text.Json;

namespace P4ThermalGuard;

internal sealed class AppConfig
{
    public string GpuUuid { get; set; } = "";
    public int PollIntervalSeconds { get; set; } = 3;
    public int WarningTemperature { get; set; } = 75;
    public int CriticalTemperature { get; set; } = 84;
    public int EmergencyTemperature { get; set; } = 88;
    public int RecoveryTemperature { get; set; } = 70;
    public int ReminderSeconds { get; set; } = 30;
    public bool PlaySound { get; set; } = true;
    public bool ShowOverlay { get; set; } = true;
    public int OverlayX { get; set; } = -1;
    public int OverlayY { get; set; } = -1;
    public int OverlayOpacity { get; set; } = 76;

    public static string DirectoryPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "P4ThermalGuard");
    public static string FilePath => Path.Combine(DirectoryPath, "config.json");

    public static AppConfig Load()
    {
        Directory.CreateDirectory(DirectoryPath);
        AppConfig config;
        try
        {
            config = File.Exists(FilePath)
                ? JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(FilePath)) ?? new AppConfig()
                : new AppConfig();
        }
        catch (Exception)
        {
            config = new AppConfig();
        }

        config.Validate();
        config.Save();
        return config;
    }

    public void Save()
    {
        Directory.CreateDirectory(DirectoryPath);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }

    public static AppConfig ReadFromFile()
    {
        var json = File.ReadAllText(FilePath);
        var config = JsonSerializer.Deserialize<AppConfig>(json)
            ?? throw new InvalidDataException("配置文件内容为空。");
        config.Validate();
        return config;
    }

    public void ApplyFrom(AppConfig source)
    {
        GpuUuid = source.GpuUuid;
        PollIntervalSeconds = source.PollIntervalSeconds;
        WarningTemperature = source.WarningTemperature;
        CriticalTemperature = source.CriticalTemperature;
        EmergencyTemperature = source.EmergencyTemperature;
        RecoveryTemperature = source.RecoveryTemperature;
        ReminderSeconds = source.ReminderSeconds;
        PlaySound = source.PlaySound;
        ShowOverlay = source.ShowOverlay;
        OverlayOpacity = source.OverlayOpacity;
    }

    private void Validate()
    {
        PollIntervalSeconds = Math.Clamp(PollIntervalSeconds, 1, 60);
        ReminderSeconds = Math.Clamp(ReminderSeconds, 10, 3600);
        WarningTemperature = Math.Clamp(WarningTemperature, 20, 100);
        CriticalTemperature = Math.Clamp(CriticalTemperature, WarningTemperature + 1, 105);
        EmergencyTemperature = Math.Clamp(EmergencyTemperature, CriticalTemperature + 1, 110);
        RecoveryTemperature = Math.Clamp(RecoveryTemperature, 10, WarningTemperature - 1);
        GpuUuid = GpuUuid.Length <= 128 ? GpuUuid : "";
        OverlayOpacity = Math.Clamp(OverlayOpacity, 10, 100);
    }
}
