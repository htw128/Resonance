namespace OCES.Resonance.Audio;

public static class AudioEngineFactory
{
    public const string DisableEnvironmentVariable = "RESONANCE_AUDIO_DISABLE";

    static readonly Lock Gate = new();
    static IAudioEngine? _shared;

    /// <summary>
    /// 进程内唯一的音频引擎。BASS 的 Init/Free 是全局状态，
    /// 同进程重复 Init 会拿到 Errors.Already，所以只允许存在一个实例。
    /// 第一次调用传入的 log 会被后续调用沿用。
    /// </summary>
    /// <param name="log">日志处理器</param>
    /// <returns>初始化完成的音频引擎</returns>
    public static IAudioEngine GetShared(Action<string>? log = null)
    {
        lock (Gate)
        {
            return _shared ??= CreateCore(log);
        }
    }

    public static void ReleaseShared()
    {
        lock (Gate)
        {
            _shared?.Dispose();
            _shared = null;
        }
    }
    
    // 启动时探测：BASS 可用就用，否则 Null + 原因
    static IAudioEngine CreateCore(Action<string>? log = null)
    {
        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable(DisableEnvironmentVariable)))
        {
            AudioUnavailableReason disabled = new(AudioUnavailableKind.Disabled, DisableEnvironmentVariable);
            log?.Invoke($"[Audio] 音频输出已被环境变量 {DisableEnvironmentVariable} 禁用");
            return new NullAudioEngine(disabled);
        }

        BassAudioEngine engine = new(log);

        if (engine.IsAvailable) return engine;

        AudioUnavailableReason unavailable = engine.UnavailableReason
                                              ?? new AudioUnavailableReason(AudioUnavailableKind.Unexpected);
        log?.Invoke($"[Audio] BASS 不可用，已降级为静音引擎：{unavailable}");

        engine.Dispose();
        return new NullAudioEngine(unavailable);
    }
}
