using Spine.Unity;

namespace RebornFrame.Spell.Spine
{
    /// <summary>
    ///     用 SkeletonAnimation 实现片段播放。传入的物体负责按当前群组解析触发器。
    /// </summary>
    public sealed class SpineUnitySkeleton : ISpineSpellClipSkeleton
    {
        readonly SkeletonAnimation _animation;
        readonly ISpineSpellObject _view;

        public SpineUnitySkeleton(SkeletonAnimation animation, ISpineSpellObject view)
        {
            _animation = animation;
            _view = view;
        }

        public void Play(string animationName, int trackIndex, bool loop)
        {
            SpineUnityClip.Play(_animation, animationName, trackIndex, 1f, loop, false, false);
        }

        public void Stop(int trackIndex)
        {
            if (_animation == null || _animation.AnimationState == null) return;
            _animation.AnimationState.ClearTrack(trackIndex);
        }

        public void Show(string animationName, int trackIndex, bool loop, float time, bool play)
        {
            var sample = SpineClipPlayback.Sample(Duration(animationName), time, 1f, loop, false, false, play);
            ShowClip(animationName, trackIndex, sample.Time, sample.TimeScale, sample.Reverse, sample.Loop);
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

        public void PlayClip(string animationName, int trackIndex, float speed, bool loop, bool pingPong, bool holdFirst)
        {
            SpineUnityClip.Play(_animation, animationName, trackIndex, speed, loop, pingPong, holdFirst);
        }

        public void ShowClip(string animationName, int trackIndex, float trackTime, float timeScale, bool reverse, bool loop)
        {
            SpineUnityClip.Show(_animation, animationName, trackIndex, trackTime, timeScale, reverse, loop);
        }
    }
}
