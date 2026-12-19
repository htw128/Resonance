using Avalonia;
using Avalonia.Controls;
using GUI.ViewModels;

namespace GUI.Views;

/// <summary>
/// 单条 Toast 的视图。
/// 只负责两件事：把「指针是否悬停在 Toast 上」告诉 ViewModel（用于暂停/恢复倒计时），
/// 以及跟随视觉树生命周期启动/停止倒计时。位置与进出场动画由宿主（MainWindow）统一编排。
/// </summary>
public partial class ToastMessageView : UserControl
{
    public ToastMessageView()
    {
        InitializeComponent();
        Loaded += (_, _) => (DataContext as ToastMessageViewModel)?.Start();
        Unloaded += (_, _) => (DataContext as ToastMessageViewModel)?.Dispose();
    }

    /// <summary>
    /// 用 IsPointerOver 而不是 PointerExited 事件：光标在 Toast 内部子元素之间移动时
    /// PointerExited 会误触发，IsPointerOver 只在真正离开整个 Toast 时变化。
    /// </summary>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsPointerOverProperty && DataContext is ToastMessageViewModel viewModel)
        {
            viewModel.SetPointerOver(change.GetNewValue<bool>());
        }
    }
}
