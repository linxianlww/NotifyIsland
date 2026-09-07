using System.ComponentModel;
using Avalonia.Media;
using Avalonia.Threading;
using ClassIsland.Core.Abstractions.Services.NotificationProviders;
using ClassIsland.Core.Attributes;
using ClassIsland.Core.Models.Notification;
using ClassIsland.Shared.Models.Notification;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NotifyIsland.Models;
using NotifyIsland.Services;
using CiNotificationRequest = ClassIsland.Core.Models.Notification.NotificationRequest;
using CiNotificationSettings = ClassIsland.Shared.Models.Notification.NotificationSettings;

namespace NotifyIsland.Services.NotificationProviders;

/// <summary>
/// HTTP 提醒提供方。
/// 在应用主机启动时启动 HTTP 服务端，在停止时关闭并释放端口。
/// 收到合法的 HTTP 提醒请求后，将全部处理逻辑封送到 Avalonia UI 线程，
/// 再通过 ClassIsland 提醒系统发送提醒。
/// </summary>
[NotificationProviderInfo(
    "8F3A1B2C-4D5E-4F6A-9B7C-0D1E2F3A4B5C",
    "HTTP 提醒",
    "\ue02f",
    "通过 HTTP 接口（localhost:5002/notify）触发的提醒提供方。")]
public class HttpNotificationProvider : NotificationProviderBase, IHostedService
{
    private readonly ILogger<HttpNotificationProvider> _logger;
    private readonly NotifyIslandSettings _settings;
    private HttpNotificationServer? _server;

    /// <summary>
    /// 构造函数。依赖注入由 ClassIsland 主机自动完成。
    /// </summary>
    public HttpNotificationProvider(ILogger<HttpNotificationProvider> logger, NotifyIslandSettings settings)
    {
        _logger = logger;
        _settings = settings;
        _logger.LogDebug("HttpNotificationProvider 已实例化，当前端口配置：{Port}", _settings.Port);
    }

    // ===== IHostedService 显式实现（管理 HTTP 服务端生命周期）=====

    /// <inheritdoc />
    async Task IHostedService.StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("正在启动 NotifyIsland HTTP 服务端（端口 {Port}）...", _settings.Port);
            _server = new HttpNotificationServer(_settings.Port, OnNotificationReceived, _logger);
            await _server.StartAsync(cancellationToken);

            // 监听端口变更，实现热重启
            _settings.PropertyChanged += SettingsOnPropertyChanged;
            _logger.LogInformation("NotifyIsland 提醒提供方已启动。");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "启动 NotifyIsland HTTP 服务端失败。");
        }
    }

    /// <inheritdoc />
    async Task IHostedService.StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("正在停止 NotifyIsland 提醒提供方...");

        _settings.PropertyChanged -= SettingsOnPropertyChanged;

        if (_server != null)
        {
            await _server.StopAsync(cancellationToken);
            _server.Dispose();
            _server = null;
        }

        _logger.LogInformation("NotifyIsland 提醒提供方已停止，端口已释放。");
    }

    // ===== 设置变更处理 =====

    private async void SettingsOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(NotifyIslandSettings.Port)) return;

        _logger.LogInformation("检测到端口变更：{OldPort} -> {NewPort}，正在重启 HTTP 服务端...",
            _server?.Port ?? -1, _settings.Port);

        try
        {
            if (_server != null)
            {
                await _server.StopAsync();
                _server.Dispose();
            }

            _server = new HttpNotificationServer(_settings.Port, OnNotificationReceived, _logger);
            await _server.StartAsync();
            _logger.LogInformation("HTTP 服务端已重启，新端口：{Port}", _settings.Port);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "重启 HTTP 服务端失败。");
        }
    }

    // ===== 提醒处理 =====

    /// <summary>
    /// HTTP 服务端收到合法提醒请求时的回调。
    /// 将全部处理逻辑（构建请求 + 发送提醒）封送到 Avalonia UI 线程执行，
    /// 避免 "Call from invalid thread" 错误。
    /// </summary>
    private async Task OnNotificationReceived(NotifyRequest request)
    {
        _logger.LogDebug("收到提醒请求：title=\"{Title}\", duration={Duration}s",
            request.Title, request.TitleDuration);

        if (Dispatcher.UIThread == null)
        {
            _logger.LogError("无法获取 UI 线程 Dispatcher，提醒发送失败。");
            throw new InvalidOperationException("无法获取 UI 线程 Dispatcher。");
        }

        // 全部在 UI 线程执行：构建 NotificationRequest（涉及 Brush、图标表达式等 Avalonia 对象）
        // 和调用 ShowNotification（访问 UI 服务）
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            try
            {
                _logger.LogDebug("正在 UI 线程构建提醒请求...");
                var notificationRequest = BuildNotificationRequest(request);
                ShowNotification(notificationRequest);
                _logger.LogInformation("提醒已发送：{Title}", request.Title);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "在 UI 线程构建或发送提醒时发生异常。");
                throw;
            }
        });
    }

    /// <summary>
    /// 根据 HTTP 请求参数构建 ClassIsland 提醒请求。
    /// 必须在 UI 线程调用，因为涉及 Avalonia 对象（Brush、图标表达式等）的创建。
    /// </summary>
    private static CiNotificationRequest BuildNotificationRequest(NotifyRequest request)
    {
        // ---- 遮罩（标题）----
        var leftIcon = request.TitleLeftIcon ?? "lucide(\\ue0ff)";
        var rightIcon = request.TitleRightIcon ?? "lucide(\\ue224)";
        var hasRightIcon = request.TitleHasRightIcon ?? true;

        var maskContent = NotificationContent.CreateTwoIconsMask(
            text: request.Title,
            leftIcon: leftIcon,
            rightIcon: rightIcon,
            hasRightIcon: hasRightIcon,
            factory: content =>
            {
                content.Duration = TimeSpan.FromSeconds(request.TitleDuration);
                content.SpeechContent = request.TitleVoice ?? request.Title;
                if (request.TitleSpeechEnabled.HasValue)
                    content.IsSpeechEnabled = request.TitleSpeechEnabled.Value;
                if (!string.IsNullOrWhiteSpace(request.TitleColor))
                    content.Color = TryParseBrush(request.TitleColor);
            });

        var result = new CiNotificationRequest
        {
            MaskContent = maskContent
        };

        // ---- 正文（内容）----
        if (!string.IsNullOrWhiteSpace(request.Content))
        {
            var contentType = (request.ContentType ?? "simple").ToLowerInvariant();
            NotificationContent overlayContent;

            if (contentType == "rolling")
            {
                var duration = request.ContentDuration.HasValue
                    ? TimeSpan.FromSeconds(request.ContentDuration.Value)
                    : TimeSpan.FromSeconds(20);
                var repeatCount = request.RollingRepeatCount ?? 2;

                overlayContent = NotificationContent.CreateRollingTextContent(
                    text: request.Content,
                    duration: duration,
                    repeatCount: repeatCount,
                    factory: content =>
                    {
                        content.SpeechContent = request.ContentVoice ?? request.Content;
                        if (request.ContentSpeechEnabled.HasValue)
                            content.IsSpeechEnabled = request.ContentSpeechEnabled.Value;
                        if (!string.IsNullOrWhiteSpace(request.ContentColor))
                            content.Color = TryParseBrush(request.ContentColor);
                    });
            }
            else
            {
                overlayContent = NotificationContent.CreateSimpleTextContent(
                    text: request.Content,
                    factory: content =>
                    {
                        if (request.ContentDuration.HasValue)
                            content.Duration = TimeSpan.FromSeconds(request.ContentDuration.Value);
                        content.SpeechContent = request.ContentVoice ?? request.Content;
                        if (request.ContentSpeechEnabled.HasValue)
                            content.IsSpeechEnabled = request.ContentSpeechEnabled.Value;
                        if (!string.IsNullOrWhiteSpace(request.ContentColor))
                            content.Color = TryParseBrush(request.ContentColor);
                    });
            }

            result.OverlayContent = overlayContent;
        }

        // ---- 提醒级设置 ----
        var hasCustomSettings = request.SpeechEnabled.HasValue
                                || request.EffectEnabled.HasValue
                                || request.SoundEnabled.HasValue
                                || request.Topmost.HasValue
                                || !string.IsNullOrWhiteSpace(request.SoundPath);

        if (hasCustomSettings)
        {
            result.RequestNotificationSettings = new CiNotificationSettings
            {
                IsSettingsEnabled = true,
                IsSpeechEnabled = request.SpeechEnabled ?? false,
                IsNotificationEffectEnabled = request.EffectEnabled ?? true,
                IsNotificationSoundEnabled = request.SoundEnabled ?? false,
                IsNotificationTopmostEnabled = request.Topmost ?? false,
                NotificationSoundPath = request.SoundPath ?? string.Empty
            };
        }

        return result;
    }

    /// <summary>
    /// 尝试将颜色字符串解析为 Avalonia 画刷。解析失败返回 null。
    /// 必须在 UI 线程调用。
    /// </summary>
    private static IBrush? TryParseBrush(string? colorString)
    {
        if (string.IsNullOrWhiteSpace(colorString)) return null;
        try
        {
            return Brush.Parse(colorString);
        }
        catch
        {
            return null;
        }
    }
}
