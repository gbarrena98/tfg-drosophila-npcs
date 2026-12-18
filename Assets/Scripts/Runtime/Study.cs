// Same implementation for .NET verification and the headless Unity Player.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using NpcLab.Core;

namespace NpcLab.Runtime
{
    public static class Study
    {
        const string Expected = "096ab4237ec7d7774c0fb795195ae90ab56aac820238514749e728ca395b5099";
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static readonly Encoding Utf8 = new UTF8Encoding(false);
        static double D(string v) => double.Parse(v, NumberStyles.Float, Inv);
        static string N(double v) => Angles.Number(v);
        static void Check(bool ok, string message) { if (!ok) throw new InvalidDataException(message); }

        internal static TrialDefinition[] Load(string file)
        {
            string csv = File.ReadAllText(file).Replace("\r\n","\n");
            using (var sha = SHA256.Create())
                Check(BitConverter.ToString(sha.ComputeHash(Utf8.GetBytes(csv))).Replace("-","").ToLowerInvariant()
                      == Expected, "Not the frozen PEC4 matrix.");
            string[] lines = csv.TrimEnd('\n').Split('\n');
            Check(lines.Length == 91, "Study size");
            var cases = new TrialDefinition[90];
            for (int i=0; i<90; i++)
            {
                string[] c = lines[i+1].Split(',');
                var obs = new List<CircleObstacle>();
                if (c[14].Length>0) foreach (string piece in c[14].Split('|'))
                {
                    string[] p = piece.Split(':');
                    Vec2 center = new Vec2(D(p[0]),D(p[1]));
                    obs.Add(p.Length == 3 ? new CircleObstacle(obs.Count,center,D(p[2])) :
                        CircleObstacle.Rectangle(obs.Count,center,D(p[2]),D(p[3]),0));
                }
                var d = new TrialDefinition
                {
                    configurationId=c[0], seed=uint.Parse(c[1],Inv), scenario=int.Parse(c[2],Inv),
                    index=i%30, datasetRole="pec4-reserved", start=new Vec2(D(c[6]),D(c[7])),
                    goal=new Vec2(D(c[8]),D(c[9])), secondGoal=new Vec2(D(c[10]),D(c[11])),
                    initialHeading=D(c[12]), goalChangeSeconds=D(c[13]),obstacles=obs.ToArray()
                };
                d.Validate();
                Check(d.scenario==i/30 && d.settings.dt==.02 && d.settings.maxSeconds==60 &&
                    d.settings.tau==.1 && d.settings.reorientDwell==.5 && d.settings.reorientDegrees==15,
                    "Unexpected settings");
                cases[i]=d;
            }
            return cases;
        }

        static TrialEngine[] Execute(TrialDefinition d, bool reverse)
        {
            var p=new TrialEngine(d,ControllerKind.Proportional,false);
            var f=new TrialEngine(d,ControllerKind.Pfl3,false);
            var both = reverse ? new [] { f,p } : new [] { p,f };
            foreach(var e in both) e.Start();
            for(int i=0; !TrialEngine.StepTogether(both); i++) Check(i<3000, "Non-terminating pair");
            return new [] {p,f};
        }

        static void SameSample(TrialSample a, TrialSample b, string id)
        {
            Check(a.time==b.time && a.x==b.x && a.z==b.z && a.heading==b.heading &&
                a.reference==b.reference && a.omega==b.omega && a.speed==b.speed &&
                a.leftActivity==b.leftActivity && a.rightActivity==b.rightActivity, "Different trajectory "+id);
        }

        static TrialEngine WithoutFilter(TrialDefinition original, TrialEngine baseline)
        {
            var d=original.Copy();
            d.datasetRole="pec4-filter-control";
            var e=new TrialEngine(d,ControllerKind.Pfl3,false,true);
            e.Start();
            while(!e.Finished) e.Step();
            for(int i=0;i<500;i++) SameSample(baseline.Samples[i],e.Samples[i],d.configurationId);
            var a=baseline.Samples[500]; var b=e.Samples[500];
            Check(a.time==10 && b.time==10 && a.afterSwitch && b.afterSwitch &&
                  a.x==b.x && a.z==b.z && a.heading==b.heading && a.reference==b.reference,
                  "State mismatch at filter switch "+d.configurationId);
            return e;
        }

        public static void Run(string file, string folder, string environment, bool player)
        {
            var matrix=Load(file);
            if (Directory.Exists(folder) || File.Exists(folder)) throw new IOException("Use a new results folder.");
            Directory.CreateDirectory(folder);
            File.Copy(file,Path.Combine(folder,"cases.csv"));
            File.WriteAllText(Path.Combine(folder,"environment.json"),
                "{\"core\":"+JsonText.Quote(TrialEngine.CoreVersion)+",\"environment\":"+JsonText.Quote(environment)
                +",\"player\":"+(player?"true":"false")+",\"utc\":"+JsonText.Quote(DateTime.UtcNow.ToString("o",Inv))
                +",\"matrix_sha256_lf\":"+JsonText.Quote(Expected)+",\"clock_hz\":"+Stopwatch.Frequency.ToString(Inv)
                +",\"high_resolution\":"+(Stopwatch.IsHighResolution?"true":"false")+"}\n",Utf8);
            using(var output=new StreamWriter(Path.Combine(folder,"primary.csv"),false,Utf8))
            using(var control=new StreamWriter(Path.Combine(folder,"filter.csv"),false,Utf8))
            using(var end=new StreamWriter(Path.Combine(folder,"endpoints.csv"),false,Utf8))
            {
                output.WriteLine(TrialExport.SummaryHeader);
                control.WriteLine(TrialExport.SummaryHeader);
                end.WriteLine("id,controller,x,z,heading_deg,distance_to_last_goal_m");
                foreach(var d in matrix)
                {
                    var pair=Execute(d,d.index%2!=0);
                    var replay=Execute(d,d.index%2==0);
                    for(int k=0;k<2;k++)
                    {
                        var a=pair[k]; var b=replay[k];
                        string summary=TrialExport.Summary(a);
                        Check(summary==TrialExport.Summary(b) && a.Position.x==b.Position.x &&
                            a.Position.z==b.Position.z && a.Heading==b.Heading,"Order effect "+d.configurationId);
                        for(int n=0;n<a.Samples.Count;n++) SameSample(a.Samples[n],b.Samples[n],d.configurationId);
                        output.WriteLine(summary);
                        end.WriteLine(string.Join(",",d.configurationId,a.Kind.ToString(),N(a.Position.x),
                            N(a.Position.z),N(a.Heading),N(Vec2.Distance(a.Position,a.Goal))));
                    }
                    TrialExport.Write(Path.Combine(folder,"primary",d.configurationId),pair,environment);
                    if(d.scenario==2)
                    {
                        var e=WithoutFilter(d,pair[1]);
                        control.WriteLine(TrialExport.Summary(e));
                        TrialExport.Write(Path.Combine(folder,"filter",d.configurationId),new[]{e},environment);
                    }
                }
            }
            if (player) Benchmark(folder);
            File.WriteAllText(Path.Combine(folder,"complete.txt"),
                "90 pairs, 180 primary trials, 180 reverse-order checks, 30 separate filter controls.\n",Utf8);
        }

        // Inputs and controllers are prepared outside the measured region.
        static void Benchmark(string folder)
        {
            const int Count=10240, Samples=1024, Rounds=60;
            var h=new double[Count]; var g=new double[Count];
            for(int i=0;i<Count;i++)
            {
                h[i]=((i*37)%360)-180;
                g[i]=Angles.Wrap(h[i]+((i*19)%361)-180);
            }
            var settings=new SimSettings();
            var batches=new StringBuilder("round,order,controller,calls,ticks,checksum\n");
            var ticks=new long[Rounds,2,Samples];
            var kinds=new[]{ControllerKind.Proportional,ControllerKind.Pfl3};
            double sum=0;
            foreach(var k in kinds)
            {
                var warm=ControllerFactory.Create(k,settings);
                for(int i=0;i<Count;i++) sum+=warm.Step(h[i],g[i],settings.dt);
            }
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            for(int r=0;r<Rounds;r++) for(int j=0;j<2;j++)
            {
                int k=(r+j)%2;
                IHeadingController c=ControllerFactory.Create(kinds[k],settings);
                double checksum=0, dt=settings.dt;
                long t=Stopwatch.GetTimestamp();
                for(int i=0;i<Count;i++) checksum+=c.Step(h[i],g[i],dt);
                long cost=Stopwatch.GetTimestamp()-t;
                Check(cost>0 && Angles.Finite(checksum),"Batch timer");
                batches.AppendLine(string.Join(",",r.ToString(Inv),j.ToString(Inv),kinds[k].ToString(),
                    Count.ToString(Inv),cost.ToString(Inv),N(checksum)));
            }
            // Timestamp pairs around each call are kept apart from the primary batch data.
            for(int r=0;r<Rounds;r++) for(int j=0;j<2;j++)
            {
                int k=(r+j)%2;
                IHeadingController c=ControllerFactory.Create(kinds[k],settings);
                double dt=settings.dt;
                for(int i=0;i<Samples;i++)
                {
                    double a=h[i],b=g[i];
                    long t=Stopwatch.GetTimestamp();
                    double value=c.Step(a,b,dt);
                    long elapsed=Stopwatch.GetTimestamp()-t;
                    ticks[r,k,i]=elapsed;
                    sum+=value;
                }
            }
            GC.KeepAlive(sum);
            File.WriteAllText(Path.Combine(folder,"batches.csv"),batches.ToString(),Utf8);
            using (var w=new StreamWriter(Path.Combine(folder,"calls.csv"),false,Utf8))
            {
                w.WriteLine("round,index,Proportional,Pfl3");
                for(int r=0;r<Rounds;r++) for(int i=0;i<Samples;i++)
                    w.WriteLine(string.Join(",",r.ToString(Inv),i.ToString(Inv),ticks[r,0,i].ToString(Inv),ticks[r,1,i].ToString(Inv)));
            }
        }
    }
}
