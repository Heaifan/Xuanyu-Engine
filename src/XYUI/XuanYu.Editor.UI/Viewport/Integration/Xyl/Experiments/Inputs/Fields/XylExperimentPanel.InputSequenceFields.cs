using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private sealed class ExperimentSequenceFields
    {
        private readonly XylValue _initial;
        private readonly StackPanel _rows = new() { Spacing = EditorSpacing.Xs };
        private readonly List<(Control View, TextBlock Title, Func<XylValue> Read)> _items = [];
        public Control View { get; }

        public ExperimentSequenceFields(IReadOnlyList<XylValue> values, XylValue initial)
        {
            _initial = initial;
            var scroll = new ScrollViewer { Content = _rows, MaxHeight = 210, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalContentAlignment = HorizontalAlignment.Stretch };
            var add = ExperimentTool("添加一个值", EditorIconPaths.Add, () => Add(_initial));
            View = new StackPanel { Spacing = EditorSpacing.Sm, Children = { Label("按顺序使用每个值。一个输入框只填写一个值，可以重复。"), scroll, add } };
            foreach (var value in values) Add(value);
            if (_items.Count == 0) Add(initial);
        }

        private void Add(XylValue value)
        {
            var title = Label(""); var field = SingleValueField("数值", "", value);
            var row = new Grid { ColumnDefinitions = new("Auto,*,Auto"), ColumnSpacing = EditorSpacing.Sm };
            Place(row, title, 0, 0); Place(row, field.View, 0, 1);
            var remove = ButtonFor("删除", () =>
            {
                if (_items.Count == 1) return;
                _items.RemoveAll(i => ReferenceEquals(i.View, row)); _rows.Children.Remove(row); Renumber();
            });
            remove.VerticalAlignment = VerticalAlignment.Center;
            ToolTip.SetTip(remove, "至少保留一个序列值"); Place(row, remove, 0, 2);
            _items.Add((row, title, field.Read)); _rows.Children.Add(row); Renumber();
        }

        private void Renumber()
        {
            for (int i = 0; i < _items.Count; i++) _items[i].Title.Text = $"#{i + 1}";
        }

        public IReadOnlyList<XylValue> Read()
        {
            var values = new XylValue[_items.Count];
            for (int i = 0; i < values.Length; i++)
            {
                try { values[i] = _items[i].Read(); }
                catch (FormatException error) { throw new FormatException($"序列第 {i + 1} 项：{error.Message}", error); }
            }
            return values;
        }
    }
}