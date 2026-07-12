using System.Diagnostics;
using System.Globalization;

namespace P4ThermalGuard;

internal sealed class NvidiaSmiMonitor
{
    public async Task<IReadOnlyList<GpuReading>> ReadAsync(CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "nvidia-smi.exe",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        startInfo.ArgumentList.Add("--query-gpu=index,name,uuid,temperature.gpu");
        startInfo.ArgumentList.Add("--format=csv,noheader,nounits");

        using var process = new Process { StartInfo = startInfo };
        try
        {
            process.Start();
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            throw new InvalidOperationException("找不到 nvidia-smi，请确认 NVIDIA 驱动已安装。", ex);
        }

        var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            process.Kill(true);
            throw new TimeoutException("nvidia-smi 响应超时。 ");
        }

        var output = await outputTask;
        var error = await errorTask;
        if (process.ExitCode != 0)
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(error) ? "nvidia-smi 执行失败。" : error.Trim());

        var readings = Parse(output);
        if (readings.Count == 0) throw new FormatException("未能解析显卡温度。 ");
        return readings;
    }

    internal static IReadOnlyList<GpuReading> Parse(string output)
    {
        var result = new List<GpuReading>();
        foreach (var line in output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = line.Split(',', 4, StringSplitOptions.TrimEntries);
            if (parts.Length == 4 && int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var index)
                && int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out var temperature)
                && temperature is >= 0 and <= 120 && parts[2].StartsWith("GPU-", StringComparison.OrdinalIgnoreCase))
                result.Add(new GpuReading(index, parts[1], parts[2], temperature));
        }
        return result;
    }
}
