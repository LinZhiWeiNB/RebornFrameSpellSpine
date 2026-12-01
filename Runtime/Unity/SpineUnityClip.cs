using Spine;
using Spine.Unity;

namespace RebornFrame.Spell.Spine
{
    /// <summary>在 SkeletonAnimation 上播放片段选项。来回播放用 Reverse，不用负的 TimeScale。</summary>
    public static class SpineUnityClip
    {
        public static void Play(
            SkeletonAnimation animation,
            string animationName,
            int trackIndex,
            float speed,
            bool loop,
            bool pingPong,
            bool holdFirst)
        {
            var entry = Restart(animation, animationName, trackIndex, loop && !pingPong);
            if (entry == null) return;

            var rate = SpineClipPlayback.SpeedOf(speed);
            entry.Reverse = false;
            entry.TimeScale = rate;
            animation.timeScale = 1f;
            if (loop && pingPong)
                entry.Complete += PingPong;
            else if (!loop && holdFirst)
                entry.Complete += HoldFirst;

            Apply(animation);
        }

        public static void Show(
            SkeletonAnimation animation,
            string animationName,
            int trackIndex,
            float trackTime,
            float timeScale,
            bool reverse,
            bool loop)
        {
            var entry = Begin(animation, animationName, trackIndex, loop);
            if (entry == null) return;

            entry.Loop = loop;
            entry.Reverse = reverse;
            entry.TrackTime = trackTime < 0f ? 0f : trackTime;
            entry.AnimationLast = entry.TrackTime;
            entry.TimeScale = timeScale;
            animation.timeScale = 1f;
            Apply(animation);
        }

        static TrackEntry Restart(SkeletonAnimation animation, string animationName, int trackIndex, bool loop)
        {
            if (animation == null || string.IsNullOrEmpty(animationName)) return null;

            var state = animation.AnimationState;
            if (state == null || animation.Skeleton == null) return null;

            try
            {
                return state.SetAnimation(trackIndex, animationName, loop);
            }
            catch (System.ArgumentException)
            {
                return null;
            }
        }

        static TrackEntry Begin(SkeletonAnimation animation, string animationName, int trackIndex, bool loop)
        {
            if (animation == null || string.IsNullOrEmpty(animationName)) return null;

            var state = animation.AnimationState;
            if (state == null || animation.Skeleton == null) return null;

            var current = state.GetTrack(trackIndex);
            if (current != null
                && current.Animation != null
                && current.Animation.Name == animationName)
                return current;

            try
            {
                return state.SetAnimation(trackIndex, animationName, loop);
            }
            catch (System.ArgumentException)
            {
                return null;
            }
        }

        static void Apply(SkeletonAnimation animation)
        {
            var state = animation.AnimationState;
            var skeleton = animation.Skeleton;
            if (state == null || skeleton == null) return;

            state.Update(0f);
            state.Apply(skeleton);
            skeleton.UpdateWorldTransform(Physics.Pose);
        }

        static void HoldFirst(TrackEntry entry)
        {
            entry.TrackTime = 0f;
            entry.AnimationLast = 0f;
            entry.TimeScale = 0f;
        }

        static void PingPong(TrackEntry entry)
        {
            entry.Reverse = !entry.Reverse;
            entry.TrackTime = 0f;
            entry.AnimationLast = 0f;
        }
    }
}
