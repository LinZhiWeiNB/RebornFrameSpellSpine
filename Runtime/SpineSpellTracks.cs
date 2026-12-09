using System;
using System.Collections.Generic;
using UnityEngine;

namespace RebornFrame.Spell.Spine
{
    /// <summary>
    ///     技能包能驱动的 Spine 骨架。游戏用 Spine.Unity 的 SkeletonAnimation 实现它。
    /// </summary>
    public interface ISpineSpellSkeleton
    {
        /// <summary>在指定轨道上播放动画。</summary>
        /// <param name="animationName">动画名。</param>
        /// <param name="trackIndex">Spine 轨道编号。</param>
        /// <param name="loop">是否循环。</param>
        void Play(string animationName, int trackIndex, bool loop);

        /// <summary>清空指定轨道。</summary>
        /// <param name="trackIndex">Spine 轨道编号。</param>
        void Stop(int trackIndex);

        /// <summary>
        ///     把动画摆到片段内第 <paramref name="time" /> 秒。
        ///     <paramref name="play" /> 为 false 时停在这一秒，为 true 时从这一秒继续播放。
        /// </summary>
        /// <param name="animationName">动画名。</param>
        /// <param name="trackIndex">Spine 轨道编号。</param>
        /// <param name="loop">是否循环。</param>
        /// <param name="time">相对片段起点的秒数。</param>
        /// <param name="play">摆完后是否继续播放。</param>
        void Show(string animationName, int trackIndex, bool loop, float time, bool play);
    }

    /// <summary>
    ///     能解析触发器并按片段选项播放的骨架。旧的 <see cref="ISpineSpellSkeleton" /> 只按动画名播放。
    /// </summary>
    public interface ISpineSpellClipSkeleton : ISpineSpellSkeleton
    {
        /// <summary>按当前群组把触发器解析成动画名。解析不到就返回空字符串。</summary>
        string ResolveTrigger(string triggerId);

        /// <summary>动画时长，秒。没有这个动画就返回 0。</summary>
        float Duration(string animationName);

        /// <summary>按片段选项自己往下播。clipStart、clipEnd 是动画里的窗口，结束不大于开始时播整段。</summary>
        void PlayClip(string animationName, int trackIndex, float speed, bool loop, bool pingPong, bool holdFirst, float clipStart, float clipEnd);

        /// <summary>把轨道摆到采样结果。trackTime 是动画里的绝对秒。preview 会反复调用，用绝对时间盖掉上一帧。</summary>
        void ShowClip(string animationName, int trackIndex, float trackTime, float timeScale, bool reverse, bool loop, float clipStart, float clipEnd);
    }

    /// <summary>能换群组、换皮肤，并在外观变化后通知正在播的片段。</summary>
    public interface ISpineSpellAppearance
    {
        /// <summary>这个效果从 <paramref name="startSeconds" /> 起换成这个群组。同一个 owner 再次调用会覆盖自己。</summary>
        void PresentGroup(object owner, float startSeconds, string groupName);

        /// <summary>这个效果从 <paramref name="startSeconds" /> 起把部位换成这张皮肤。</summary>
        void PresentSkin(object owner, float startSeconds, string part, string skinName);

        /// <summary>撤掉这个效果，剩下的效果重新合成。</summary>
        void Withdraw(object owner);

        /// <summary>外观变化时回调。片段用它按新的群组重播。</summary>
        void Listen(Action refresh);

        /// <summary>不再接收外观变化。</summary>
        void Unlisten(Action refresh);
    }

    /// <summary>一份已经解析的 Spine 数据，可以反复创建骨架。</summary>
    public interface ISpineSpellData
    {
        /// <summary>创建一具新的可播放骨架。</summary>
        /// <returns>骨架。不能为 null。</returns>
        ISpineSpellSkeleton CreateSkeleton();
    }

    /// <summary>
    ///     Spine 数据的加载入口。游戏用自己的 Spine 运行时实现它。
    ///     入参是一整份数据的字节，由实现决定如何解析。
    /// </summary>
    public interface ISpineSpellLoader
    {
        /// <summary>解析一份 Spine 数据。</summary>
        /// <param name="data">数据字节。不要修改数组内容；需要自行保存时先复制。</param>
        /// <returns>可反复创建骨架的数据。</returns>
        ISpineSpellData Load(byte[] data);
    }

    /// <summary>Spine 动画轨道种类，作者 0、本地编号 4。</summary>
    public static class SpineSpellTracks
    {
        /// <summary>注册给技能包的轨道种类。</summary>
        public static readonly SpellPresentationTrackId TypeId = SpellPresentationTrackId.Combine(0, 4);

        private static readonly Dictionary<string, byte[]> Data = new();
        private static readonly Dictionary<string, ISpineSpellData> Loaded = new();
        private static readonly Dictionary<ulong, ISpineSpellSkeleton> Skeletons = new();
        private static readonly Dictionary<ulong, Transform> Mounts = new();
        private static readonly HashSet<string> Prepared = new();
        private static ISpineSpellLoader _loader;
        private static MountedSkeletonSource _mounted;

        /// <summary>按资源键从挂点上取一具可复用的骨架。取不到就返回 null。</summary>
        public delegate ISpineSpellSkeleton MountedSkeletonSource(string dataKey, Transform mount);

        /// <summary>把单位绑定到已经适配好的 Spine 骨架。</summary>
        /// <param name="stableId">单位稳定 ID。</param>
        /// <param name="skeleton">骨架。null 表示解除绑定。</param>
        public static void Bind(ulong stableId, ISpineSpellSkeleton skeleton)
        {
            if (stableId == 0) throw new ArgumentException("稳定 ID 不能为 0。", nameof(stableId));

            if (skeleton == null) Skeletons.Remove(stableId);
            else Skeletons[stableId] = skeleton;
        }

        /// <summary>这条轨道的骨架挂在这个变换下。空变换表示解除。</summary>
        public static void BindMount(ulong stableId, Transform mount)
        {
            if (stableId == 0) throw new ArgumentException("稳定 ID 不能为 0。", nameof(stableId));

            if (mount == null) Mounts.Remove(stableId);
            else Mounts[stableId] = mount;
        }

        /// <summary>有挂点时，用这个入口复用骨架，而不是每次片段都新建。</summary>
        public static void SetMountedSource(MountedSkeletonSource source)
        {
            _mounted = source;
        }

        /// <summary>设置加载入口。更换或清空后，已解析的数据会在下次预备时重新加载。</summary>
        /// <param name="loader">加载入口。null 表示不再根据配置加载数据。</param>
        public static void SetLoader(ISpineSpellLoader loader)
        {
            _loader = loader;
            Loaded.Clear();
        }

        /// <summary>
        ///     按配置里的 data_key 登记一份 Spine 数据。预备时把这份字节交给加载入口。
        /// </summary>
        /// <param name="key">与轨道配置 data_key 相同的键。</param>
        /// <param name="data">Spine 数据字节。</param>
        public static void RegisterData(string key, byte[] data)
        {
            if (string.IsNullOrEmpty(key)) throw new ArgumentException("Spine 数据键不能为空。", nameof(key));

            if (data == null || data.Length == 0) throw new ArgumentException("Spine 数据不能为空。", nameof(data));

            var copy = new byte[data.Length];
            Buffer.BlockCopy(data, 0, copy, 0, data.Length);
            Data[key] = copy;
            Loaded.Remove(key);
        }

        /// <summary>片段开始播放前调用。编辑器用来确认骨架挂点上有朝向脚本。</summary>
        public static Action<ISpineSpellSkeleton> PrepareClip;

        /// <summary>向技能包注册 Spine 轨道和元素效果。重复调用没有效果。</summary>
        public static void EnsureRegistered()
        {
            if (!SpellPresentation.IsRegistered(TypeId))
                SpellPresentation.Register(TypeId, new Factory());
            SpineSpellEffects.EnsureRegistered();
        }

        internal static bool TryBound(ulong stableId, out ISpineSpellSkeleton skeleton)
        {
            return Skeletons.TryGetValue(stableId, out skeleton);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterOnLoad()
        {
            EnsureRegistered();
        }

        private sealed class Factory : ISpellPresentationTrackFactory
        {
            public void Prepare(ReadOnlySpan<byte> parameters)
            {
                var config = SpineSpellTrackConfig.Parser.ParseFrom(parameters.ToArray());
                if (string.IsNullOrEmpty(config.AnimationName))
                {
                    if (string.IsNullOrEmpty(config.Trigger))
                        throw new ArgumentException("Spine 轨道没有动画名。");
                }
                else
                {
                    Prepared.Add(config.AnimationName);
                }

                if (string.IsNullOrEmpty(config.DataKey)) return;

                LoadData(config.DataKey);
            }

            public ISpellPresentationTrack Create(ReadOnlySpan<byte> parameters, in SpellPresentationContext context)
            {
                var config = SpineSpellTrackConfig.Parser.ParseFrom(parameters.ToArray());
                if (!string.IsNullOrEmpty(config.DataKey)
                    && Mounts.TryGetValue(context.OwnerStableId, out var mount)
                    && mount != null
                    && _mounted != null)
                {
                    var mounted = _mounted(config.DataKey, mount);
                    if (mounted != null)
                        return new Track(mounted, config);
                }

                if (string.IsNullOrEmpty(config.AnimationName) && string.IsNullOrEmpty(config.Trigger))
                    throw new InvalidOperationException("Spine 轨道没有动画名。");

                if (!string.IsNullOrEmpty(config.AnimationName) && !Prepared.Contains(config.AnimationName))
                    throw new InvalidOperationException($"Spine 动画 {config.AnimationName} 还没有预备。");

                if (!string.IsNullOrEmpty(config.DataKey))
                {
                    if (!Loaded.TryGetValue(config.DataKey, out var data))
                        throw new InvalidOperationException($"Spine 数据 {config.DataKey} 还没有加载。");

                    var created = data.CreateSkeleton();
                    if (created == null)
                        throw new InvalidOperationException($"Spine 数据 {config.DataKey} 没有创建出骨架。");

                    return new Track(created, config);
                }

                if (!Skeletons.TryGetValue(context.OwnerStableId, out var skeleton))
                    throw new InvalidOperationException($"单位 {context.OwnerStableId} 没有绑定 Spine 骨架。");

                return new Track(skeleton, config);
            }
        }

        private static void LoadData(string key)
        {
            if (Loaded.ContainsKey(key)) return;

            if (!Data.TryGetValue(key, out var bytes))
                throw new InvalidOperationException($"Spine 数据 {key} 还没有登记。");

            if (_loader == null) throw new InvalidOperationException("还没有设置 Spine 数据加载入口。");

            var loaded = _loader.Load(bytes);
            if (loaded == null) throw new InvalidOperationException($"Spine 数据 {key} 加载结果为空。");

            Loaded[key] = loaded;
        }

        private sealed class Track : ISpellPresentationTrack
        {
            private readonly string _animationName;
            private readonly float _clipEnd;
            private readonly float _clipStart;
            private readonly bool _holdFirst;
            private readonly bool _loop;
            private readonly bool _pingPong;
            private readonly Action _refresh;
            private readonly ISpineSpellSkeleton _skeleton;
            private readonly float _speed;
            private readonly int _trackIndex;
            private readonly string _trigger;
            private bool _played;
            private bool _sampled;
            private bool _samplePlay;
            private float _sampleTime;

            public Track(ISpineSpellSkeleton skeleton, SpineSpellTrackConfig config)
            {
                _skeleton = skeleton;
                _animationName = config.AnimationName ?? "";
                _trigger = config.Trigger ?? "";
                _trackIndex = config.TrackIndex;
                _loop = config.Loop;
                _speed = config.Speed;
                _holdFirst = config.HoldFirst;
                _pingPong = config.PingPong;
                _clipStart = config.ClipStart;
                _clipEnd = config.ClipEnd;
                Action refresh = null;
                if (_skeleton is ISpineSpellAppearance appearance)
                {
                    refresh = Refresh;
                    appearance.Listen(refresh);
                }

                _refresh = refresh;
            }

            public void Play()
            {
                _played = true;
                _sampled = false;
                PrepareClip?.Invoke(_skeleton);
                PlayNow();
            }

            public void Stop(SpellEndReason reason)
            {
                if (_refresh != null && _skeleton is ISpineSpellAppearance appearance)
                    appearance.Unlisten(_refresh);
                _skeleton.Stop(_trackIndex);
            }

            public void Show(float time, bool play)
            {
                _sampled = true;
                _sampleTime = time;
                _samplePlay = play;
                PrepareClip?.Invoke(_skeleton);
                ShowNow(time, play);
            }

            void Refresh()
            {
                if (_sampled) ShowNow(_sampleTime, _samplePlay);
                else if (_played) PlayNow();
            }

            void PlayNow()
            {
                if (!Resolve(out var name))
                {
                    _skeleton.Stop(_trackIndex);
                    return;
                }

                if (_skeleton is ISpineSpellClipSkeleton clip)
                    clip.PlayClip(name, _trackIndex, _speed, _loop, _pingPong && _loop, _holdFirst && !_loop, _clipStart, _clipEnd);
                else
                    _skeleton.Play(name, _trackIndex, _loop);
            }

            void ShowNow(float time, bool play)
            {
                if (!Resolve(out var name))
                {
                    _skeleton.Stop(_trackIndex);
                    return;
                }

                if (_skeleton is ISpineSpellClipSkeleton clip)
                {
                    var sample = SpineClipPlayback.Sample(
                        clip.Duration(name),
                        time,
                        _speed,
                        _loop,
                        _pingPong,
                        _holdFirst,
                        play,
                        _clipStart,
                        _clipEnd);
                    clip.ShowClip(name, _trackIndex, sample.Time, sample.TimeScale, sample.Reverse, sample.Loop, _clipStart, _clipEnd);
                    return;
                }

                _skeleton.Show(name, _trackIndex, _loop, time, play);
            }

            bool Resolve(out string name)
            {
                if (_trigger.Length > 0 && _skeleton is ISpineSpellClipSkeleton clip)
                {
                    name = clip.ResolveTrigger(_trigger) ?? "";
                    return name.Length > 0;
                }

                name = _animationName;
                return name.Length > 0;
            }
        }
    }
}
