namespace OCES.Resonance.Audio;

public class NullAudioPlayer : IAudioPlayer
{
    
    
    public void Dispose()
    {
        GC.SuppressFinalize(this);
    }
    public TimeSpan Duration
    {
        get { return TimeSpan.Zero; }
    }
    public TimeSpan Position
    {
        get { return TimeSpan.Zero; }
        set { }
    }
    public float Volume { get; set; }
    public bool IsPlaying { get { return false; } }
    public LoopMode Loop { get; set; }
    public void Play()
    {
       Console.WriteLine("未加载引擎，没有播放。");
    }
    public void Pause()
    {
        Console.WriteLine("未加载引擎，没有暂停。");
    }
    public void Stop()
    {
        Console.WriteLine("未加载引擎，没有停止。");
    }
    public event EventHandler? PlaybackEnded;
}
