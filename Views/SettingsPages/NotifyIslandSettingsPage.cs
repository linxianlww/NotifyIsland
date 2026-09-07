using Avalonia.Controls;
using Avalonia.Interactivity;
using ClassIsland.Core.Abstractions.Controls;
using ClassIsland.Core.Attributes;
using ClassIsland.Core.Enums.SettingsWindow;
using ClassIsland.Shared;
using Microsoft.Extensions.Logging;
using NotifyIsland.Models;

namespace NotifyIsland.Views.SettingsPages;

/// <summary>
/// NotifyIsland 插件设置页面。
/// 提供 HTTP 监听端口配置和调试日志开关。
/// </summary>
[SettingsPageInfo(
    "notifyisland.settings",
    "NotifyIsland",
    "\ue02f",
    "\ue02f",
    SettingsPageCategory.External)]
public class NotifyIslandSettingsPage : SettingsPageBase
{
    private readonly NotifyIslandSettings _settings;
    private readonly ILogger<NotifyIslandSettingsPage>? _logger;
    private readonly TextBox _portTextBox;
    private readonly ToggleSwitch _debugToggle;
    private readonly TextBlock _statusText;

    /// <summary>
    /// 构造函数。
    /// </summary>
    public NotifyIslandSettingsPage()
    {
        _settings = IAppHost.GetService<NotifyIslandSettings>();
        try
        {
            _logger = IAppHost.GetService<ILogger<NotifyIslandSettingsPage>>();
        }
        catch { }

        _logger?.LogDebug("NotifyIsland 设置页已创建。");

        // 端口输入框
        _portTextBox = new TextBox
        {
            Text = _settings.Port.ToString(),
            Watermark = "5002",
            MaxLength = 5,
            Margin = new Avalonia.Thickness(0, 4, 0, 0)
        };
        _portTextBox.LostFocus += PortTextBoxOnLostFocus;

        // 调试日志开关
        _debugToggle = new ToggleSwitch
        {
            IsChecked = _settings.EnableDebugLogging,
            Content = "启用详细 Debug 日志",
            Margin = new Avalonia.Thickness(0, 12, 0, 0)
        };
        _debugToggle.IsCheckedChanged += DebugToggleOnIsCheckedChanged;

        // 状态文本
        _statusText = new TextBlock
        {
            Text = $"当前监听端口：{_settings.Port}（http://localhost:{_settings.Port}/notify）",
            Margin = new Avalonia.Thickness(0, 12, 0, 0),
            Opacity = 0.7
        };

        // 构建布局
        var stackPanel = new StackPanel
        {
            Margin = new Avalonia.Thickness(16),
            Spacing = 4
        };

        stackPanel.Children.Add(new TextBlock
        {
            Text = "HTTP 监听端口",
            FontSize = 14,
            FontWeight = Avalonia.Media.FontWeight.SemiBold
        });
        stackPanel.Children.Add(new TextBlock
        {
            Text = "修改端口后，HTTP 服务端将自动重启并监听新端口。",
            FontSize = 12,
            Opacity = 0.6
        });
        stackPanel.Children.Add(_portTextBox);
        stackPanel.Children.Add(_debugToggle);
        stackPanel.Children.Add(_statusText);

        // 监听设置变更以更新状态显示
        _settings.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(NotifyIslandSettings.Port))
            {
                _statusText.Text = $"当前监听端口：{_settings.Port}（http://localhost:{_settings.Port}/notify）";
            }
        };

        Content = new ScrollViewer
        {
            Content = stackPanel
        };
    }

    private void PortTextBoxOnLostFocus(object? sender, RoutedEventArgs e)
    {
        if (!int.TryParse(_portTextBox.Text, out var port) || port < 1 || port > 65535)
        {
            _portTextBox.Text = _settings.Port.ToString();
            _logger?.LogWarning("无效的端口号：{Text}，已恢复为 {Port}", _portTextBox.Text, _settings.Port);
            return;
        }

        if (port != _settings.Port)
        {
            _logger?.LogInformation("用户修改端口：{OldPort} -> {NewPort}", _settings.Port, port);
            _settings.Port = port;
        }
    }

    private void DebugToggleOnIsCheckedChanged(object? sender, RoutedEventArgs e)
    {
        _settings.EnableDebugLogging = _debugToggle.IsChecked == true;
        _logger?.LogInformation("调试日志开关：{Enabled}", _settings.EnableDebugLogging);
    }
}
