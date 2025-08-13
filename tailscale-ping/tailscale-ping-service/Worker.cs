namespace tailscale_ping_service;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly IConfiguration _config;

    public Worker(ILogger<Worker> logger, IConfiguration config)
    {
        _logger = logger;
        _config = config;
    }

    public override Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Worker service started.");
        return base.StartAsync(cancellationToken);
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Worker service stopped.");
        return base.StopAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = 60;
        try
        {
            if (!string.IsNullOrWhiteSpace(_config.GetSection("IntervalSeconds").Value))
            {
                interval = Convert.ToInt32(_config.GetSection("IntervalSeconds").Value);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, ex.Message);
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // 获取本机 IP
                var localIp = TailscaleUtil.GetLocalTailscaleIp();
                if (string.IsNullOrEmpty(localIp))
                {
                    _logger.LogError("Failed to get local Tailscale IP.");
                    return;
                }

                // 获取 Tailscale 状态
                string statusOutput = TailscaleUtil.ExecuteCommand("tailscale", "status");
                // 解析 IP 列表
                var ipList = TailscaleUtil.ParseTailscaleStatus(statusOutput, localIp);
                // 对每个 IP 执行 ping
                foreach (var pingResult in ipList.Select(ip => TailscaleUtil.ExecuteCommand("tailscale", $"ping {ip}")))
                {
                    _logger.LogInformation(pingResult);
                }

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error: {ExMessage}", ex.Message);
            }
            
            await Task.Delay(interval * 1000, stoppingToken);
        }
    }
}