using Avalonia.Controls;
using System.Reflection;

namespace CrossExchange.Doyen.Models
{
    /// <summary>
    /// Simplified GridFilterValue class - replaced by GridFilterValueControl for most functionality
    /// This class is kept for backward compatibility but should be deprecated
    /// </summary>
    internal class GridFilterValue
    {
        internal required PropertyInfo PropertyInfo { get; set; }
        internal TextBox? TextBox { get; set; }
        internal NumericUpDown? NumericUpDown { get; set; }
        internal DatePicker? DatePicker { get; set; }
        internal TimePicker? TimePicker { get; set; }
        internal CheckBox? CheckBox { get; set; }
        internal ComboBox? ComboBox { get; set; }
    }
}
