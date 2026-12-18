using XuanYu.Core.Xyl;
using XuanYu.Runtime;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR02R01C03B04R01
{
    private sealed class SlotWorkload
    {
        private readonly string[] _names;
        private readonly int[] _indices;
        private readonly XyrVariableSlotLayout _layout;

        public SlotWorkload(int count, bool distinct)
        {
            _names = Enumerable.Range(0, count)
                .Select(i => distinct ? $"v{i}" : "x").ToArray();
            _layout = new XyrVariableSlotLayout(_names.Prepend("input"));
            _indices = _names.Select(_layout.IndexOf).ToArray();
        }

        public double RunDictionary(IReadOnlyDictionary<string, XylValue> inputs)
        {
            int capacity = _layout.Count - 1;
            var variables = new Dictionary<string, XylValue>(inputs.Count + capacity, StringComparer.Ordinal);
            foreach (var pair in inputs)
                variables.Add(pair.Key, pair.Value);
            string previous = "input";
            foreach (string next in _names)
            {
                variables[next] = XylValue.FromNumber(variables[previous].AsNumber() + 3);
                previous = next;
            }
            return variables[previous].AsNumber();
        }

        public double RunSlots(IReadOnlyDictionary<string, XylValue> inputs)
        {
            var slots = _layout.Bind(inputs);
            int previous = 0;
            foreach (int next in _indices)
            {
                slots.Write(next, XylValue.FromNumber(slots.Read(previous, 0).AsNumber() + 3));
                previous = next;
            }
            return slots.Read(previous, 0).AsNumber();
        }
    }
}