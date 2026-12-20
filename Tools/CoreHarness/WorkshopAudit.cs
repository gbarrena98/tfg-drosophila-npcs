using System;
using System.Collections.Generic;
using System.IO;
using NpcLab.Core;
using NpcLab.Runtime;

// Optional post-study diagnostics. No changes to TrialEngine, the matrix or the archived reports.
internal static class WorkshopAudit
{
    public static void Run(string root)
    {
        var folder=Path.Combine(root,"Validation","Executed","Workshop");
        Directory.CreateDirectory(folder);
        using (var w=new StreamWriter(Path.Combine(folder,"workshop.csv")))
        {
            void Log(string value)
            {
                w.WriteLine(value);
                Console.WriteLine("WORKSHOP-CSV "+value);
            }
            Log("id,controller,mode,state,elapsed_s,route_m,contacts,attempts,first_s,second_s,x_m,z_m,heading_deg,route_before_m,route_after_m");
            void RunOne(TrialDefinition source)
            {
                var d=source.Copy();
                d.datasetRole="free-workshop";
                foreach (var kind in new[]{ControllerKind.Proportional,ControllerKind.Pfl3})
                foreach(bool rescue in new[]{false,true})
                {
                    var e=new TrialEngine(d,kind,false,recoverStalls:rescue);
                    var attempts=new List<double>();
                    double before=0, angle=0;
                    e.Start();
                    while(!e.Finished)
                    {
                        double length=e.RouteLength, heading=e.Heading, elapsed=e.Elapsed;
                        e.Step();
                        if(rescue && attempts.Count<e.Recovery.Attempts)
                        {
                            if(attempts.Count==0) { before=length; angle=heading; }
                            attempts.Add(elapsed);
                        }
                    }
                    string N(double value)=>Angles.Number(Math.Round(value,7));
                    bool hit=attempts.Count!=0;
                    Log(string.Join(",",new[]{
                        source.configurationId,kind.ToString(),rescue?"recovery":"local",e.State.ToString(),
                        N(e.Elapsed),N(e.RouteLength),N(e.Collisions),N(attempts.Count),
                        hit?N(attempts[0]):"",attempts.Count>1?N(attempts[1]):"",
                        hit?N(e.Recovery.Origin.x):"",hit?N(e.Recovery.Origin.z):"",hit?N(angle):"",
                        hit?N(before):"",hit?N(e.RouteLength-before):""
                    }));
                }
            }
            RunOne(ArenaCourses.BlindAlley());
            foreach(var source in Study.Load(Path.Combine(root,"Validation","PEC4","cases.csv")))
                if(source.scenario==(int)ScenarioKind.Obstacles) RunOne(source);
        }
    }
}
