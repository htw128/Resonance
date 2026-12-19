using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using GUI.ViewModels;
using OCES.Resonance.Core;

namespace GUI.Behaviors;

/// <summary>
/// DataGrid 列宽同步 Behavior。
/// 附加到 DataGrid 后，自动从 ViewModel 读取保存的列宽并应用到列，
/// 同时监听列宽变化写回 ViewModel（debounce 保存）。
/// </summary>
public class DataGridColumnSyncBehavior : AvaloniaObject
{
    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<DataGridColumnSyncBehavior, DataGrid, bool>("IsEnabled");

    static readonly HashSet<DataGrid> AttachedGrids = new();

    public static void SetIsEnabled(DataGrid grid, bool value)
    {
        grid.SetValue(IsEnabledProperty, value);
        if (!value || AttachedGrids.Contains(grid)) return;
        AttachedGrids.Add(grid);

        void TryAttach()
        {
            if (grid.DataContext is FileListViewModel vm)
            {
                grid.DataContextChanged -= OnDataContextChanged;
                grid.Loaded -= OnLoaded;
                Attach(grid, vm);
            }
        }

        void OnDataContextChanged(object? s, EventArgs e) => TryAttach();
        void OnLoaded(object? s, RoutedEventArgs e) => TryAttach();

        grid.DataContextChanged += OnDataContextChanged;
        grid.Loaded += OnLoaded;
        TryAttach();
    }

    public static bool GetIsEnabled(DataGrid grid)
    {
        return grid.GetValue(IsEnabledProperty);
    }

    static void Attach(DataGrid grid, FileListViewModel vm)
    {
        // 从 ViewModel 读取保存的列宽，应用到 DataGrid 列
        foreach (DataGridColumn column in grid.Columns)
        {
            string id = AttachProperties.GetColumnId(column);
            if (string.IsNullOrEmpty(id)) continue;
            if (!vm.ColumnWidths.TryGetValue(id, out Preferences.ColumnWidthConfig? cfg)) continue;

            column.Width = cfg.Unit switch
            {
                "Star" => new DataGridLength(cfg.Width, DataGridLengthUnitType.Star),
                "Auto" => new DataGridLength(1, DataGridLengthUnitType.Auto),
                _ => new DataGridLength(cfg.Width, DataGridLengthUnitType.Pixel),
            };
        }

        // 监听列宽变化，写回 ViewModel（debounce 500ms 保存）
        DispatcherTimer? saveTimer = null;

        foreach (DataGridColumn column in grid.Columns)
        {
            string id = AttachProperties.GetColumnId(column);
            if (string.IsNullOrEmpty(id)) continue;

            column.PropertyChanged += (_, args) =>
            {
                if (args.Property != DataGridColumn.WidthProperty) return;

                DataGridLength length = (DataGridLength)args.NewValue!;
                vm.UpdateColumnWidth(id, length);

                // Debounce 保存
                saveTimer?.Stop();
                saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
                saveTimer.Tick += (_, _) =>
                {
                    saveTimer.Stop();
                    vm.SaveColumnWidths();
                };
                saveTimer.Start();
            };
        }
    }
}
