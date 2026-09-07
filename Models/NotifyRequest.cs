using System.Text.Json.Serialization;

namespace NotifyIsland.Models;

/// <summary>
/// HTTP 提醒请求体。对应 ClassIsland 提醒的全部可配置参数。
/// 其中 title（标题）和 title_duration（标题持续时长）为必填，其余均为可选。
/// </summary>
public class NotifyRequest
{
    // ===== 遮罩（标题）—— 必填 =====

    /// <summary>
    /// 提醒遮罩标题文本。
    /// </summary>
    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// 提醒遮罩持续时长（秒）。
    /// </summary>
    [JsonPropertyName("title_duration")]
    public double TitleDuration { get; set; } = 5.0;

    // ===== 遮罩（标题）—— 可选 =====

    /// <summary>
    /// 遮罩语音播报内容。省略时使用 title。
    /// </summary>
    [JsonPropertyName("title_voice")]
    public string? TitleVoice { get; set; }

    /// <summary>
    /// 遮罩是否启用语音播报。
    /// </summary>
    [JsonPropertyName("title_speech_enabled")]
    public bool? TitleSpeechEnabled { get; set; }

    /// <summary>
    /// 遮罩左侧图标表达式，如 "lucide(\ue0ff)"。
    /// </summary>
    [JsonPropertyName("title_left_icon")]
    public string? TitleLeftIcon { get; set; }

    /// <summary>
    /// 遮罩右侧图标表达式。
    /// </summary>
    [JsonPropertyName("title_right_icon")]
    public string? TitleRightIcon { get; set; }

    /// <summary>
    /// 遮罩是否显示右侧图标。
    /// </summary>
    [JsonPropertyName("title_has_right_icon")]
    public bool? TitleHasRightIcon { get; set; }

    /// <summary>
    /// 遮罩涟漪特效颜色（十六进制，如 #FF5722）。
    /// </summary>
    [JsonPropertyName("title_color")]
    public string? TitleColor { get; set; }

    // ===== 正文（内容）—— 全部可选 =====

    /// <summary>
    /// 提醒正文文本。省略时不显示正文。
    /// </summary>
    [JsonPropertyName("content")]
    public string? Content { get; set; }

    /// <summary>
    /// 正文持续时长（秒）。默认 5 秒。
    /// </summary>
    [JsonPropertyName("content_duration")]
    public double? ContentDuration { get; set; }

    /// <summary>
    /// 正文语音播报内容。省略时使用 content。
    /// </summary>
    [JsonPropertyName("content_voice")]
    public string? ContentVoice { get; set; }

    /// <summary>
    /// 正文是否启用语音播报。
    /// </summary>
    [JsonPropertyName("content_speech_enabled")]
    public bool? ContentSpeechEnabled { get; set; }

    /// <summary>
    /// 正文内容类型："simple"（默认，简单文本）或 "rolling"（滚动文本）。
    /// </summary>
    [JsonPropertyName("content_type")]
    public string? ContentType { get; set; }

    /// <summary>
    /// 滚动文本重复次数（仅 content_type 为 "rolling" 时生效）。默认 2。
    /// </summary>
    [JsonPropertyName("rolling_repeat_count")]
    public int? RollingRepeatCount { get; set; }

    /// <summary>
    /// 正文颜色（十六进制）。
    /// </summary>
    [JsonPropertyName("content_color")]
    public string? ContentColor { get; set; }

    // ===== 提醒级设置 —— 全部可选 =====

    /// <summary>
    /// 是否启用语音播报（整体开关）。
    /// </summary>
    [JsonPropertyName("speech_enabled")]
    public bool? SpeechEnabled { get; set; }

    /// <summary>
    /// 是否启用提醒特效（遮罩动画等）。
    /// </summary>
    [JsonPropertyName("effect_enabled")]
    public bool? EffectEnabled { get; set; }

    /// <summary>
    /// 是否启用提醒音效。
    /// </summary>
    [JsonPropertyName("sound_enabled")]
    public bool? SoundEnabled { get; set; }

    /// <summary>
    /// 提醒时是否置顶主界面。
    /// </summary>
    [JsonPropertyName("topmost")]
    public bool? Topmost { get; set; }

    /// <summary>
    /// 自定义提醒音效文件路径。
    /// </summary>
    [JsonPropertyName("sound_path")]
    public string? SoundPath { get; set; }
}
