using OCES.Resonance.Audio;

namespace AudioProbe;

public class Program
{
    static void Main(string[] args)
    {
        IAudioEngine engine = AudioEngineFactory.GetShared(Console.WriteLine);
        Console.WriteLine($"IsAvailable = {engine.IsAvailable}");
        Console.WriteLine(engine.UnavailableReason is { } reason
            ? $"UnavailableReason = {reason.Kind} / {reason.Detail}"
            : "UnavailableReason = （无）");

        Console.WriteLine(ReferenceEquals(engine, AudioEngineFactory.GetShared())
            ? "单例 ok" : "单例失败");           // 期望：单例 ok

        foreach (AudioDevice device in engine.EnumerateDevices())
            Console.WriteLine($"  [{device.Index}] {device.Name} default={device.IsDefault}");

        AudioEngineFactory.ReleaseShared();
        AudioEngineFactory.ReleaseShared();      // 幂等，不应崩
        Console.WriteLine("Release 幂等 ok");
    }
}
