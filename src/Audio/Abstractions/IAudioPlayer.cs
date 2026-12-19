namespace OCES.Resonance.Audio;

public interface IAudioPlayer : IDisposable
{
    TimeSpan Duration { get; }
    TimeSpan Position { get; set; }
    float Volume { get; set; }
    bool IsPlaying { get; }
    LoopMode Loop { get; set; }
    void Play(); void Pause(); void Stop();
    event EventHandler? PlaybackEnded;
}

public enum LoopMode
{
    None,
    LoopFull,
    LoopClip,
}