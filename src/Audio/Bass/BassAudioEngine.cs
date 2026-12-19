using ManagedBass;

namespace OCES.Resonance.Audio;

public class BassAudioEngine : IAudioEngine
{
    
    public bool IsAvailable { get; }
    public AudioUnavailableReason? UnavailableReason { get; }
    public Version? BassVersion { get; }
    public string? NativeLibraryPath { get; }
    
    readonly Action<string>? _log;
    bool _initialized; // 自己成功 Init 过吗？Dispose 据此决定要不要 Bass.Free
    bool _disposed;
    
    public BassAudioEngine(Action<string>? log = null)
    {
        _log = log;

        try
        {
            if (!BassNativeLoader.TryLoad(out AudioUnavailableReason? loadError, out Version? version))
            {
                UnavailableReason = loadError;
                return;
            }
            
            BassVersion = version;
            NativeLibraryPath = BassNativeLoader.BassPath;
            
            // Device = -1 → 系统默认设备；44100 Hz；DeviceInitFlags.Default = 共享模式
            // TODO M4 这里以后通过控制面板选择音频设备、采样率。
            // TODO 研究一下DeviceInitFlags的作用，后面如果可选回放引擎，把这里的选项暴露出去
            if (!Bass.Init())
            {
                Errors error = Bass.LastError;

                // 日志是给开发者看的，保持中文；给用户看的原因走结构化 Kind 由 UI 层本地化
                _log?.Invoke($"[Audio] BASS {BassVersion} 已加载，但初始化默认音频设备失败：{Describe(error)}");

                UnavailableReason = error == Errors.Already
                    ? new AudioUnavailableReason(AudioUnavailableKind.AlreadyInitialized)
                    : new AudioUnavailableReason(AudioUnavailableKind.DeviceInitFailed, error.ToString());
                return;

            }
            
            _initialized = true;
            IsAvailable = true;
            
            int device = Bass.CurrentDevice;
            string name = Bass.GetDeviceInfo(device, out DeviceInfo info) ? info.Name : "未知设备";
            
            _log?.Invoke($"[Audio] BASS {BassVersion} 初始化成功：{name}" +
                              $"\n（{EnumerateDevices().Count} 个输出设备，库文件 {NativeLibraryPath}）");
        }
        catch (Exception exception)
        {
            // 原生库损坏、无权限等：绝不能让异常冒到 UI 线程
            UnavailableReason = new AudioUnavailableReason(AudioUnavailableKind.Unexpected,
                $"{exception.GetType().Name}: {exception.Message}");
            _log?.Invoke($"[Audio] 音频引擎初始化异常：{exception.GetType().Name}: {exception.Message}");
            
            if (_initialized)      // 异常发生在 Init 成功之后：把设备还回去
            {
                _initialized = false;
                Bass.Free();
            }
        }
    }
    
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        if (_initialized)
        {
            _initialized = false;
            Bass.Free();
        }
        
        GC.SuppressFinalize(this);
    }

    public IReadOnlyList<AudioDevice> EnumerateDevices()
    {
        if (_disposed || !IsAvailable) return [];

        List<AudioDevice> devices = [];
        int count = Bass.DeviceCount;
        for (int i = 1; i < count; i++)
        {
            if (!Bass.GetDeviceInfo(i, out DeviceInfo info)) continue;
            devices.Add(new AudioDevice(
                i, info.Name, info.IsDefault || i == Bass.CurrentDevice,
                info.IsEnabled, info.Driver));
        }
        return devices;
        // 在macOS上会有一个默认设备 Default，表示跟随系统输出设备。
        // 它和默认输出的IsDefault不是同一个语义，做M4的时候要注意
    }
    public IAudioPlayer Open(string filePath)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        throw new NotSupportedException();
    }

    static string Describe(Errors error) => error switch
    {
        Errors.Device       => "没有可用的音频输出设备（Device）",
        Errors.Driver       => "音频驱动不可用或设备被独占（Driver）",
        Errors.SampleFormat => "设备不支持 44100 Hz 立体声格式（SampleFormat）",
        Errors.Memory       => "内存不足（Memory）",
        Errors.Already      => "设备已被初始化（Already）",
        _                   => $"未知处理错误（{error}）",
    };
}
