using System;
using System.Collections.Generic;

namespace NpcLab.Core
{
    // One instance per NPC, opt-in for the obstacle workshop only.
    public sealed class WorkshopRecovery
    {
        public const double StallSeconds = 1.5, Movement = .10;
        public const int MaxPlans = 3;
        public int Attempts { get; private set; }
        public double? FirstAttempt { get; private set; }
        public Vec2 Origin { get; private set; }
        public bool Failed { get; private set; }
        public bool Braking { get; private set; }
        public bool Following => path != null && !Failed;
        public int PlansFound { get; private set; }
        public IList<Vec2> Path => path;
        public int TargetIndex { get; private set; }
        readonly TrialDefinition arena;
        List<Vec2> path;
        Vec2 anchor;
        double since;

        public WorkshopRecovery(TrialDefinition d)
        {
            if (d.scenario != (int)ScenarioKind.Obstacles || d.datasetRole != "free-workshop")
                throw new ArgumentException("La recuperación solo se admite en el taller de obstáculos.");
            arena=d;
            anchor=d.start;
        }

        void Reset(Vec2 p,double t) { anchor=p; since=t; }

        public double Reference(Vec2 p, double heading, double local, double t, List<TrialEvent> events)
        {
            // A deliberate in-place turn is not a new incident.
            if (Braking || Vec2.Distance(p,anchor)>=Movement) Reset(p,t);
            if (!Failed && t-since+1e-9>=StallSeconds)
            {
                if (Attempts>=MaxPlans)
                {
                    Failed=true;
                    events.Add(new TrialEvent(t,"recovery_limit"));
                }
                else
                {
                    Attempts++;
                    if (!FirstAttempt.HasValue) { FirstAttempt=t; Origin=p; }
                    events.Add(new TrialEvent(t,"recovery_requested"));
                    path=WorkshopRoute.Plan(arena,p,.15) ?? WorkshopRoute.Plan(arena,p,.015);
                    TargetIndex=0;
                    Failed=path==null;
                    if (!Failed) PlansFound++;
                    events.Add(new TrialEvent(t,Failed?"recovery_no_path":"recovery_path_found"));
                    Reset(p,t);
                }
            }
            if (Failed) { Braking=true; return heading; }
            if (path==null) return local;
            while (TargetIndex<path.Count-1 && Vec2.Distance(p,path[TargetIndex])<=.07)
                TargetIndex++;
            double error=Angles.Wrap(Angles.Heading(path[TargetIndex]-p)-heading);
            // Keep a turning cue even when the exit lies exactly behind the NPC.
            // The original controller still computes every angular velocity.
            Braking=Math.Abs(error)>10;
            return Angles.Wrap(heading+Angles.Clamp(error,-120,120));
        }
    }

    // A* over a bounded 8-neighbour mesh. The whole disc must fit along every edge,
    // not just at the endpoints. The first segment can leave an existing contact.
    static class WorkshopRoute
    {
        struct Bounds
        {
            public double x1,x2,z1,z2;
            public Bounds(CircleObstacle o,double pad)
            {
                double r=o.radius+pad+1e-8;
                x1=o.center.x-r; x2=o.center.x+r;
                z1=o.center.z-r; z2=o.center.z+r;
                if (o.shape==ObstacleShape.Disc) return;
                for(int i=0;i<o.vertices.Length;i++)
                {
                    Vec2 v=ObstacleGeometry.WorldVertex(o,i);
                    x1=Math.Min(x1,v.x-r); x2=Math.Max(x2,v.x+r);
                    z1=Math.Min(z1,v.z-r); z2=Math.Max(z2,v.z+r);
                }
            }
            public bool Outside(Vec2 p,Vec2 q) =>
                (p.x<x1 && q.x<x1) || (p.x>x2 && q.x>x2) ||
                (p.z<z1 && q.z<z1) || (p.z>z2 && q.z>z2);
        }

        public static List<Vec2> Plan(TrialDefinition d,Vec2 start,double extra)
        {
            double radius=d.settings.agentRadius, pad=radius+extra;
            double limit=d.settings.arenaSize/2-radius;
            double cell=Math.Max(.25,d.settings.arenaSize/80.0);
            int m=(int)Math.Floor(limit/cell), side=2*m+1, total=side*side;
            var bounds=new Bounds[d.obstacles.Length];
            for(int i=0;i<bounds.Length;i++) bounds[i]=new Bounds(d.obstacles[i],pad);
            bool Clear(Vec2 p,Vec2 q,double margin)
            {
                if (Math.Abs(q.x)>limit || Math.Abs(q.z)>limit) return false;
                for(int i=0;i<bounds.Length;i++)
                    if (!bounds[i].Outside(p,q) &&
                        ObstacleGeometry.Sweep(d.obstacles[i],p,q,margin,out _)) return false;
                return true;
            }
            Vec2 Point(int id) => new Vec2((id%side-m)*cell,(id/side-m)*cell);
            var valid=new byte[total];
            bool Free(int id)
            {
                if(valid[id]!=0) return valid[id]==1;
                Vec2 p=Point(id);
                for(int i=0;i<bounds.Length;i++)
                    if(!bounds[i].Outside(p,p) && ObstacleGeometry.Distance(d.obstacles[i],p)<pad)
                    { valid[id]=2; return false; }
                valid[id]=1;
                return true;
            }
            var g=new double[total];
            var rank=new double[total];
            var closed=new bool[total];
            var parent=new int[total];
            for(int i=0;i<total;i++) g[i]=double.PositiveInfinity;
            var open=new SortedSet<int>(Comparer<int>.Create((a,b)=>{
                int cmp=rank[a].CompareTo(rank[b]);
                return cmp!=0 ? cmp : a.CompareTo(b);
            }));
            void Relax(int id,int prev,double cost)
            {
                if (cost>=g[id]-1e-10) return;
                if (!double.IsInfinity(g[id])) open.Remove(id);
                parent[id]=prev;
                g[id]=cost;
                rank[id]=cost+Vec2.Distance(Point(id),d.goal);
                open.Add(id);
            }

            // Connect the continuous position to nearby free cells without snapping.
            int x0=(int)Math.Round(start.x/cell)+m, z0=(int)Math.Round(start.z/cell)+m;
            for(int z=Math.Max(0,z0-3);z<=Math.Min(side-1,z0+3);z++)
            for(int x=Math.Max(0,x0-3);x<=Math.Min(side-1,x0+3);x++)
            {
                int id=z*side+x;
                Vec2 v=Point(id);
                if(Free(id) && Clear(start,v,radius))
                    Relax(id,-1,Vec2.Distance(start,v));
            }
            while(open.Count>0)
            {
                int id=open.Min;
                open.Remove(id);
                closed[id]=true;
                Vec2 v=Point(id);
                if(Vec2.Distance(v,d.goal)<=d.settings.arrivalRadius*.8 || Clear(v,d.goal,pad))
                {
                    var raw=new List<Vec2>();
                    if(Vec2.Distance(v,d.goal)>d.settings.arrivalRadius*.8) raw.Add(d.goal);
                    for(int k=id;k>=0;k=parent[k]) raw.Add(Point(k));
                    raw.Reverse();
                    // Keep the escape from the contact separate, then remove grid stair-steps.
                    var route=new List<Vec2>{raw[0]};
                    for(int i=0;i<raw.Count-1;)
                    {
                        int next=raw.Count-1;
                        while(next>i+1 && !Clear(raw[i],raw[next],pad)) next--;
                        route.Add(raw[next]); i=next;
                    }
                    return route;
                }
                int x=id%side, z=id/side;
                for(int dz=-1;dz<=1;dz++) for(int dx=-1;dx<=1;dx++)
                {
                    if(dx==0 && dz==0) continue;
                    if(x+dx<0 || z+dz<0 || x+dx>=side || z+dz>=side) continue;
                    int n=id+dz*side+dx;
                    if(closed[n] || !Free(n)) continue;
                    Vec2 q=Point(n);
                    double cost=g[id]+Vec2.Distance(v,q);
                    if(cost<g[n]-1e-10 && Clear(v,q,pad)) Relax(n,id,cost);
                }
            }
            return null;
        }
    }
}
