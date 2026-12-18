using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NpcLab.Core;
using UnityEngine;

namespace NpcLab.Runtime
{
    // The same read-only query drives the panel and its CSV. The clock stops
    // when each NPC finishes. No samples are extrapolated beyond that point.
    internal static class ReplayWindows
    {
        internal static readonly int[] Bands = { 5, 15, 30 };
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

        internal static void Export(string folder, List<TrialEngine> engines)
        {
            if (engines.Count != 2) throw new InvalidDataException("Expected two replays");
            double? first = engines[0].ArrivalSeconds.HasValue && engines[1].ArrivalSeconds.HasValue
                ? (double?)Math.Min(engines[0].Elapsed, engines[1].Elapsed) : null;
            using (var w = new StreamWriter(Path.Combine(folder,"alignment.csv"),false,new UTF8Encoding(false)))
            {
                w.WriteLine("id,controller,state,band_deg,dwell_s,window_start_s,confirmed_s,arrival_s,first_arrival_s,margin_own_s,margin_first_s");
                foreach (var e in engines)
                    foreach (int band in Bands)
                    {
                        double? hit = Confirmed(e,band);
                        w.WriteLine(string.Join(",", e.Definition.configurationId, e.Kind.ToString(), e.State.ToString(),
                            band.ToString(), "0.5", N(hit-.5), N(hit), N(e.ArrivalSeconds), N(first),
                            N(e.ArrivalSeconds-hit), N(first-hit)));
                    }
            }
        }
    }

    public sealed partial class LabUI
    {
        void DrawReplaySetup()
        {
            int index = app.ReplayIndex;
            Text("Casos del estudio",45,125,263,42,heading);
            Text("Elige una prueba. El rumbo y el mapa son los del estudio.",46,177,252,72);
            if (Button("A",45,262,79,42,index<30)) { app.ChooseCase(27); return; }
            if (Button("B",134,262,79,42,index>=30 && index<60)) { app.ChooseCase(57); return; }
            if (Button("C",223,262,79,42,index>=60)) { app.ChooseCase(73); return; }
            Text("Caso    "+(index%30+1)+" de 30",46,324,250,28,small);
            if (Button("−",45,357,52,46)) { app.ChooseCase(index/30*30+(index%30+29)%30); return; }
            Text(app.Selected.configurationId,125,362,125,42,heading);
            if (Button("+",250,357,52,46)) { app.ChooseCase(index/30*30+(index+1)%30); return; }

            Text("Accesos directos",46,429,252,29,small);
            if (Button("FA-27    Giro de 175°",45,463,257,37,index==27)) { app.ChooseCase(27); return; }
            if (Button("FB-27    Barrera en U",45,506,257,37,index==57)) { app.ChooseCase(57); return; }
            if (Button("FC-13    Meta a 105°",45,549,257,37,index==73)) { app.ChooseCase(73); return; }
            if (Button("FC-25    Meta a 170°",45,592,257,37,index==85)) { app.ChooseCase(85); return; }
            if (Button("Iniciar comparación",45,648,257,54,true)) { app.StartTrial(); return; }
            if (Button("Volver al menú",45,717,257,46)) { app.ChangeScreen(LabScreen.Title); return; }
            Text("Rumbo fijo    "+Degrees(app.GuideHeading),46,797,252,53,small);
        }

        void ReplayLabels(bool preparing)
        {
            Box(new Rect(1090,580,300,1),edge);
            Text(preparing ? "Controladores" : "Mostrar en la arena",1090,597,300,32,small);
            if (!preparing) DrawFilter(1090,631,303);
            Marker(new Vector2(1100,691),ControllerKind.Proportional);
            Text("Proporcional",1117,677,123,31,small);
            Marker(new Vector2(1261,691),ControllerKind.Pfl3);
            Text("PFL3",1277,677,101,31,small);
        }

        void Readout(int i, string value)
        {
            float y = 367+i*55;
            Marker(new Vector2(1100,y+13),app.Engines[i].Kind);
            Text(i==0?"Proporcional":"PFL3",1118,y,122,39,small);
            Text(value,1234,y-1,165,48,readout);
        }

        void DrawReplayPanel(bool preparing)
        {
            if (Scenario == ScenarioKind.MovingGoal)
            {
                Text("Precisión del giro",1090,122,309,46,heading);
                Text("La meta cambia a los 10 s. ¿Cuándo completa cada NPC medio segundo seguido por debajo del ángulo elegido?",1090,174,302,99);
                for (int i=0; i<3; ++i)
                {
                    int band = ReplayWindows.Bands[i];
                    if (Button(band+"°",1090+i*103,276,95,43,app.ReplayBand==band)) app.ReplayBand=band;
                }
                if (preparing)
                {
                    double angle = Angles.Heading(app.Selected.secondGoal);
                    Text("Posición de la segunda baliza",1090,355,305,40,small);
                    Text(Degrees(angle)+"   /   "+F(app.Selected.secondGoal.Length,"0")+" m",1090,397,302,55,heading);
                    Text("Prueba varios márgenes al terminar. Abajo, la latencia a 15° se mide desde el cambio hasta el inicio de la ventana.",1090,460,300,104);
                }
                else
                {
                    Text("Confirmación en el reloj de la carrera",1090,329,308,36,small);
                    for (int i=0; i<2; ++i)
                    {
                        TrialEngine e = app.Engines[i];
                        var hit = ReplayWindows.Confirmed(e,app.ReplayBand);
                        string label = e.State==TrialState.Aborted ? "Sin terminar" : e.Finished ? "Sin ventana" :
                            e.GoalSwitched ? "En curso" : "Espera";
                        Readout(i,hit.HasValue ? F(hit.Value)+" s" : label);
                    }
                    Text("Pulsa el botón de la tabla para ver cuánto quedaba hasta la primera llegada o hasta la de cada NPC. «—» indica que falta un tiempo.",1090,483,298,92,small);
                }
            }
            else
            {
                bool open = Scenario == ScenarioKind.Open;
                Text(open?"Primer giro":"Avance real",1090,122,302,47,heading);
                Text(open ? "A partir de 90° de error ambos avanzan al mínimo. Observa cuándo pueden empezar a recuperar velocidad."
                          : "Un NPC puede seguir pidiendo velocidad mientras una barrera le impide avanzar. Compara su orden con el desplazamiento.",1090,184,302,130);
                if (preparing)
                {
                    Text(open ? "Error de salida" : "Piezas en la pista",1090,350,294,35,small);
                    Text(open ? Degrees(InitialError) : app.Selected.obstacles.Length.ToString(),1090,389,300,62,title);
                    Text(open ? "Distancia a la meta    "+F((app.Selected.goal-app.Selected.start).Length,"0")+" m"
                              : "Ambos usan la misma regla de evitación y el mismo radio de contacto.",1090,480,296,88);
                }
                else
                {
                    Text(open ? "Primer error inferior a 90°" : "Velocidad pedida / efectiva  (m/s)",1090,320,305,36,small);
                    for (int i=0; i<2; ++i)
                    {
                        var e=app.Engines[i];
                        if (open)
                        {
                            var first = e.Samples.Find(t=>Math.Abs(t.error)<90);
                            Readout(i,first==null ? "—" : F(first.time)+" s");
                        }
                        else if (e.Samples.Count>0)
                        {
                            var s=e.Samples[e.Samples.Count-1];
                            double speed=Vec2.Distance(e.Position,new Vec2(s.x,s.z))/s.dt;
                            Readout(i,F(s.speed)+" / "+F(speed));
                        }
                        else Readout(i,"—");
                    }
                    Text(open ? "El reloj empieza en la salida. Compara estos instantes con la llegada de cada NPC."
                              : "Se muestra el último paso de cada NPC. Un contacto continuo cuenta una vez.",1090,480,296,88,small);
                }
            }
            ReplayLabels(preparing);
        }
    }
}
