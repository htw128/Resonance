namespace OCES.Resonance.Audio;

public class NullAudioEngine(AudioUnavailableReason unavailableReason) : IAudioEngine
{
    
    // 无原生库时的兜底
    public bool IsAvailable
    {
        get { return false; }
    }
    public AudioUnavailableReason? UnavailableReason { get; } = unavailableReason;
    
    public void Dispose()
    {
        GC.SuppressFinalize(this);
    }
    public IReadOnlyList<AudioDevice> EnumerateDevices()
    {
        return [];
    }
    public IAudioPlayer Open(string filePath)
    {
        return new NullAudioPlayer();
    }
}
