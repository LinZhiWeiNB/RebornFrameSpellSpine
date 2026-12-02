using System;
using System.Collections.Generic;

namespace RebornFrame.Spell.Spine
{
    /// <summary>
    ///     技能元素效果叠在骨架当前群组和外观上。同一时刻后发生的效果盖住先发生的。
    ///     撤掉一个效果后，剩下的效果重新合成。
    /// </summary>
    public sealed class SpineEffectLedger
    {
        readonly List<Entry> _entries = new List<Entry>();
        int _order;

        /// <summary>记下这个效果要换的群组。同一个 owner 再次调用会覆盖自己。</summary>
        public void PresentGroup(object owner, float startSeconds, string groupName)
        {
            var entry = Own(owner);
            entry.Start = startSeconds;
            entry.Skin = false;
            entry.Part = "";
            entry.Text = groupName ?? "";
        }

        /// <summary>记下这个效果要换的部位皮肤。同一个 owner 再次调用会覆盖自己。</summary>
        public void PresentSkin(object owner, float startSeconds, string part, string skinName)
        {
            var entry = Own(owner);
            entry.Start = startSeconds;
            entry.Skin = true;
            entry.Part = part ?? "";
            entry.Text = skinName ?? "";
        }

        /// <summary>撤掉这个效果。本来就没有时返回 false。</summary>
        public bool Withdraw(object owner)
        {
            for (var i = 0; i < _entries.Count; i++)
            {
                if (!ReferenceEquals(_entries[i].Owner, owner)) continue;
                _entries.RemoveAt(i);
                return true;
            }

            return false;
        }

        /// <summary>当前生效的群组编号。没有群组效果时返回 false。</summary>
        public bool TryGroup(SpineSetup setup, out string groupId)
        {
            groupId = "";
            var best = Latest(false, "");
            if (best == null || string.IsNullOrEmpty(best.Text)) return false;
            var resolved = setup == null ? "" : setup.FindGroup(best.Text);
            groupId = resolved.Length > 0 ? resolved : best.Text;
            return true;
        }

        /// <summary>按基础群组和当前效果合成要穿的皮肤名。</summary>
        public void WriteSkins(string baseGroup, SpineSetup setup, string defaultSkin, List<string> into)
        {
            if (into == null) return;
            var group = baseGroup ?? "";
            if (TryGroup(setup, out var over)) group = over;
            if (setup != null) setup.CollectSkins(group, defaultSkin, into);
            else into.Clear();

            var parts = new List<Entry>();
            for (var i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                if (!entry.Skin || string.IsNullOrEmpty(entry.Part)) continue;
                var slot = -1;
                for (var p = 0; p < parts.Count; p++)
                {
                    if (parts[p].Part == entry.Part)
                    {
                        slot = p;
                        break;
                    }
                }

                if (slot < 0) parts.Add(entry);
                else if (Later(entry, parts[slot])) parts[slot] = entry;
            }

            for (var i = 0; i < parts.Count; i++)
            {
                var entry = parts[i];
                if (setup != null) setup.ApplyPart(entry.Part, entry.Text, group, defaultSkin, into);
                else AddLiteral(into, entry.Text, defaultSkin);
            }
        }

        Entry Own(object owner)
        {
            for (var i = 0; i < _entries.Count; i++)
            {
                if (ReferenceEquals(_entries[i].Owner, owner)) return _entries[i];
            }

            var created = new Entry { Owner = owner, Order = ++_order };
            _entries.Add(created);
            return created;
        }

        Entry Latest(bool skin, string part)
        {
            Entry best = null;
            for (var i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                if (entry.Skin != skin) continue;
                if (skin && entry.Part != part) continue;
                if (best == null || Later(entry, best)) best = entry;
            }

            return best;
        }

        static bool Later(Entry entry, Entry other)
        {
            if (entry.Start > other.Start) return true;
            if (entry.Start < other.Start) return false;
            return entry.Order > other.Order;
        }

        static void AddLiteral(List<string> names, string value, string defaultSkin)
        {
            if (string.IsNullOrEmpty(value)) return;
            if (!string.IsNullOrEmpty(defaultSkin) && string.Equals(value, defaultSkin, StringComparison.OrdinalIgnoreCase))
                return;
            for (var i = 0; i < names.Count; i++)
            {
                if (string.Equals(names[i], value, StringComparison.Ordinal)) return;
            }

            names.Add(value);
        }

        sealed class Entry
        {
            public object Owner;
            public float Start;
            public int Order;
            public bool Skin;
            public string Part = "";
            public string Text = "";
        }
    }
}
