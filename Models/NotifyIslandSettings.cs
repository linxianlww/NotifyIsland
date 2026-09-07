using CommunityToolkit.Mvvm.ComponentModel;

namespace NotifyIsland.Models;

/// <summary>
/// NotifyIsland 插件设置。
/// 存储在插件配置目录下的 Settings.json 中。
/// </summary>
public class NotifyIslandSettings : ObservableRecipient
{
    private int _port = 5002;
    private bool _enableDebugLogging = false;

    /// <summary>
    /// HTTP 服务端监听端口。默认 5002。
    /// </summary>
    public int Port
    {
        get => _port;
        set
        {
            if (value == _port) return;
            if (value < 1 || value > 65535) return;
            _port = value;
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// 是否启用详细 Debug 日志。
    /// </summary>
    public bool EnableDebugLogging
    {
        get => _enableDebugLogging;
        set
        {
            if (value == _enableDebugLogging) return;
            _enableDebugLogging = value;
            OnPropertyChanged();
        }
    }
}
