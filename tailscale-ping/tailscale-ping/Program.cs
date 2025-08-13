using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Principal;
using System.Text.RegularExpressions;
using System.Threading;
using Serilog;
namespace tailscale_ping;

static class Program
{
    private static readonly string ExcludedIp = "100.64.0.4";
    
    private static void Main(string[] args)
    {
        // 检查是否以管理员身份运行
        if (!IsRunningAsAdministrator())
        {
            RestartAsAdministrator();
            return;
        }
        
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.File("logs/tailscale_ping.log", rollingInterval: RollingInterval.Day, retainedFileCountLimit: 3)
            .CreateLogger();
        
        while (true)
        {
            ExecuteTailscaleTasks();
            Thread.Sleep(60000);
        }
    }

    static bool IsRunningAsAdministrator()
    {
        var identity = WindowsIdentity.GetCurrent();
        var principal = new WindowsPrincipal(identity);
        return principal.IsInRole(WindowsBuiltInRole.Administrator);
    }

    static void RestartAsAdministrator()
    {
        try
        {
            var processInfo = new ProcessStartInfo
            {
                FileName = Process.GetCurrentProcess().MainModule?.FileName,
                UseShellExecute = true,
                Verb = "runas", // 请求提升权限
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            };

            Process.Start(processInfo);
            Environment.Exit(0); // 退出当前实例
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to restart as administrator: {ex.Message}");
            Log.Error(ex, "Failed to restart as administrator");
            Environment.Exit(1);
        }
    }
    
    static void ExecuteTailscaleTasks()
    {
        try
        {
            // 获取本机 IP
            string? localIp = GetLocalTailscaleIp();
            if (string.IsNullOrEmpty(localIp))
            {
                Log.Error("Failed to get local Tailscale IP.");
                return;
            }

            // 获取 Tailscale 状态
            string statusOutput = ExecuteCommand("tailscale", "status");
            // 解析 IP 列表
            var ipList = ParseTailscaleStatus(statusOutput, localIp);

            // 对每个 IP 执行 ping
            Log.Information($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - Starting Tailscale ping");
            foreach (var ip in ipList)
            {
                Log.Information($"Pinging {ip}...");
                string pingResult = ExecuteCommand("tailscale", $"ping {ip}");
                Log.Information(pingResult);
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex,$"Error: {ex.Message}");
        }
    }

    static string? GetLocalTailscaleIp()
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

    static List<string> ParseTailscaleStatus(string statusOutput, string? localIp)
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

    static string ExecuteCommand(string command, string arguments)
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