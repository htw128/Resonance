using Avalonia;
using Avalonia.Controls;

namespace GUI;

/// <summary>
/// 为 DataGridColumn 提供 ColumnId 附加属性，
/// 用于在偏好设置中唯一标识一列
/// </summary>
public class AttachProperties : AvaloniaObject
{
    public static readonly AttachedProperty<string> ColumnIdProperty =
        AvaloniaProperty.RegisterAttached<AttachProperties, DataGridColumn, string>("ColumnId", "");

    public static string GetColumnId(DataGridColumn column)
    {
        return column.GetValue(ColumnIdProperty);
    }

    public static void SetColumnId(DataGridColumn column, string value)
    {
        column.SetValue(ColumnIdProperty, value);
    }
}
