using System.IO;
using ClassIsland.Core.Abstractions;
using ClassIsland.Core.Attributes;
using ClassIsland.Core.Extensions.Registry;
using ClassIsland.Shared.Helpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NotifyIsland.Models;
using NotifyIsland.Services.NotificationProviders;
using NotifyIsland.Views.SettingsPages;

namespace NotifyIsland;

/// <summary>
/// NotifyIsland 插件入口类。
/// 负责加载插件配置、注册设置页和 HTTP 提醒提供方。
/// HTTP 服务端的生命周期由 HttpNotificationProvider（作为 IHostedService）管理，
/// 在应用主机关闭时自动调用 StopAsync 停止服务端并释放端口。
/// </summary>
[PluginEntrance]
public class Plugin : PluginBase
{
    private NotifyIslandSettings _settings = new();

    /// <inheritdoc />
    public override void Initialize(HostBuilderContext context, IServiceCollection services)
    {
        // 加载插件配置
        var configPath = Path.Combine(PluginConfigFolder, "Settings.json");
        try
        {
            _settings = ConfigureFileHelper.LoadConfig<NotifyIslandSettings>(configPath);
        }
        catch
        {
            _settings = new NotifyIslandSettings();
        }

        // 配置变更时自动保存
        _settings.PropertyChanged += (_, _) =>
        {
            try
            {
                ConfigureFileHelper.SaveConfig(configPath, _settings);
            }
            catch (Exception ex)
            {
                // 保存失败时不崩溃，仅记录
                Console.WriteLine($"[NotifyIsland] 保存配置失败：{ex.Message}");
            }
        };

        // 注册设置为单例，供提供方和设置页注入
        services.AddSingleton(_settings);

        // 注册设置页面
        services.AddSettingsPage<NotifyIslandSettingsPage>();

        // 注册 HTTP 提醒提供方（同时作为 IHostedService 管理 HTTP 服务端生命周期）
        services.AddNotificationProvider<HttpNotificationProvider>();
    }
}
