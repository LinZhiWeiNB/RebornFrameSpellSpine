using System;

namespace RebornFrame.Spell.Spine
{
    /// <summary>一帧该怎么摆。Time 是动画里的绝对秒。整段来回时 Reverse 为真，Time 才是反向用的轨道时间。</summary>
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
            bool play,
            float windowStart = 0f,
            float windowEnd = 0f)
        {
            var rate = SpeedOf(speed);
            var elapsed = Math.Max(0f, time) * rate;
            var moving = play ? rate : 0f;
            var trimmed = windowEnd > windowStart + 0.0001f;
            var origin = trimmed ? Math.Max(0f, windowStart) : 0f;
            var limit = trimmed ? windowEnd : origin + Math.Max(0f, duration);
            if (duration > 0.0001f && limit > duration) limit = duration;
            if (origin > limit) origin = limit;
            var span = limit - origin;
            if (span <= 0.0001f)
                return new SpineClipSample(origin, moving, loop, false);

            if (!loop)
            {
                if (elapsed >= span)
                    return new SpineClipSample(holdFirst ? origin : limit, 0f, false, false);

                return new SpineClipSample(origin + elapsed, moving, false, false);
            }

            if (!pingPong)
                return new SpineClipSample(origin + (elapsed % span), moving, !trimmed, false);

            var round = span * 2f;
            var phase = elapsed % round;
            if (phase <= span)
                return new SpineClipSample(origin + phase, moving, false, false);

            if (!trimmed)
            {
                var shown = round - phase;
                return new SpineClipSample(span - shown, moving, false, true);
            }

            return new SpineClipSample(origin + (round - phase), moving, false, false);
        }
    }
}
