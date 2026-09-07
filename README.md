# NotifyIsland

通过 HTTP 接口触发 ClassIsland 提醒的插件。

## 功能

- 在 `localhost:5002/notify` 启动 HTTP 服务端（端口可在设置页配置），接收 POST 请求
- 请求体为 JSON，包含 ClassIsland 提醒的全部可配置参数
- 自动注册为 ClassIsland 提醒提供方，适配应用生命周期
- 应用关闭或重启时自动停止 HTTP 服务端并释放端口
- 提供设置页面，可配置监听端口和调试日志
- 全部提醒处理逻辑在 UI 线程执行，避免跨线程错误

## 设置页面

安装后在【应用设置】中找到 "NotifyIsland" 设置页，可配置：
- **HTTP 监听端口**：默认 5002，修改后自动重启 HTTP 服务端
- **启用详细 Debug 日志**：开启后输出更详细的调试信息

## API 使用

### 请求

```
POST http://localhost:5002/notify
Content-Type: application/json
```

### 请求体参数

| 参数 | 类型 | 必填 | 说明 |
|------|------|------|------|
| `title` | string | **是** | 提醒遮罩标题文本 |
| `title_duration` | number | **是** | 遮罩持续时长（秒） |
| `title_voice` | string | 否 | 遮罩语音播报内容，省略时使用 title |
| `title_speech_enabled` | bool | 否 | 遮罩是否启用语音 |
| `title_left_icon` | string | 否 | 遮罩左图标表达式 |
| `title_right_icon` | string | 否 | 遮罩右图标表达式 |
| `title_has_right_icon` | bool | 否 | 是否显示右图标 |
| `title_color` | string | 否 | 遮罩颜色（十六进制，如 #FF5722） |
| `content` | string | 否 | 提醒正文文本，省略时不显示正文 |
| `content_duration` | number | 否 | 正文持续时长（秒），默认 5 |
| `content_voice` | string | 否 | 正文语音内容，省略时使用 content |
| `content_speech_enabled` | bool | 否 | 正文是否启用语音 |
| `content_type` | string | 否 | 正文类型：simple（默认）或 rolling（滚动文本） |
| `rolling_repeat_count` | int | 否 | 滚动文本重复次数，默认 2 |
| `content_color` | string | 否 | 正文颜色（十六进制） |
| `speech_enabled` | bool | 否 | 是否启用语音播报（整体） |
| `effect_enabled` | bool | 否 | 是否启用提醒特效 |
| `sound_enabled` | bool | 否 | 是否启用提醒音效 |
| `topmost` | bool | 否 | 提醒时是否置顶主界面 |
| `sound_path` | string | 否 | 自定义音效文件路径 |

### 示例

```bash
curl -X POST http://localhost:5002/notify \
  -H "Content-Type: application/json" \
  -d '{
    "title": "上课提醒",
    "title_duration": 3,
    "content": "下一节课：物理 14:00-14:40",
    "content_duration": 10,
    "speech_enabled": true,
    "effect_enabled": true
  }'
```

### 响应

```json
{
  "success": true,
  "code": 200,
  "message": "提醒已推送到 ClassIsland。"
}
```

## 开发者

咏叹调 Aria
