using System.Collections.Generic;
using System.Linq;

namespace SupremeCommander2D.UI
{
    public sealed class SelectionGroups
    {
        readonly Dictionary<int, List<int>> _groups = new Dictionary<int, List<int>>();

        public void Assign(int group, IEnumerable<int> unitIds)
        {
            if (group < 1 || group > 9) return;

            if (unitIds == null)
            {
                _groups.Remove(group);
                return;
            }

            var list = unitIds.Distinct().ToList();
            if (list.Count == 0)
            {
                _groups.Remove(group);
                return;
            }

            _groups[group] = list;
        }

        public List<int> Get(int group)
        {
            if (group < 1 || group > 9) return new List<int>();
            if (_groups.TryGetValue(group, out var list))
                return list;
            return new List<int>();
        }

        public void RemoveUnit(int unitId)
        {
            if (unitId == 0) return;

            foreach (var kv in _groups.ToList())
            {
                var list = kv.Value;
                if (list == null || list.Count == 0) continue;

                int idx = list.IndexOf(unitId);
                if (idx >= 0)
                {
                    list.RemoveAt(idx);
                    if (list.Count == 0)
                        _groups.Remove(kv.Key);
                }
            }
        }
    }
}
