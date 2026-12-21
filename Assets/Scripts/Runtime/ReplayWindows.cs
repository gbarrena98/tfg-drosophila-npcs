using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NpcLab.Core;

namespace NpcLab.Runtime
{
    // The same read-only query drives the panel and its CSV. The clock stops
    // when each NPC finishes. No samples are extrapolated beyond that point.
    internal static class ReplayWindows
    {
        internal static readonly int[] Bands = { 5, 15, 30 };
        // The study uses a fixed 0.50 s window (25 steps of 20 ms).
        const double DwellSeconds = 0.5;

        internal static double? Latency(TrialEngine e, double? confirmed)
        {
            // Same accepted interval as on the right, relative to the actual change of goal.
            return confirmed - DwellSeconds - e.ActivationSeconds(1);
        }

        internal static double? Confirmed(TrialEngine e, int degrees)
        {
            int consecutive = 0;
            foreach (TrialSample s in e.Samples)
            {
                if (!s.afterSwitch || Math.Abs(s.error) >= degrees) consecutive = 0;
                else if (++consecutive == 25) return s.time + s.dt;
            }
            return null;
        }
        static string N(double? value) => value.HasValue ? Angles.Number(Math.Round(value.Value, 9)) : "";

        // If one NPC is stopped after the other finishes, retain the first arrival.
        internal static double? FirstFinish(IList<TrialEngine> engines)
        {
            double? a = engines[0].ArrivalSeconds, b = engines[1].ArrivalSeconds;
            if (!a.HasValue || !b.HasValue) return a ?? b;
            return Math.Min(a.Value,b.Value);
        }

        internal static void Export(string folder, List<TrialEngine> engines)
        {
            if (engines.Count != 2) throw new InvalidDataException("Expected two replays");
            double? first = FirstFinish(engines);
            using (var w = new StreamWriter(Path.Combine(folder,"alignment.csv"),false,new UTF8Encoding(false)))
            {
                w.WriteLine("id,controller,state,band_deg,dwell_s,window_start_s,confirmed_s,arrival_s,first_arrival_s,margin_own_s,margin_first_s");
                foreach (var e in engines)
                    foreach (int band in Bands)
                    {
                        double? hit = Confirmed(e,band);
                        w.WriteLine(string.Join(",", e.Definition.configurationId, e.Kind.ToString(), e.State.ToString(),
                            band.ToString(), "0.5", N(hit-DwellSeconds), N(hit), N(e.ArrivalSeconds), N(first),
                            N(e.ArrivalSeconds-hit), N(first-hit)));
                    }
            }
        }
    }

}
