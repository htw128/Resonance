namespace OCES.Resonance.Audio;

public sealed record AudioDevice(int Index, string Name, bool IsDefault, bool IsEnabled, string? Driver);