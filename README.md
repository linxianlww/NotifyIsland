# NotifyIsland

<div align="center">

![NotifyIsland](icon.png)

**通过 HTTP 接口触发 ClassIsland 提醒的插件**

在本地启动 HTTP 服务端，接收 POST JSON 请求并将其转换为 ClassIsland 原生提醒展示。

[![Version](https://img.shields.io/badge/version-1.0.1.0-blue.svg)](https://github.com/linxianlww/NotifyIsland/releases)
[![Platform](https://img.shields.io/badge/platform-Windows-lightgrey.svg)](https://www.microsoft.com/windows)
[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4.svg)](https://dotnet.microsoft.com/)
[![License](https://img.shields.io/badge/license-LGPLv3-green.svg)](https://www.gnu.org/licenses/lgpl-3.0.html)

</div>

---

## 目录

- [功能特性](#功能特性)
- [安装指南](#安装指南)
- [设置页面](#设置页面)
- [快速上手](#快速上手)
- [API 文档](#api-文档)
  - [连通性检测 — /ping](#1-连通性检测--ping)
  - [发送提醒 — /notify](#2-发送提醒--notify)
- [使用示例](#使用示例)
  - [PowerShell](#powershell)
  - [Bash (Linux / macOS)](#bash-linux--macos)
- [注意事项](#注意事项)
- [开发者](#开发者)
- [许可证](#许可证)
- [版本历史](#版本历史)

---

## 功能特性

- 本地 HTTP 服务端：在 `localhost:5002/notify` 启动 HTTP 接口（端口可在设置页配置）
- 完整参数支持：请求体为 JSON，覆盖 ClassIsland 提醒的全部可配置参数，包括遮罩标题、正文内容、语音播报、提醒特效、音效、图标、颜色等
- 连通性检测：提供 `/ping` 接口，随时确认服务运行状态
- 自动生命周期管理：自动注册为 ClassIsland 提醒提供方，在应用关闭或重启时自动停止 HTTP 服务端并释放端口
- 可视化设置页面：在 ClassIsland 设置中直接配置监听端口和调试日志
- 线程安全：全部提醒处理逻辑在 UI 线程执行，避免跨线程错误
- 热更新端口：修改监听端口后服务端自动重启，旧端口立即释放

---

## 安装指南

### 前置要求

| 项目 | 要求 |
|------|------|
| 操作系统 | Windows 10 及以上 |
| 运行时 | .NET 8.0 Desktop Runtime |
| 主体软件 | ClassIsland（任意支持插件的版本） |

### 安装步骤

1. 前往 [Releases](https://github.com/linxianlww/NotifyIsland/releases) 页面下载最新的 `NotifyIsland.cipx` 插件包
2. 打开 **ClassIsland** → 点击左侧 **【应用设置】** → **【插件】** → **【导入插件】**
3. 在文件选择器中找到并选择下载的 `NotifyIsland.cipx` 文件
4. 导入完成后，插件自动启动，HTTP 服务端开始监听

> **提示：** 安装后可在插件列表中找到 NotifyIsland，可在此处启用/禁用插件。

---

## 设置页面

安装后在 **【应用设置】** 中找到 **NotifyIsland** 设置页，可配置以下选项：

| 设置项 | 默认值 | 说明 |
|--------|--------|------|
| HTTP 监听端口 | `5002` | 修改后 HTTP 服务端自动重启并监听新端口，旧端口立即释放 |
| 启用详细 Debug 日志 | 关闭 | 开启后在 ClassIsland 日志中输出更详细的调试信息（请求体、路径分发等） |

---

## 快速上手

### 1. 检测服务连通性

确认 HTTP 服务端正常运行：

```bash
curl http://localhost:5002/ping
# 返回: pong
```

### 2. 发送第一条提醒

只需要一个标题即可发送提醒：

```bash
curl -X POST http://localhost:5002/notify \
  -H "Content-Type: application/json" \
  -d '{"title": "Hello NotifyIsland!", "title_duration": 3}'
```

### 3. 查看响应

成功时返回 `200 OK`：

```json
{
  "success": true,
  "code": 200,
  "message": "提醒已推送到 ClassIsland。"
}
```

---

## API 文档

### 1. 连通性检测 — `/ping`

用于判断 HTTP 服务端是否正常运行。

```
GET  http://localhost:5002/ping
POST http://localhost:5002/ping
```

**响应：**

```
pong
```

- 状态码：`200 OK`
- Content-Type：`text/plain`

---

### 2. 发送提醒 — `/notify`

```
POST http://localhost:5002/notify
Content-Type: application/json
```

#### 请求体参数

##### 遮罩（标题）— 必填参数

| 字段 | 类型 | 必填 | 默认值 | 说明 |
|------|------|------|--------|------|
| `title` | string | **是** | — | 提醒遮罩标题文本 |
| `title_duration` | number | **是** | `5` | 遮罩持续时长（秒），必须大于 0 |

##### 遮罩（标题）— 可选参数

| 字段 | 类型 | 必填 | 默认值 | 说明 |
|------|------|------|--------|------|
| `title_voice` | string | 否 | 同 `title` | 遮罩语音播报内容，省略时使用 title |
| `title_speech_enabled` | bool | 否 | `false` | 遮罩是否启用语音播报 |
| `title_left_icon` | string | 否 | `lucide(\ue0fe)` | 遮罩左侧图标表达式（默认 info 图标） |
| `title_right_icon` | string | 否 | `lucide(\ue224)` | 遮罩右侧图标表达式 |
| `title_has_right_icon` | bool | 否 | `false` | 是否显示右侧图标 |
| `title_color` | string | 否 | — | 遮罩涟漪特效颜色（十六进制，如 `#FF5722`） |

##### 正文（内容）— 全部可选

| 字段 | 类型 | 必填 | 默认值 | 说明 |
|------|------|------|--------|------|
| `content` | string | 否 | — | 提醒正文文本，省略时不显示正文 |
| `content_duration` | number | 否 | `5`（simple）/ `20`（rolling） | 正文持续时长（秒） |
| `content_voice` | string | 否 | 同 `content` | 正文语音播报内容，省略时使用 content |
| `content_speech_enabled` | bool | 否 | `false` | 正文是否启用语音播报 |
| `content_type` | string | 否 | `simple` | 正文类型：`simple`（简单文本）或 `rolling`（滚动文本） |
| `rolling_repeat_count` | int | 否 | `2` | 滚动文本重复次数（仅 `content_type=rolling` 时生效） |
| `content_color` | string | 否 | — | 正文颜色（十六进制） |

##### 提醒级设置 — 全部可选

| 字段 | 类型 | 必填 | 默认值 | 说明 |
|------|------|------|--------|------|
| `speech_enabled` | bool | 否 | `false` | 是否启用语音播报（整体开关） |
| `effect_enabled` | bool | 否 | `true` | 是否启用提醒特效（遮罩动画等） |
| `sound_enabled` | bool | 否 | `false` | 是否启用提醒音效 |
| `topmost` | bool | 否 | `false` | 提醒时是否置顶主界面 |
| `sound_path` | string | 否 | — | 自定义提醒音效文件路径 |

> **注意：** 所有语音相关参数（`title_speech_enabled`、`content_speech_enabled`、`speech_enabled`）默认均为关闭状态，如需语音播报请显式设置为 `true`。

#### 响应

成功时：

```json
{
  "success": true,
  "code": 200,
  "message": "提醒已推送到 ClassIsland。"
}
```

失败时：

```json
{
  "success": false,
  "code": 400,
  "message": "缺少必填参数：title。"
}
```

#### 状态码说明

| 状态码 | 说明 |
|--------|------|
| `200` | 提醒推送成功 |
| `400` | 请求参数错误（缺少必填项、JSON 解析失败等） |
| `404` | 路径不存在 |
| `405` | 请求方法不允许（/notify 仅支持 POST） |
| `500` | 服务器内部错误 |

---

## 使用示例

### PowerShell

#### 检测连通性

```powershell
Invoke-RestMethod -Uri "http://localhost:5002/ping" -Method Get
```

#### 发送最简提醒（仅标题）

```powershell
$body = @{
    title = "上课提醒"
    title_duration = 3
} | ConvertTo-Json

Invoke-RestMethod -Uri "http://localhost:5002/notify" -Method Post -ContentType "application/json" -Body $body
```

#### 发送完整提醒（含正文、语音、特效）

```powershell
$body = @{
    title = "上课提醒"
    title_duration = 3
    title_speech_enabled = $true
    content = "下一节课：物理 14:00-14:40"
    content_duration = 10
    content_speech_enabled = $true
    speech_enabled = $true
    effect_enabled = $true
    sound_enabled = $true
} | ConvertTo-Json

Invoke-RestMethod -Uri "http://localhost:5002/notify" -Method Post -ContentType "application/json" -Body $body
```

#### 发送滚动文本提醒（适合长公告）

```powershell
$body = @{
    title = "公告"
    title_duration = 5
    content = "今天下午三点在会议室召开全体会议，请准时参加。"
    content_type = "rolling"
    content_duration = 15
    rolling_repeat_count = 3
} | ConvertTo-Json

Invoke-RestMethod -Uri "http://localhost:5002/notify" -Method Post -ContentType "application/json" -Body $body
```

---

### Bash (Linux / macOS)

#### 检测连通性

```bash
curl -X GET http://localhost:5002/ping
```

#### 发送最简提醒（仅标题）

```bash
curl -X POST http://localhost:5002/notify \
  -H "Content-Type: application/json" \
  -d '{
    "title": "上课提醒",
    "title_duration": 3
  }'
```

#### 发送完整提醒（含正文、语音、特效）

```bash
curl -X POST http://localhost:5002/notify \
  -H "Content-Type: application/json" \
  -d '{
    "title": "上课提醒",
    "title_duration": 3,
    "title_speech_enabled": true,
    "content": "下一节课：物理 14:00-14:40",
    "content_duration": 10,
    "content_speech_enabled": true,
    "speech_enabled": true,
    "effect_enabled": true,
    "sound_enabled": true
  }'
```

#### 发送滚动文本提醒（适合长公告）

```bash
curl -X POST http://localhost:5002/notify \
  -H "Content-Type: application/json" \
  -d '{
    "title": "公告",
    "title_duration": 5,
    "content": "今天下午三点在会议室召开全体会议，请准时参加。",
    "content_type": "rolling",
    "content_duration": 15,
    "rolling_repeat_count": 3
  }'
```

---

## 注意事项

- HTTP 服务端默认仅监听 `localhost`，不对外网开放，保证安全
- 如需通过局域网其他设备推送提醒，请自行配置端口转发或反向代理，并注意安全风险
- 修改监听端口后，服务端会自动重启，旧端口立即释放
- 语音播报功能依赖 ClassIsland 内置语音引擎，需在系统中配置语音包
- 自定义音效文件路径建议使用绝对路径，避免因工作目录不同而找不到文件
- 所有时间相关字段的单位均为**秒**（s），支持小数如 `1.5`

---

## **开发者**

**咏叹调 Aria**

- GitHub: [@linxianlww](https://github.com/linxianlww)
- 项目主页: [NotifyIsland](https://github.com/linxianlww/NotifyIsland)

---

## 许可证

本项目遵循 ClassIsland 插件 SDK 的开源许可 — [LGPLv3](https://www.gnu.org/licenses/lgpl-3.0.html)。

---

## 版本历史

### v1.0.1.0

- 新增 `/ping` 连通性检测接口（支持 GET 和 POST）
- 调整默认参数：所有语音相关选项默认关闭，左图标默认使用 info 图标，右图标默认关闭
- 优化 404 错误提示，包含可用路径信息（`/notify` 和 `/ping`）
- 修复校验逻辑：`title_duration` 严格校验必须大于 0

### v1.0.0.0

- 初始版本发布
- 支持通过 HTTP POST JSON 触发 ClassIsland 提醒
- 支持遮罩标题、正文、语音、特效、音效等全部可配置参数
- 提供设置页面，可配置监听端口和调试日志
