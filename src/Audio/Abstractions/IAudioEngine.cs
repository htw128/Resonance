namespace OCES.Resonance.Audio;

public interface IAudioEngine : IDisposable
{
    bool IsAvailable { get; }

    /// <summary>不可用时的结构化原因；可用时为 null。文案由 UI 层本地化。</summary>
    AudioUnavailableReason? UnavailableReason { get; }
    IReadOnlyList<AudioDevice> EnumerateDevices();
    IAudioPlayer Open(string filePath);   // 同步打开；VM 侧用 Task.Run
}
