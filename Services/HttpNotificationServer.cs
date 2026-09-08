using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using NotifyIsland.Models;

namespace NotifyIsland.Services;

/// <summary>
/// 基于 HttpListener 的 HTTP 提醒服务端。
/// 监听 http://localhost:{port}/notify，接收 POST 请求并解析 JSON 提醒参数。
/// 实现 IDisposable 以确保端口在插件卸载/应用关闭时被正确释放。
/// </summary>
public sealed class HttpNotificationServer : IDisposable
{
    /// <summary>
    /// 提醒接口路径。
    /// </summary>
    public const string NotifyPath = "/notify";

    /// <summary>
    /// 连通性检测接口路径。
    /// </summary>
    public const string PingPath = "/ping";

    private readonly Func<NotifyRequest, Task> _notificationHandler;
    private readonly ILogger? _logger;
    private HttpListener? _listener;
    private CancellationTokenSource? _cts;
    private Task? _listenTask;
    private int _disposed;
    private int _port;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    /// <summary>
    /// 创建 HTTP 服务端实例。
    /// </summary>
    /// <param name="port">监听端口。</param>
    /// <param name="notificationHandler">收到合法提醒请求时的回调。</param>
    /// <param name="logger">日志记录器（可选）。</param>
    public HttpNotificationServer(int port, Func<NotifyRequest, Task> notificationHandler, ILogger? logger = null)
    {
        _port = port;
        _notificationHandler = notificationHandler ?? throw new ArgumentNullException(nameof(notificationHandler));
        _logger = logger;
    }

    /// <summary>
    /// 当前监听端口。
    /// </summary>
    public int Port => _port;

    /// <summary>
    /// 服务端是否正在运行。
    /// </summary>
    public bool IsListening => _listener?.IsListening ?? false;

    /// <summary>
    /// 监听前缀。
    /// </summary>
    private string Prefix => $"http://localhost:{_port}/";

    /// <summary>
    /// 启动 HTTP 服务端。
    /// </summary>
    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed != 0, this);

        // 如果已经在运行，先停止
        if (_listener != null)
        {
            await StopAsync(cancellationToken);
        }

        _listener = new HttpListener();
        _listener.Prefixes.Add(Prefix);
        _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _listener.Start();
        _logger?.LogInformation("NotifyIsland HTTP 服务端已启动，监听 {Prefix}", Prefix);

        _listenTask = Task.Run(() => ListenLoopAsync(_cts.Token), _cts.Token);
        await Task.CompletedTask;
    }

    /// <summary>
    /// 停止 HTTP 服务端并等待监听循环结束。
    /// </summary>
    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        if (_disposed != 0) return;
        if (_listener == null) return;

        _logger?.LogDebug("正在停止 NotifyIsland HTTP 服务端...");
        _cts?.Cancel();
        try
        {
            _listener.Stop();
        }
        catch (ObjectDisposedException) { }

        if (_listenTask != null)
        {
            try
            {
                await _listenTask.WaitAsync(TimeSpan.FromSeconds(5), cancellationToken);
            }
            catch (TimeoutException)
            {
                _logger?.LogWarning("监听循环未能在 5 秒内结束。");
            }
            catch (OperationCanceledException) { }
            _listenTask = null;
        }

        try
        {
            _listener.Close();
        }
        catch { }
        _listener = null;
        _cts?.Dispose();
        _cts = null;

        _logger?.LogInformation("NotifyIsland HTTP 服务端已停止，端口 {Port} 已释放。", _port);
    }

    /// <summary>
    /// 监听循环：持续接受请求并分发处理。
    /// </summary>
    private async Task ListenLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested && _listener is { IsListening: true })
        {
            HttpListenerContext context;
            try
            {
                context = await _listener.GetContextAsync();
            }
            catch (HttpListenerException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (InvalidOperationException)
            {
                break;
            }

            _logger?.LogDebug("收到 HTTP 请求：{Method} {Path}", context.Request.HttpMethod, context.Request.Url?.AbsolutePath);

            // 不等待单个请求处理，避免阻塞监听循环
            _ = Task.Run(() => HandleRequestAsync(context, ct), ct);
        }
    }

    /// <summary>
    /// 处理单个 HTTP 请求。
    /// </summary>
    private async Task HandleRequestAsync(HttpListenerContext context, CancellationToken ct)
    {
        var request = context.Request;
        var response = context.Response;

        try
        {
            // 路径校验
            var path = request.Url?.AbsolutePath ?? string.Empty;

            // /ping 连通性检测：支持 GET 和 POST，返回纯文本 pong
            if (string.Equals(path, PingPath, StringComparison.OrdinalIgnoreCase))
            {
                _logger?.LogDebug("收到 ping 请求：{Method} {Path}", request.HttpMethod, path);
                await WriteTextResponseAsync(response, 200, "pong");
                return;
            }

            // 仅允许 POST
            if (!string.Equals(request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase))
            {
                _logger?.LogDebug("拒绝非 POST 请求：{Method}", request.HttpMethod);
                await WriteJsonResponseAsync(response, 405, false, $"仅支持 POST 请求，当前为 {request.HttpMethod}。");
                return;
            }

            // 提醒路径校验
            if (!string.Equals(path, NotifyPath, StringComparison.OrdinalIgnoreCase))
            {
                _logger?.LogDebug("拒绝无效路径：{Path}", path);
                await WriteJsonResponseAsync(response, 404, false, $"未找到路径 {path}。请使用 {NotifyPath} 或 {PingPath}。");
                return;
            }

            // 读取 body
            string bodyText;
            using (var reader = new StreamReader(request.InputStream, request.ContentEncoding ?? Encoding.UTF8))
            {
                bodyText = await reader.ReadToEndAsync(ct);
            }

            if (string.IsNullOrWhiteSpace(bodyText))
            {
                _logger?.LogWarning("请求体为空。");
                await WriteJsonResponseAsync(response, 400, false, "请求体为空。");
                return;
            }

            _logger?.LogDebug("请求体：{Body}", bodyText);

            // 解析 JSON
            NotifyRequest? notifyRequest;
            try
            {
                notifyRequest = JsonSerializer.Deserialize<NotifyRequest>(bodyText, JsonOptions);
            }
            catch (JsonException ex)
            {
                _logger?.LogWarning(ex, "JSON 解析失败。");
                await WriteJsonResponseAsync(response, 400, false, $"JSON 解析失败：{ex.Message}");
                return;
            }

            if (notifyRequest == null)
            {
                await WriteJsonResponseAsync(response, 400, false, "无法解析请求体。");
                return;
            }

            // 必填校验
            if (string.IsNullOrWhiteSpace(notifyRequest.Title))
            {
                _logger?.LogWarning("缺少必填参数 title。");
                await WriteJsonResponseAsync(response, 400, false, "缺少必填参数：title。");
                return;
            }

            if (notifyRequest.TitleDuration <= 0)
            {
                _logger?.LogWarning("title_duration 无效：{Duration}", notifyRequest.TitleDuration);
                await WriteJsonResponseAsync(response, 400, false, "参数 title_duration 必须大于 0。");
                return;
            }

            // 调用提醒回调（内部会封送到 UI 线程）
            try
            {
                await _notificationHandler(notifyRequest);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "发送提醒时发生异常。");
                await WriteJsonResponseAsync(response, 500, false, $"发送提醒失败：{ex.Message}");
                return;
            }

            await WriteJsonResponseAsync(response, 200, true, "提醒已推送到 ClassIsland。");
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "处理 HTTP 请求时发生未处理异常。");
            try
            {
                await WriteJsonResponseAsync(response, 500, false, $"服务器内部错误：{ex.Message}");
            }
            catch { }
        }
        finally
        {
            try
            {
                response.Close();
            }
            catch { }
        }
    }

    /// <summary>
    /// 写入 JSON 响应。
    /// </summary>
    private static async Task WriteJsonResponseAsync(HttpListenerResponse response, int statusCode, bool success, string message)
    {
        response.StatusCode = statusCode;
        response.ContentType = "application/json; charset=utf-8";

        var payload = new
        {
            success,
            code = statusCode,
            message
        };

        var json = JsonSerializer.Serialize(payload);
        var buffer = Encoding.UTF8.GetBytes(json);
        response.ContentLength64 = buffer.Length;
        await response.OutputStream.WriteAsync(buffer);
    }

    /// <summary>
    /// 写入纯文本响应。
    /// </summary>
    private static async Task WriteTextResponseAsync(HttpListenerResponse response, int statusCode, string text)
    {
        response.StatusCode = statusCode;
        response.ContentType = "text/plain; charset=utf-8";

        var buffer = Encoding.UTF8.GetBytes(text);
        response.ContentLength64 = buffer.Length;
        await response.OutputStream.WriteAsync(buffer);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

        try
        {
            _cts?.Cancel();
        }
        catch { }

        try
        {
            _listener?.Close();
        }
        catch { }

        _cts?.Dispose();
    }
}
