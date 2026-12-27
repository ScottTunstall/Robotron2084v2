using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;

namespace Robotron2084.LevelEditor;

/// <summary>Makes the grid's columns, one for each <see cref="WaveParameter" />.</summary>
/// <param name="errorStyles">Where the styles that mark a wrong value are (<c>CellTextStyle</c> and <c>CellEditStyle</c>), and the one for a cell (<c>CellStyle</c>).</param>
/// <param name="waveRowMenu">The menu that a right click on a wave's number opens.</param>
public sealed partial class WaveGridColumnFactory(FrameworkElement errorStyles, WaveRowMenu waveRowMenu)
{
    /// <summary>Makes a column.</summary>
    /// <param name="waveParameter">What the column shows.</param>
    /// <param name="cellIndex">Its place in <see cref="WaveRowViewModel.Cells" />.</param>
    public DataGridColumn Create(WaveParameter waveParameter, int cellIndex)
    {
        var cellPath = $"{nameof(WaveRowViewModel.Cells)}[{cellIndex}]";
        var column = CreateColumn(waveParameter, cellPath);
        column.CellStyle = CreateCellStyle(cellPath);
        column.Header = new TextBlock
        {
            Text = WordStart().Replace(waveParameter.Name, "\n"),
            TextAlignment = TextAlignment.Center,
            ToolTip = GetToolTip(waveParameter)
        };
        column.CanUserSort = false;
        if (waveParameter.Name == nameof(WaveRowViewModel.WaveNumber))
            MakeRowHeading(column);

        return column;
    }

    /// <summary>Makes a column the one that stands for the whole row: it cannot be changed, and it has the row's menu.</summary>
    /// <param name="column">The column.</param>
    private void MakeRowHeading(DataGridColumn column)
    {
        column.IsReadOnly = true;
        column.CellStyle.Setters.Add(new Setter(FrameworkElement.ContextMenuProperty, waveRowMenu));
    }

    private DataGridColumn CreateColumn(WaveParameter waveParameter, string cellPath)
    {
        if (waveParameter.ValueType == typeof(bool))
            return CreateSwitchColumn(cellPath);

        var textBinding = new Binding($"{cellPath}.{nameof(WaveCellViewModel.Text)}");
        if (waveParameter.ValueType.IsEnum)
            return new DataGridComboBoxColumn { ItemsSource = Enum.GetNames(waveParameter.ValueType), SelectedItemBinding = textBinding };

        return new DataGridTextColumn
        {
            Binding = textBinding,
            ElementStyle = (Style)errorStyles.FindResource("CellTextStyle"),
            EditingElementStyle = (Style)errorStyles.FindResource("CellEditStyle")
        };
    }

    /// <summary>Makes the style that switches a cell off while its value cannot be changed.</summary>
    /// <param name="cellPath">The path of the cell from its row.</param>
    private Style CreateCellStyle(string cellPath)
    {
        var style = new Style(typeof(DataGridCell), (Style)errorStyles.FindResource("CellStyle"));
        var isEnabledBinding = new Binding($"{cellPath}.{nameof(WaveCellViewModel.IsEnabled)}");
        style.Setters.Add(new Setter(UIElement.IsEnabledProperty, isEnabledBinding));
        return style;
    }

    /// <summary>Makes a column of check boxes that change with one click, without the cell having to be edited first.</summary>
    /// <param name="cellPath">The path of the cell from its row.</param>
    private static DataGridTemplateColumn CreateSwitchColumn(string cellPath)
    {
        var checkBox = new FrameworkElementFactory(typeof(CheckBox));
        checkBox.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        checkBox.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        checkBox.SetBinding(ToggleButton.IsCheckedProperty,
            new Binding($"{cellPath}.{nameof(WaveCellViewModel.Checked)}") { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
        return new DataGridTemplateColumn { CellTemplate = new DataTemplate { VisualTree = checkBox } };
    }

    private static string GetToolTip(WaveParameter waveParameter)
    {
        if (waveParameter.WaveLimit is { } waveLimit)
            return $"{waveParameter.Name}: from {waveLimit.Minimum} to {waveLimit.Maximum}";

        return waveParameter.Name;
    }

    /// <summary>The gap before each word of a name but the first.</summary>
    [GeneratedRegex("(?<=[a-z0-9])(?=[A-Z])")]
    private static partial Regex WordStart();
}
