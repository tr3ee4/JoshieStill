using System;
using System.Diagnostics;
using System.Windows.Forms;

namespace JoshieStill
{
    internal sealed class Motion : IDisposable
    {
        private readonly Timer timer = new Timer { Interval = 15 };
        private readonly Stopwatch time = new Stopwatch();
        private Func<double, bool> update;

        internal Motion() { timer.Tick += Tick; }
        private void Tick(object sender, EventArgs args)
        {
            if (update == null || !update(time.Elapsed.TotalMilliseconds)) Stop();
        }

        internal void Run(Func<double, bool> frame)
        {
            Stop();
            update = frame;
            time.Restart();
            timer.Start();
        }

        internal void Tween(double duration, Action<float> update, Action end = null)
        {
            if (!Theme.Animate)
            {
                Stop();
                update(1F);
                if (end != null) end();
                return;
            }
            update(0F);
            Run(ms => {
                float t = Ratio(ms, duration);
                update(t);
                if (t < 1F) return true;
                if (end != null) end();
                return false;
            });
        }

        internal void Stop() { timer.Stop(); time.Stop(); update = null; }
        public void Dispose() { Stop(); timer.Dispose(); }

        internal static float Ratio(double time, double duration) { return (float)Math.Max(0, Math.Min(1, time / duration)); }
        internal static float EaseOutCubic(float t) { return 1F - (1F - t) * (1F - t) * (1F - t); }
        internal static float EaseOutBack(float t, float tension = 1.25F)
        {
            float u = t - 1F;
            return 1F + (tension + 1F) * u * u * u + tension * u * u;
        }
        internal static float DampedShake(float t) { return (float)(Math.Sin(t * Math.PI * 7) * (1 - t) * (1 - t)); }
        internal static float PulseSine(double ms) { return (float)(.5 + .5 * Math.Sin(ms * Math.PI * 2 / 1200)); }
    }
}
