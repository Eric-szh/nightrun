using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{









    internal sealed class FactoryWrap
    {
        private sealed class Entry
        {
            public Func<GameItem> Orig;
            public Func<GameItem> Wrapped;
        }

        private readonly string _tag;
        private readonly Func<IEnumerable<string>> _ids;
        private readonly Action<GameItem, string> _add;
        private readonly Action<string> _patch;
        private readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>();
        private ModItemDirectory _dir;
        private int _retries;


        public FactoryWrap(string tag, Func<IEnumerable<string>> ids, Action<GameItem, string> add, Action<string> patch)
        {
            _tag = tag; _ids = ids; _add = add; _patch = patch;
        }



        public bool HasDir { get { return !ReferenceEquals(_dir, null); } }


        public bool Knows(string id) { return _entries.ContainsKey(id); }


        public bool Installed(string id)
        {
            Entry e;
            return _entries.TryGetValue(id, out e) && e.Wrapped != null && DirectoryMaster.GetFactory<GameItem>(id) == e.Wrapped;
        }


        public void OnDirectoryInit(ModItemDirectory dir)
        {
            _dir = dir;
            _retries = 0;
            if (!InstallAll("物品目录初始化")) Retry();
        }


        public void OnGameLoadedInit()
        {
            if (HasDir) InstallAll("读档前");
        }

        private bool InstallAll(string when)
        {
            bool all = true;
            foreach (string id in _ids()) all &= Install(id, when);
            return all;
        }

        private void Retry()
        {
            if (_retries >= 2) { ProbeLog.Line("!! [" + _tag + "] 两次重试都没把创建函数全换上，没换上的照原版"); ProbeLog.Flush(); return; }
            float delay = _retries == 0 ? 0.01f : 1f;
            _retries++;
            ModHelper.Delay(NightRunMod.Id, delay, () => ProbeLog.Try(_tag + "：重试", () =>
            {
                bool before = true;
                foreach (string id in _ids()) before &= Installed(id);
                if (before) { ProbeLog.Flush(); return; }
                bool ok = InstallAll("重试 " + _retries);
                ProbeLog.Try(_tag + "：补上", () => _patch("重试 " + _retries + " 换上后"));
                if (!ok) Retry();
                ProbeLog.Flush();
            }));
        }


        public bool Install(string id, string when)
        {
            if (Installed(id)) return true;
            Func<GameItem> cur = DirectoryMaster.GetFactory<GameItem>(id);
            if (cur == null) { ProbeLog.Line("[" + _tag + "] " + when + "：目录里还没有 " + id + " 的创建函数"); return false; }
            var e = new Entry { Orig = cur };
            e.Wrapped = () =>
            {
                GameItem item = cur();
                if (item != null) _add(item, id);
                return item;
            };
            _entries[id] = e;
            bool ok = Swap(id, e.Wrapped);
            Func<GameItem> now = DirectoryMaster.GetFactory<GameItem>(id);
            if (!ok || now != e.Wrapped)
            {
                ProbeLog.Line("!! [" + _tag + "] " + when + "：登记 " + id + " 换过的创建函数失败（Add 返回 " + ok + "），放回原函数");
                if (now == null) _dir.Add(id, e.Orig);
                e.Wrapped = null;
                return false;
            }
            ProbeLog.Line("[" + _tag + "] " + when + "：换了 " + id + " 的创建函数");
            return true;
        }


        public void Uninstall()
        {
            foreach (string id in _entries.Keys) Restore(id);
        }


        public void Restore(string id)
        {
            if (!Installed(id)) return;
            Entry e = _entries[id];
            Swap(id, e.Orig);
            e.Wrapped = null;
            ProbeLog.Line("[" + _tag + "] 放回了原来的 " + id + " 的创建函数");
        }


        private bool Swap(string id, Func<GameItem> make)
        {
            for (int i = 0; i < 8 && DirectoryMaster.Remove<GameItem>(id); i++) { }
            return _dir.Add(id, make);
        }
#if !NR_RELEASE

        internal void DevForget(string id) { Restore(id); _entries.Remove(id); }
#endif
    }
}
