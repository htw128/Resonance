using System.ComponentModel;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using GUI.Models;
using GUI.Services;
using GUI.ViewModels;
using GUI.Views;
using OCES.Resonance.Audio;
using OCES.Resonance.Core;

namespace GUI;

public class App : Application
{
    NativeMenuItem? _aboutMenuItem;
    NativeMenuItem? _preferencesMenuItem;

    public override void Initialize()
    {
        PreferencesManager.Load();
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            IAudioEngine engine = AudioEngineFactory.GetShared(LogAudio);
            MainWindowViewModel mainWindowViewModel = new(engine);
            
            desktop.MainWindow = new MainWindow{ DataContext = mainWindowViewModel };

            if (!engine.IsAvailable)
            {
                mainWindowViewModel.ShowToast(LocalizationService.Instance["AudioEngineNotAvailable"], 
                    FormatAudioUnavailableReason(engine.UnavailableReason), 
                    ToastMessage.Levels.Error);
            }
            
            desktop.Exit += (_, __) => AudioEngineFactory.ReleaseShared();
        }

        InitializeNativeMenu();
        UpdateNativeMenuCommands();
        UpdateNativeMenuHeaders();
        LocalizationService.Instance.PropertyChanged += OnLocalizationChanged;

        base.OnFrameworkInitializationCompleted();
    }

    void InitializeNativeMenu()
    {
        NativeMenu? menu = NativeMenu.GetMenu(this);
        if (menu == null) return;
        
        List<NativeMenuItemBase> items = menu.ToList();
        _aboutMenuItem = items.ElementAtOrDefault(0) as NativeMenuItem;
        _preferencesMenuItem = items.ElementAtOrDefault(1) as NativeMenuItem;
    }

    void UpdateNativeMenuCommands()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow.DataContext: MainWindowViewModel mainWindowViewModel })
        {
            _preferencesMenuItem?.Command = mainWindowViewModel.OpenSettingsCommand;
        }
    }

    void UpdateNativeMenuHeaders()
    {
        LocalizationService localization = LocalizationService.Instance;
        _aboutMenuItem?.Header = localization["About"];
        _preferencesMenuItem?.Header = localization["Preferences"];
    }

    void OnLocalizationChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == "Item[]")
            UpdateNativeMenuHeaders();
    }
    void LogAudio(string message)
    {
        Console.WriteLine(message);
        Trace.WriteLine(message);
    }

    /// <summary>
    /// 把 Audio 层的结构化不可用原因翻译成当前界面语言的文案。
    /// Audio 层只提供 Kind + 技术细节，所有文案键都留在 GUI 的资源里。
    /// </summary>
    static string FormatAudioUnavailableReason(AudioUnavailableReason? reason)
    {
        LocalizationService loc = LocalizationService.Instance;
        if (reason is null) return loc["UnknownReason"];

        string key = reason.Kind switch
        {
            AudioUnavailableKind.Disabled                => "AudioUnavailableDisabled",
            AudioUnavailableKind.PlatformNotSupported    => "AudioUnavailablePlatform",
            AudioUnavailableKind.NativeLibraryNotFound   => "AudioUnavailableNativeNotFound",
            AudioUnavailableKind.NativeLibraryLoadFailed => "AudioUnavailableNativeLoadFailed",
            AudioUnavailableKind.DeviceInitFailed        => "AudioUnavailableDeviceInit",
            AudioUnavailableKind.AlreadyInitialized      => "AudioUnavailableAlreadyInitialized",
            _                                            => "AudioUnavailableUnexpected",
        };

        string text = loc.GetFormatted(key, reason.Detail);

        // 加载失败在 macOS 上多半是被隔离属性/签名拦下，追加一条本地化的排查提示
        if (reason.Kind == AudioUnavailableKind.NativeLibraryLoadFailed && OperatingSystem.IsMacOS())
            text += Environment.NewLine + loc["AudioUnavailableQuarantineHint"];

        return text;
    }
}
