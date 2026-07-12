namespace P4ThermalGuard;

internal enum ThermalState { Normal, Warning, Critical, Emergency, Unavailable }

internal sealed class TemperatureController(AppConfig config)
{
    public ThermalState State { get; private set; } = ThermalState.Normal;

    public ThermalState Update(int temperature)
    {
        if (temperature >= config.EmergencyTemperature) State = ThermalState.Emergency;
        else if (temperature >= config.CriticalTemperature) State = ThermalState.Critical;
        else if (temperature >= config.WarningTemperature && State is not ThermalState.Critical and not ThermalState.Emergency) State = ThermalState.Warning;
        else if (temperature <= config.RecoveryTemperature) State = ThermalState.Normal;
        return State;
    }

    public void MarkUnavailable() => State = ThermalState.Unavailable;
}
