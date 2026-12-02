using System;

namespace RebornFrame.Spell.Spine
{
    /// <summary>
    ///     技能 Spine 元素效果。模组 0，本地编号从 60 起。
    ///     60 更换群组，61 更换皮肤。效果作用在单位已经绑定的骨架上，并保持到被撤掉。
    /// </summary>
    public static class SpineSpellEffects
    {
        /// <summary>更换群组，模组 0、本地编号 60。</summary>
        public static readonly SpellPresentationTrackId ChangeGroup = SpellPresentationTrackId.Combine(0, 60);

        /// <summary>更换皮肤，模组 0、本地编号 61。</summary>
        public static readonly SpellPresentationTrackId ChangeSkin = SpellPresentationTrackId.Combine(0, 61);

        /// <summary>向技能包注册这两个效果。重复调用没有效果。</summary>
        public static void EnsureRegistered()
        {
            if (!SpellPresentation.IsRegistered(ChangeGroup))
                SpellPresentation.Register(ChangeGroup, new GroupFactory());
            if (!SpellPresentation.IsRegistered(ChangeSkin))
                SpellPresentation.Register(ChangeSkin, new SkinFactory());
        }

        sealed class GroupFactory : ISpellPresentationTrackFactory
        {
            public void Prepare(ReadOnlySpan<byte> parameters)
            {
                SpineChangeGroupEffect.Parser.ParseFrom(parameters.ToArray());
            }

            public ISpellPresentationTrack Create(ReadOnlySpan<byte> parameters, in SpellPresentationContext context)
            {
                var config = SpineChangeGroupEffect.Parser.ParseFrom(parameters.ToArray());
                var skeleton = Bound(context.OwnerStableId);
                return new GroupTrack(skeleton, context.DelaySeconds, config.GroupName ?? "");
            }
        }

        sealed class SkinFactory : ISpellPresentationTrackFactory
        {
            public void Prepare(ReadOnlySpan<byte> parameters)
            {
                SpineChangeSkinEffect.Parser.ParseFrom(parameters.ToArray());
            }

            public ISpellPresentationTrack Create(ReadOnlySpan<byte> parameters, in SpellPresentationContext context)
            {
                var config = SpineChangeSkinEffect.Parser.ParseFrom(parameters.ToArray());
                var skeleton = Bound(context.OwnerStableId);
                return new SkinTrack(skeleton, context.DelaySeconds, config.Part ?? "", config.SkinName ?? "");
            }
        }

        static ISpineSpellSkeleton Bound(ulong stableId)
        {
            if (!SpineSpellTracks.TryBound(stableId, out var skeleton))
                throw new InvalidOperationException($"单位 {stableId} 没有绑定 Spine 骨架。");
            return skeleton;
        }

        sealed class GroupTrack : ISpellPresentationTrack
        {
            readonly float _start;
            readonly ISpineSpellSkeleton _skeleton;
            readonly string _group;

            public GroupTrack(ISpineSpellSkeleton skeleton, float start, string group)
            {
                _skeleton = skeleton;
                _start = start;
                _group = group ?? "";
            }

            public void Play()
            {
                Apply();
            }

            public void Stop(SpellEndReason reason)
            {
                if (_skeleton is ISpineSpellAppearance appearance) appearance.Withdraw(this);
            }

            public void Show(float time, bool play)
            {
                Apply();
            }

            void Apply()
            {
                if (_group.Length == 0) return;
                if (_skeleton is ISpineSpellAppearance appearance)
                    appearance.PresentGroup(this, _start, _group);
            }
        }

        sealed class SkinTrack : ISpellPresentationTrack
        {
            readonly string _part;
            readonly ISpineSpellSkeleton _skeleton;
            readonly string _skin;
            readonly float _start;

            public SkinTrack(ISpineSpellSkeleton skeleton, float start, string part, string skin)
            {
                _skeleton = skeleton;
                _start = start;
                _part = part ?? "";
                _skin = skin ?? "";
            }

            public void Play()
            {
                Apply();
            }

            public void Stop(SpellEndReason reason)
            {
                if (_skeleton is ISpineSpellAppearance appearance) appearance.Withdraw(this);
            }

            public void Show(float time, bool play)
            {
                Apply();
            }

            void Apply()
            {
                if (_part.Length == 0) return;
                if (_skeleton is ISpineSpellAppearance appearance)
                    appearance.PresentSkin(this, _start, _part, _skin);
            }
        }
    }
}
