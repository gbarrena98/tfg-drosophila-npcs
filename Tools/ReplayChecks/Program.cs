using System;
using System.Collections.Generic;
using System.Linq;
using NpcLab.Core;
using NpcLab.Runtime;

static class Program
{
    static void Require(bool ok,string reason)
    {
        if (!ok) throw new InvalidOperationException(reason);
    }

    static List<TrialEngine> Start(TrialDefinition source)
    {
        var d=source.Copy();
        d.datasetRole="pec4-replay";
        var pair=new List<TrialEngine>{
            new TrialEngine(d,ControllerKind.Proportional,false),
            new TrialEngine(d,ControllerKind.Pfl3,false)};
        foreach(var e in pair) e.Start();
        return pair;
    }

    public static void Main(string[] args)
    {
        var cases=Study.Load(args[0]);
        int count=0, stops=0;
        foreach(var d in cases)
        {
            var pair=Start(d);
            Require(!ReplayWindows.FirstFinish(pair).HasValue,d.configurationId+" fictitious arrival");
            while(!TrialEngine.StepTogether(pair)) { }
            var arrived=pair.Where(e=>e.ArrivalSeconds.HasValue).ToList();
            double? expected = arrived.Count==0 ? (double?)null : arrived.Min(e=>e.Elapsed);
            Require(ReplayWindows.FirstFinish(pair)==expected,d.configurationId+" first arrival");
            if (d.scenario!=2) continue;
            foreach (var e in pair)
            foreach (var band in ReplayWindows.Bands)
            {
                double? hit=ReplayWindows.Confirmed(e,band);
                double? check=null;
                for(int i=500; i+25<=e.Samples.Count; ++i)
                {
                    bool valid=true;
                    for(int j=i; j<i+25; ++j)
                        if (Math.Abs(e.Samples[j].error)>=band) { valid=false; break; }
                    if (valid) { check=(i+25)*.02; break; }
                }
                Require(check.HasValue==hit.HasValue && (!hit.HasValue || Math.Abs(hit.Value-check.Value)<1e-8),d.configurationId+" dwell");
                if (band==15)
                    Require(e.ReorientationSeconds.HasValue && hit.HasValue &&
                        Math.Abs(hit.Value-10.5-e.ReorientationSeconds.Value)<1e-8,d.configurationId+" primary measure");
                count++;
            }
            if (pair[0].Elapsed==pair[1].Elapsed) continue;
            var stopped=Start(d);
            while(!stopped.Any(e=>e.Finished)) TrialEngine.StepTogether(stopped);
            foreach(var e in stopped) e.Abort();
            Require(stopped.Count(e=>e.State==TrialState.Aborted)==1 &&
                ReplayWindows.FirstFinish(stopped)==expected,d.configurationId+" interrupted after first arrival");
            stops++;
        }
        Require(count==180 && stops==24,"Unexpected coverage");
        Console.WriteLine($"PASS: {cases.Length} case clocks, {count} alignment checks and {stops} interrupted finishes.");
    }
}
