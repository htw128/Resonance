using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GUI.Services;
using OCES.Resonance.Core;

namespace GUI.ViewModels;

public partial class PlayerBarViewModel : ViewModelBase
{
    readonly SyncChannel _channel;

    [ObservableProperty] AudioFileMeta? _currentFile;
    [ObservableProperty] bool _hasFile;
    [ObservableProperty] string _currentFileName = string.Empty;

    [ObservableProperty] bool _isPlaying;
    [ObservableProperty] double _currentPosition;
    [ObservableProperty] double _duration;
    [ObservableProperty] double _volume = 0.8;

    [ObservableProperty] string _positionText = "0:00.00";
    [ObservableProperty] string _durationText = "0:00.00";
    [ObservableProperty] string _remainingText = "-0:00.00";

    public PlayerBarViewModel(SyncChannel channel)
    {
        _channel = channel;
        CurrentFileName = Loc["NoFileSelected"];

        _channel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SyncChannel.SelectedFile))
            {
                LoadFile(_channel.SelectedFile);
            }
        };
    }

    void LoadFile(AudioFileMeta? file)
    {
        CurrentFile = file;
        IsPlaying = false;
        CurrentPosition = 0;

        if (file == null)
        {
            CurrentFileName = Loc["NoFileSelected"];
            Duration = 0;
            HasFile = false;
            PositionText = "0:00";
            DurationText = "0:00";
            RemainingText = "-0:00";
            return;
        }

        CurrentFileName = file.Filename;
        Duration = file.Duration;
        HasFile = true;
        UpdateTimeTexts();
    }

    void UpdateTimeTexts()
    {
        TimeSpan pos = TimeSpan.FromSeconds(CurrentPosition);
        PositionText = pos.ToString(@"m\:ss\.ff");

        TimeSpan dur = TimeSpan.FromSeconds(Duration);
        DurationText = dur.ToString(@"m\:ss\.ff");

        TimeSpan rem = TimeSpan.FromSeconds(Math.Max(0, Duration - CurrentPosition));
        RemainingText = $"-{rem.ToString(@"m\:ss\.ff")}";
    }

    [RelayCommand]
    void PlayPause()
    {
        if (CurrentFile == null) return;
        IsPlaying = !IsPlaying;
    }

    [RelayCommand]
    void SkipPrev()
    {
        if (_channel.FileList == null || _channel.FileList.Count == 0) return;
        int idx = _channel.SelectedIndex - 1;
        if (idx < 0) idx = _channel.FileList.Count - 1;
        _channel.SelectedFile = _channel.FileList[idx];
    }

    [RelayCommand]
    void SkipNext()
    {
        if (_channel.FileList == null || _channel.FileList.Count == 0) return;
        int idx = _channel.SelectedIndex + 1;
        if (idx >= _channel.FileList.Count) idx = 0;
        _channel.SelectedFile = _channel.FileList[idx];
    }

    /// <summary>
    /// 波形区点击/拖动 seek：fraction 为 0..1 的进度比例。
    /// </summary>
    public void SeekTo(double fraction)
    {
        CurrentPosition = Math.Clamp(fraction, 0, 1) * Duration;
    }

    partial void OnCurrentPositionChanged(double value)
    {
        UpdateTimeTexts();
    }
}
