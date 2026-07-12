using System.Threading;

namespace P4ThermalGuard;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(true, @"Local\P4ThermalGuard.SingleInstance", out var firstInstance);
        if (!firstInstance)
        {
            MessageBox.Show("显卡温度监控已经在运行。", "P4 温度监控", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayAppContext());
    }
}
