using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace GUI.Views;

/// <summary>
/// 「后台任务」面板窗口（独立 Window）。
/// 使用 <c>SystemDecorations="None"</c> 自绘标题栏：关闭按钮按平台置于左（macOS）或右（Windows/Linux）。
/// </summary>
public partial class BackgroundTasksView : Window
{
    public BackgroundTasksView()
    {
        InitializeComponent();
    }

    void OnCloseClick(object? sender, RoutedEventArgs e) => Close();

    /// <summary>标题栏拖动：无原生标题栏时通过 BeginMoveDrag 实现窗口移动。</summary>
    void OnTitleBarPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Source is Button) return;
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            BeginMoveDrag(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }
}
