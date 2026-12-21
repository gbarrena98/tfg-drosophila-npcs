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


    static TrialEngine WorkshopRun(TrialDefinition d,ControllerKind kind,bool assist)
    {
        var e=new TrialEngine(d,kind,false,recoverStalls:assist);
        e.Start();
        while(!e.Finished) e.Step();
        var s=d.settings;
        double limit=s.arenaSize/2-s.agentRadius;
        Vec2 prev=d.start;
        foreach(var sample in e.Samples)
        {
            Vec2 p=new Vec2(sample.x,sample.z);
            Require(Math.Abs(p.x)<=limit+1e-8 && Math.Abs(p.z)<=limit+1e-8,"Wall crossing");
            Require(Vec2.Distance(prev,p)<=s.maxSpeed*s.dt+1e-8,"Discontinuous motion");
            Require(Math.Abs(sample.omega)<=s.maxTurn+1e-8,"Turn rate");
            Require(d.obstacles.All(o=>ObstacleGeometry.Distance(o,p)>=s.agentRadius-1e-6),"Obstacle crossing");
            prev=p;
        }
        return e;
    }

    static void CheckWorkshop(TrialDefinition[] cases)
    {
        var alley=ArenaCourses.BlindAlley();
        var empty=ArenaCourses.EmptyWorkshop();
        var sealedArena=ArenaCourses.EmptyWorkshop();
        sealedArena.obstacles=new[]{CircleObstacle.Rectangle(0,new Vec2(0,0),20,1,0)};
        foreach(var kind in new[]{ControllerKind.Proportional,ControllerKind.Pfl3})
        {
            var a=WorkshopRun(alley,kind,false);
            var b=WorkshopRun(alley,kind,true);
            var r=b.Recovery;
            Console.WriteLine($"ALLEY {kind} local={a.State} {a.RouteLength:F4}m contacts={a.Collisions} assisted={b.State} {b.Elapsed:F2}s {b.RouteLength:F4}m contacts={b.Collisions} stall={r.FirstAttempt:F2} at {r.Origin.x:F3},{r.Origin.z:F3} plans={r.Attempts}");
            Require(a.State==TrialState.Timeout && b.State==TrialState.Success && r.FirstAttempt.HasValue,"Alley outcome");
            int prefix=(int)Math.Round(r.FirstAttempt.Value/alley.settings.dt);
            Require(prefix>75 && a.Samples.Take(prefix).Zip(b.Samples,(x,y)=>x.x==y.x&&x.z==y.z&&x.omega==y.omega).All(x=>x),"Motion before the trigger changed");
            var repeat=WorkshopRun(alley,kind,true);
            Require(repeat.Elapsed==b.Elapsed && repeat.RouteLength==b.RouteLength,"Non-deterministic recovery");
            var plain=WorkshopRun(empty,kind,true);
            Require(plain.Recovery.Attempts==0 && plain.State==TrialState.Success,"Unnecessary recovery");
            var trapped=WorkshopRun(sealedArena,kind,true);
            Console.WriteLine($"CLOSED {kind} attempts={trapped.Recovery.Attempts} failed={trapped.Recovery.Failed} state={trapped.State}");
            Require(trapped.State==TrialState.Timeout && trapped.Recovery.Failed && trapped.Recovery.Attempts==1,"Sealed wall");
        }
        bool blocked=false;
        try { new TrialEngine(cases[30],ControllerKind.Pfl3,false,recoverStalls:true); }
        catch(ArgumentException) { blocked=true; }
        Require(blocked,"Study must reject assisted navigation");
        int recovered=0, preserved=0, blockedBefore=0, interventions=0;
        foreach(var source in cases.Where(c=>c.scenario==1))
        {
            var copy=source.Copy();
            copy.datasetRole="free-workshop";
            foreach(var kind in new[]{ControllerKind.Proportional,ControllerKind.Pfl3})
            {
                var baseline=WorkshopRun(copy,kind,false);
                var guided=WorkshopRun(copy,kind,true);
                if(guided.Recovery.Attempts>0) interventions++;
                if(baseline.State==TrialState.Success)
                {
                    Require(guided.State==TrialState.Success && guided.Elapsed==baseline.Elapsed && guided.RouteLength==baseline.RouteLength,"Unnecessary intervention "+source.configurationId);
                    preserved++;
                }
                else
                {
                    blockedBefore++;
                    if(guided.State==TrialState.Success) recovered++;
                    Console.WriteLine($"COPY {source.configurationId} {kind} {guided.State} {guided.Elapsed:F2}s attempts={guided.Recovery.Attempts}");
                }
            }
        }
        Console.WriteLine($"WORKSHOP-ONLY recovered={recovered}/{blockedBefore} preserved={preserved} interventions={interventions}");
        Require(preserved==40 && blockedBefore==20 && recovered>0,"Workshop coverage");
    }

    public static void Main(string[] args)
    {
        var cases=Study.Load(args[0]);
        CheckWorkshop(cases);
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
                var latency=ReplayWindows.Latency(e,hit);
                Require(latency.HasValue==check.HasValue &&
                    (!latency.HasValue || Math.Abs(latency.Value-(check.Value-10.5))<1e-8),
                    d.configurationId+" latency "+e.Kind+" "+band);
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
