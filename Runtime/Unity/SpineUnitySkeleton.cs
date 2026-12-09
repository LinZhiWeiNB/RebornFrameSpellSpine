using System;
using Spine.Unity;

namespace RebornFrame.Spell.Spine
{
    /// <summary>
    ///     用 SkeletonAnimation 实现片段播放。传入的物体负责按当前群组解析触发器。
    /// </summary>
    public sealed class SpineUnitySkeleton : ISpineSpellClipSkeleton, ISpineSpellAppearance
    {
        readonly SkeletonAnimation _animation;
        readonly ISpineSpellObject _view;

        public SpineUnitySkeleton(SkeletonAnimation animation, ISpineSpellObject view)
        {
            _animation = animation;
            _view = view;
        }

        public SkeletonAnimation Animation => _animation;

        public ISpineSpellObject View => _view;

        public void Play(string animationName, int trackIndex, bool loop)
        {
            SpineUnityClip.Play(_animation, animationName, trackIndex, 1f, loop, false, false, 0f, 0f);
        }

        public void Stop(int trackIndex)
        {
            if (_animation == null || _animation.AnimationState == null) return;
            _animation.AnimationState.ClearTrack(trackIndex);
        }

        public void Show(string animationName, int trackIndex, bool loop, float time, bool play)
        {
            var sample = SpineClipPlayback.Sample(Duration(animationName), time, 1f, loop, false, false, play);
            ShowClip(animationName, trackIndex, sample.Time, sample.TimeScale, sample.Reverse, sample.Loop, 0f, 0f);
        }

        public string ResolveTrigger(string triggerId)
        {
            return _view == null ? "" : _view.AnimationOf(triggerId) ?? "";
        }

        public float Duration(string animationName)
        {
            var data = _animation == null || _animation.Skeleton == null ? null : _animation.Skeleton.Data;
            if (data == null || string.IsNullOrEmpty(animationName)) return 0f;
            var found = data.FindAnimation(animationName);
            return found == null ? 0f : found.Duration;
        }

        public void PlayClip(string animationName, int trackIndex, float speed, bool loop, bool pingPong, bool holdFirst, float clipStart, float clipEnd)
        {
            SpineUnityClip.Play(_animation, animationName, trackIndex, speed, loop, pingPong, holdFirst, clipStart, clipEnd);
        }

        public void ShowClip(string animationName, int trackIndex, float trackTime, float timeScale, bool reverse, bool loop, float clipStart, float clipEnd)
        {
            SpineUnityClip.Show(_animation, animationName, trackIndex, trackTime, timeScale, reverse, loop, clipStart, clipEnd);
        }

        public void PresentGroup(object owner, float startSeconds, string groupName)
        {
            if (_view is ISpineSpellAppearance appearance)
                appearance.PresentGroup(owner, startSeconds, groupName);
        }

        public void PresentSkin(object owner, float startSeconds, string part, string skinName)
        {
            if (_view is ISpineSpellAppearance appearance)
                appearance.PresentSkin(owner, startSeconds, part, skinName);
        }

        public void Withdraw(object owner)
        {
            if (_view is ISpineSpellAppearance appearance) appearance.Withdraw(owner);
        }

        public void Listen(Action refresh)
        {
            if (_view is ISpineSpellAppearance appearance) appearance.Listen(refresh);
        }

        public void Unlisten(Action refresh)
        {
            if (_view is ISpineSpellAppearance appearance) appearance.Unlisten(refresh);
        }
    }
}
