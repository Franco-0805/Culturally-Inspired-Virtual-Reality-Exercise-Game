using System;
using System.Collections.Generic;
using System.Linq;

namespace FYP2.Dragon
{
    public enum PracticeTimingAdvice { NeedMore, Steady, Early, Late, Variable }

    // Quantifies input timing without changing the race's rhythm judgement.
    public sealed class DragonPracticeTiming
    {
        public const int MinimumSamples = 8;
        public const int SampleLimit = 64;
        public const double BiasLimit = 0.08;
        public const double SpreadLimit = 0.10;

        readonly Dictionary<int, double> offsets = new Dictionary<int, double>();

        public void Reset() => offsets.Clear();

        public bool Record(int beatIndex, double offsetSeconds)
        {
            if (beatIndex < 0 || offsets.Count >= SampleLimit || offsets.ContainsKey(beatIndex) ||
                double.IsNaN(offsetSeconds) || double.IsInfinity(offsetSeconds))
                return false;

            offsets.Add(beatIndex, offsetSeconds);
            return true;
        }

        public (int count, double centre, double spread, PracticeTimingAdvice advice) Summarize(double period)
        {
            int count = offsets.Count;
            if (count < MinimumSamples)
                return (count, 0, 0, PracticeTimingAdvice.NeedMore);

            double centre = Median(offsets.Values);
            double spread = Median(offsets.Values.Select(offset => Math.Abs(offset - centre)));
            var advice = PracticeTimingAdvice.Steady;
            if (spread > period * SpreadLimit)
                advice = PracticeTimingAdvice.Variable;
            else if (centre < -period * BiasLimit)
                advice = PracticeTimingAdvice.Early;
            else if (centre > period * BiasLimit)
                advice = PracticeTimingAdvice.Late;

            return (count, centre, spread, advice);
        }

        static double Median(IEnumerable<double> sequence)
        {
            var sorted = sequence.OrderBy(value => value).ToArray();
            int middle = sorted.Length / 2;
            return sorted.Length % 2 == 0 ? (sorted[middle - 1] + sorted[middle]) / 2 : sorted[middle];
        }
    }
}
