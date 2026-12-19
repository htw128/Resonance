namespace OCES.Resonance.Audio;

public class BassAudioPlayer : IAudioPlayer
{
    public void Dispose()
    {
        throw new NotImplementedException();
    }
    public TimeSpan Duration { get; }
    public TimeSpan Position { get; set; }
    public float Volume { get; set; }
    public bool IsPlaying { get; }
    public LoopMode Loop { get; set; }
    public void Play()
    {
        throw new NotImplementedException();
    }
    public void Pause()
    {
        throw new NotImplementedException();
    }
    public void Stop()
    {
        throw new NotImplementedException();
    }
    public event EventHandler? PlaybackEnded;
}
