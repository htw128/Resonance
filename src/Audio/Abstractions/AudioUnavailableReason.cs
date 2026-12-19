namespace OCES.Resonance.Audio;

/// <summary>
/// 音频引擎不可用的原因分类。UI 层据此选择对应的本地化文案，
/// 从而让 Audio 项目不依赖任何界面资源。
/// </summary>
public enum AudioUnavailableKind
{
    /// <summary>被环境变量强制禁用。</summary>
    Disabled,

    /// <summary>当前平台没有提供对应的原生库。</summary>
    PlatformNotSupported,

    /// <summary>原生库文件不存在。</summary>
    NativeLibraryNotFound,

    /// <summary>原生库存在但无法加载（架构不符、被隔离/签名拦下、符号缺失等）。</summary>
    NativeLibraryLoadFailed,

    /// <summary>原生库加载正常，但音频设备初始化失败。</summary>
    DeviceInitFailed,

    /// <summary>BASS 已被同进程的其它实例初始化。</summary>
    AlreadyInitialized,

    /// <summary>其它未预期异常。</summary>
    Unexpected,
}

/// <summary>
/// 引擎不可用的结构化原因。
/// <para>
/// <see cref="Detail"/> 是技术细节（文件路径、BASS 错误码、异常消息），只负责展示、不参与翻译；
/// 面向用户的文案由 UI 层按 <see cref="Kind"/> 选择本地化资源后再格式化进来。
/// </para>
/// </summary>
public sealed record AudioUnavailableReason(AudioUnavailableKind Kind, string Detail = "")
{
    /// <summary>日志用的技术描述（不是给最终用户看的）。</summary>
    public override string ToString()
        => string.IsNullOrEmpty(Detail) ? Kind.ToString() : $"{Kind}: {Detail}";
}
