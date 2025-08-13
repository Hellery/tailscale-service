using System.Diagnostics;
using System.Text.RegularExpressions;

namespace tailscale_ping_service;

public class TailscaleUtil
{
    private static readonly string ExcludedIp = "100.64.0.4";
    
    public static string? GetLocalTailscaleIp()
    {
        string output = ExecuteCommand("tailscale", "ip");
        // 提取 IPv4 地址（以 100. 开头）
        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        foreach (var line in lines)
        {
            if (Regex.IsMatch(line.Trim(), @"^100\.\d+\.\d+\.\d+$"))
            {
                return line.Trim();
            }
        }
        return null;
    }
    
    public static List<string> ParseTailscaleStatus(string statusOutput, string? localIp)
    {
        var ipList = new List<string>();
        var lines = statusOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        foreach (var line in lines)
        {
            // 分割行，提取 IP 和状态
            var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 5 && Regex.IsMatch(parts[0], @"^100\.\d+\.\d+\.\d+$"))
            {
                string ip = parts[0];
                string status = parts[4];

                // 排除 offline、本机 IP 和指定 IP
                if (status != "offline" && ip != localIp && ip != ExcludedIp)
                {
                    ipList.Add(ip);
                }
            }
        }

        return ipList;
    }

    public static string ExecuteCommand(string command, string arguments)
    {
        using var process = new Process();
        process.StartInfo = new ProcessStartInfo
        {
            FileName = command,
            Arguments = arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        process.Start();
        string output = process.StandardOutput.ReadToEnd();
        string error = process.StandardError.ReadToEnd();
        process.WaitForExit();

        return string.IsNullOrEmpty(error) ? output : $"{output}\nError: {error}";
    }
}