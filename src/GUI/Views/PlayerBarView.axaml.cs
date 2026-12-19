using Avalonia.Controls;
using Avalonia.Input;
using GUI.ViewModels;

namespace GUI.Views;

public partial class PlayerBarView : UserControl
{
    bool _seeking;

    public PlayerBarView()
    {
        InitializeComponent();
    }

    /// <summary>
    /// 波形区按下：开始 seek 并立即跳转到按下位置。
    /// </summary>
    void OnWaveformPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        //Console.WriteLine($"[SeekDebug] Pressed sender={sender?.GetType().Name} dc={DataContext?.GetType().Name}");
        if (sender is not Control control || DataContext is not PlayerBarViewModel vm || !vm.HasFile) return;
        _seeking = true;
        SeekToPointer(vm, control, e.GetPosition(control).X);
        e.Pointer.Capture(control);
    }

    /// <summary>
    /// 波形区拖动：按住期间跟随指针 seek。
    /// </summary>
    void OnWaveformPointerMoved(object? sender, PointerEventArgs e)
    {
        if (!_seeking || sender is not Control control || DataContext is not PlayerBarViewModel vm) return;
        SeekToPointer(vm, control, e.GetPosition(control).X);
    }

    void OnWaveformPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        _seeking = false;
        if (e.Pointer.Captured != null)
            e.Pointer.Capture(null);
    }

    static void SeekToPointer(PlayerBarViewModel vm, Control control, double x)
    {
        double width = control.Bounds.Width;
        //Console.WriteLine($"[SeekDebug] SeekToPointer x={x:F1} width={width:F1}");
        if (width <= 0) return;
        vm.SeekTo(x / width);
    }
}
