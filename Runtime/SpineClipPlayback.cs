using System;

namespace RebornFrame.Spell.Spine
{
    /// <summary>一帧该怎么摆。Time 是轨道时间，Reverse 为真时显示的是动画末尾减去这个时间。</summary>
    public readonly struct SpineClipSample
    {
        public readonly float Time;
        public readonly float TimeScale;
        public readonly bool Loop;
        public readonly bool Reverse;

        public SpineClipSample(float time, float timeScale, bool loop, bool reverse)
        {
            Time = time;
            TimeScale = timeScale;
            Loop = loop;
            Reverse = reverse;
        }
    }

    /// <summary>
    ///     把片段上的秒数换成 Spine 轨道姿态。速度为 0 时按 1 倍。
    ///     传入的 time 是片段时间轴上的秒，已经按速度缩短过，这里再乘回速度。
    /// </summary>
    public static class SpineClipPlayback
    {
        public static float SpeedOf(float speed)
        {
            return speed > 0.0001f ? speed : 1f;
        }

        public static SpineClipSample Sample(
            float duration,
            float time,
            float speed,
            bool loop,
            bool pingPong,
            bool holdFirst,
            bool play)
        {
            var rate = SpeedOf(speed);
            var elapsed = Math.Max(0f, time) * rate;
            var moving = play ? rate : 0f;
            if (duration <= 0.0001f)
                return new SpineClipSample(0f, moving, loop, false);

            if (!loop)
            {
                if (elapsed >= duration)
                    return new SpineClipSample(holdFirst ? 0f : duration, 0f, false, false);

                return new SpineClipSample(elapsed, moving, false, false);
            }

            if (!pingPong)
                return new SpineClipSample(elapsed % duration, moving, true, false);

            var span = duration * 2f;
            var pos = elapsed % span;
            if (pos <= duration)
                return new SpineClipSample(pos, moving, false, false);

            var shown = span - pos;
            return new SpineClipSample(duration - shown, moving, false, true);
        }
    }
}
