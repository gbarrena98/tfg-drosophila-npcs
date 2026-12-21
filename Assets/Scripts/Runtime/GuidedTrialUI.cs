using System;
using NpcLab.Core;
using UnityEngine;

namespace NpcLab.Runtime
{
    public sealed partial class LabUI
    {
        ScenarioKind Scenario => (ScenarioKind)app.Selected.scenario;
        double Bearing => Angles.Heading(app.Selected.goal - app.Selected.start);
        double InitialError => Math.Abs(Angles.Wrap(Bearing - app.GuideHeading));
        bool Opposite => Math.Abs(InitialError - 180) < .000001;
        static string Degrees(double angle) => F(Math.Abs(angle) < .05 ? 0 : angle, "0.#").Replace("-", "−") + "°";

        static string Arrival(TrialEngine engine) =>
            engine.ArrivalSeconds.HasValue ? F(engine.ArrivalSeconds.Value) + " s" : State(engine.State);

        static bool WaitingAtGoal(TrialEngine engine) =>
            engine.HasNextGoal && engine.AtGoal;

        static string GoalProgress(TrialEngine engine)
        {
            string label="Baliza "+(engine.GoalStage+1);
            if (!engine.HasNextGoal) return label+" · objetivo final";
            if (WaitingAtGoal(engine)) return label+" · esperando el relevo";
            if (engine.Definition.HasThirdGoal) return label+" · en camino";
            return label+" · cambio a los "+F(engine.NextChangeSeconds,"0.#")+" s";
        }

        void DrawRecoverySwitch(float y)
        {
            if(Button("Local",45,y,101,42,!app.RecoveryEnabled)) app.RecoveryEnabled=false;
            if(Button("Con rescate",154,y,149,42,app.RecoveryEnabled)) app.RecoveryEnabled=true;
        }

        void DrawGuide()
        {
            Header((app.IsReplay ? "Casos del estudio" : app.Variant == GuideVariant.Workshop ? "Circuito libre" : Scenario == ScenarioKind.Open ? "Primer ensayo" : "Ensayo guiado") + "   /   "
                + app.Selected.configurationId + " · " + LabApp.ScenarioNames[app.Selected.scenario].Substring(4)
                + (app.WorkshopB ? (app.RecoveryEnabled ? " · Con rescate" : " · Local") : ""));
            LabScreen screen = app.ScreenState;
            bool preparing = screen == LabScreen.GuideSetup;
            Surface(new Rect(24, 102, 300, 776), panel, edge);
            Surface(new Rect(1068, 102, 348, 622), panel, edge);
            if (preparing && app.IsReplay) DrawReplaySetup();
            else if (preparing) DrawGuideSetup();
            else DrawGuideControls();
            if (!app.IsGuided || app.ScreenState != screen) return;

            Rect arena = LabApp.GuideArena;
            Box(new Rect(arena.x, arena.y - 5, arena.width, 1), edge);
            Box(new Rect(arena.x, arena.yMax + 3, arena.width, 1), edge);
            DrawGuideMap(preparing);
            if (app.IsReplay) DrawReplayPanel(preparing);
            else DrawObservations(preparing);

            Surface(new Rect(340, 743, 1076, 135), panel, edge);
            if (preparing)
            {
                Text("Antes de salir", 362, 758, 404, 37, heading);
                string help = "La flecha blanca marca el rumbo que comparten al salir.";
                if (Scenario == ScenarioKind.Obstacles)
                    help = "Los números identifican las barreras. Sigue las dos trazadas hasta la bandera.";
                else if (Scenario == ScenarioKind.MovingGoal)
                    help = app.Selected.HasThirdGoal
                        ? "Toca M1, M2 y M3 en orden. La bandera verde marca la baliza que persiguen los dos NPC."
                        : "La meta cambia a los 10 s. La bandera verde señala el objetivo activo.";
                Text(help, 363, 805, 408, 64,small);
                Text("Pronóstico opcional   ·   empate hasta 0,10 s",809,762,578,35,small);
                string[] options={"Proporcional","PFL3","Empate"};
                for(int i=0;i<3;++i)
                    if(Button(options[i],809+i*190,806,180,46,app.Prediction==i))
                        app.Prediction=app.Prediction==i ? (int?)null : i;
            }
            else DrawGuideTimes();
        }

        void DrawGuideSetup()
        {
            Text("Rumbo de salida", 45, 127, 268, 43, heading);
            Text(app.Engines.Count > 0 ? "Cambia el rumbo y compara con el intento anterior." :
                "Elige hacia dónde miran los dos NPC al empezar.", 46, 184, 252, 85);
            if (Scenario!=ScenarioKind.Open && app.Variant!=GuideVariant.Workshop)
            {
                bool advanced=app.Variant==GuideVariant.Challenge;
                if (Button("Reto",45,272,123,40,advanced) && !advanced) { app.EnterGuide(Scenario); return; }
                if (Button("Piloto",177,272,125,40,!advanced) && advanced) { app.EnterGuide(Scenario,GuideVariant.Pilot); return; }
            }
            if(app.WorkshopB) DrawRecoverySwitch(272);
            double side=app.Variant==GuideVariant.Challenge && Scenario==ScenarioKind.Obstacles ? 90 : -90;
            HeadingChoice("De lado", Angles.Wrap(Bearing + side), 334);
            HeadingChoice("Hacia la meta", Bearing, 403);
            HeadingChoice("De espaldas", Angles.Wrap(Bearing - 180), 472);
            if (Scenario == ScenarioKind.Open) HeadingChoice("Casi de espaldas", Angles.Wrap(Bearing - 179), 541);
            if (Scenario == ScenarioKind.MovingGoal && Button("Editar metas",45,541,257,50))
            { app.EnterWorkshop(ScenarioKind.MovingGoal); return; }
            if (Scenario == ScenarioKind.Obstacles && Button("Taller de obstáculos",45,541,257,50))
            { app.EnterWorkshop(); return; }

            string angle = ManualHeadingField(app.GuideHeadingInput,598);
            if (angle != app.GuideHeadingInput) app.EditGuideHeading(angle);
            if (Button(app.Engines.Count > 0 ? "Lanzar de nuevo" : "Iniciar comparación", 45, 648, 257, 54, true))
                app.StartTrial();
            if (Button("Volver al menú", 45, 717, 257, 46)) app.ChangeScreen(LabScreen.Title);
            if (!string.IsNullOrEmpty(app.Notice) && (!app.ResultsSaved || app.Notice==LabApp.HeadingRangeHint))
                Text(app.Notice, 46, 780, 252, 81, small);
        }

        string ManualHeadingField(string value, float y)
        {
            Text("Ángulo manual",46,y,131,22,small);
            Text("−180° a 180°",46,y+20,132,22,caption);
            GUI.SetNextControlName("rumbo-manual");
            return GUI.TextField(new Rect(178,y,124,41),value,field);
        }

        void HeadingChoice(string label, double angle, float y)
        {
            bool selected = Math.Abs(Angles.Wrap(app.GuideHeading - angle)) < .001;
            if (Button(label + "    " + Degrees(angle), 45, y, 257, 50, selected)) app.SetGuideHeading(angle);
            if (selected) Rounded(new Rect(33, y + 10, 4, 30), LabWorld.Cyan, 2);
        }

        void DrawGuideControls()
        {
            bool results = app.ScreenState == LabScreen.Results;
            bool paused = app.ScreenState == LabScreen.Paused;
            Text(results ? "Resultados" : paused ? "En pausa" : "En marcha", 45, 127, 263, 45, heading);
            Text("Rumbo de salida", 46, 212, 246, 30, small);
            Text(Degrees(app.GuideHeading), 43, 242, 253, 68, title);
            Text("Tiempo simulado", 46, 331, 248, 28, small);
            double time = Math.Max(app.Engines[0].Elapsed, app.Engines[1].Elapsed);
            Text(F(time, results ? "0.00" : "0.0") + " / " + F(app.Selected.settings.maxSeconds, "0") + " s", 46, 363, 250, 43, heading);
            if (results)
            {
                string hint = app.Prediction.HasValue ? Verdict() : Scenario == ScenarioKind.Open && Opposite && app.Engines[1].State == TrialState.Timeout
                    ? "Prueba «Casi de espaldas» para ver qué cambia con un solo grado."
                    : Verdict();
                Text(hint, 46, 432, 252, 88);
                if (Button(app.IsReplay ? "Elegir otro caso" : "Cambiar rumbo y repetir", 45, 531, 257, 52, true)) app.PrepareGuide();
                if (Button(app.IsReplay ? "Repetir el caso" : "Repetir el mismo rumbo", 45, 595, 257, 44)) app.StartTrial();
                if (Button(app.IsReplay ? "Caso siguiente" : app.Variant==GuideVariant.Workshop ? "Volver al editor" : "Ensayos del piloto", 45, 652, 257, 44))
                {
                    if(app.IsReplay) app.ChooseCase(app.ReplayIndex+1);
                    else if(app.Variant==GuideVariant.Workshop) app.EnterWorkshop(Scenario);
                    else app.ChangeScreen(LabScreen.Setup);
                }
                if (Button(app.ResultsSaved ? "Abrir carpeta CSV" : "Reintentar guardado", 45, 709, 257, 44))
                {
                    if (app.ResultsSaved) app.OpenResults();
                    else app.SaveResults();
                }
                if (Button("Menú principal", 45, 766, 257, 42)) app.ChangeScreen(LabScreen.Title);
                Text(app.Notice, 46, 824, 251, 48, small);
            }
            else
            {
                Text("Puedes pausar y alternar entre los dos recorridos para compararlos.", 46, 432, 249, 92);
                if (Button(paused ? "Continuar" : "Pausar", 45, 551, 257, 52, true))
                {
                    if (paused) app.Resume();
                    else app.Pause();
                }
                if (Button(app.PlaybackSpeed == 1 ? "Acelerar a 4×" : "Volver a 1×", 45, 616, 257, 46)) app.ToggleSpeed();
                if (Button("Detener y ver resultados", 45, 675, 257, 46)) app.AbortToResults();
            }
        }

        string Verdict()
        {
            var a=app.Engines[0]; var b=app.Engines[1];
            if (a.State==TrialState.Aborted || b.State==TrialState.Aborted) return "Carrera interrumpida. Puedes repetirla con el mismo trazado.";
            if (!a.ArrivalSeconds.HasValue && !b.ArrivalSeconds.HasValue)
            {
                if (a.Definition.HasThirdGoal && a.HasNextGoal)
                    return "Tiempo agotado en M"+(a.GoalStage+1)+". Los dos NPC deben tocarla para abrir la siguiente.";
                return "Ningún NPC alcanzó la meta antes del límite.";
            }
            int winner;
            string result;
            if (a.ArrivalSeconds.HasValue && b.ArrivalSeconds.HasValue)
            {
                double gap=Math.Abs(a.Elapsed-b.Elapsed);
                winner=gap<=.1000001 ? 2 : a.Elapsed<b.Elapsed ? 0 : 1;
                result=winner==2 ? "Empate técnico. Diferencia de "+F(gap)+" s." :
                    (winner==0 ? "Proporcional" : "PFL3")+" cruzó "+F(gap)+" s antes.";
            }
            else { winner=a.ArrivalSeconds.HasValue ? 0 : 1; result="Solo "+(winner==0 ? "Proporcional" : "PFL3")+" llegó a la meta."; }
            if (!app.Prediction.HasValue) return result;
            return (app.Prediction==winner ? "¡Has acertado! " : "Pronóstico fallado. ")+result;
        }

        void DrawWorkshopNavigation(bool preparing)
        {
            bool done=app.ScreenState==LabScreen.Results;
            Text(app.RecoveryEnabled?"Con rescate":"Navegación local",1090,124,304,45,heading);
            Text(app.RecoveryEnabled ?
                "Tras 1,5 s sin avanzar 10 cm, cada NPC busca una ruta libre. La cruz marca el primer bloqueo." :
                "Cada NPC esquiva la pieza más cercana sin comprobar si hay salida. El borde limita el paso.",
                1090,181,298,130);
            if(done)
            {
                if(Button(app.RecoveryEnabled?"Repetir en modo local":"Repetir con rescate",1090,310,300,46))
                {
                    app.RecoveryEnabled=!app.RecoveryEnabled;
                    app.World.OnlyController=null;
                    app.StartTrial();
                    return;
                }
            }
            else Text(preparing?"Elige el modo en el panel izquierdo.":"Puedes alternar las dos trazadas.",1090,314,300,48,small);
            Box(new Rect(1090,370,300,1),edge);
            if(preparing)
            {
                Text("Separación mínima",1090,398,300,35,heading);
                Text("El NPC tiene 0,50 m de diámetro. Un hueco más estrecho impide el paso.",1090,446,294,112);
            }
            else
            {
                Text(done && app.RecoveryEnabled ? "Primer bloqueo" : "Estado",1090,384,302,40,heading);
                for(int i=0;i<2;i++)
                {
                    var e=app.Engines[i];
                    var r=e.Recovery;
                    string state=e.Finished ? State(e.State) : "Local";
                    if(r!=null)
                    {
                        if(r.Failed) state="Sin ruta";
                        else if(done) state=r.FirstAttempt.HasValue ? F(r.FirstAttempt.Value)+" s" : "Sin bloqueo";
                        else if(!e.Finished && r.Following) state=r.Braking ? "Girando" : "En ruta";
                    }
                    Marker(new Vector2(1099,447+i*49),e.Kind);
                    Text(i==0 ? "Proporcional" : "PFL3",1117,433+i*49,134,35,small);
                    Text(state,1248,433+i*49,151,42,small);
                }
                Text("Separación máx.  "+F(app.PeakSeparation,"0.00")+" m",1090,537,304,36,readout);
            }
        }

        void DrawObservations(bool preparing)
        {
            if(app.WorkshopB)
            {
                DrawWorkshopNavigation(preparing);
                DrawLegend(preparing);
                return;
            }
            Text("Qué observar", 1090, 124, 302, 45, heading);
            string help;
            switch (Scenario)
            {
                case ScenarioKind.Obstacles:
                    help = app.Variant==GuideVariant.Challenge ? "Sigue la bifurcación entre las barreras centrales. Dos tiempos parecidos pueden corresponder a trazadas distintas." :
                        "Cada NPC rodea las piezas con la misma regla de evitación. Puedes aislar sus recorridos con los botones inferiores.";
                    break;
                case ScenarioKind.MovingGoal:
                    help = app.Selected.HasThirdGoal
                        ? "Los dos deben tocar cada círculo. El primero espera al otro. M2 se abre desde los "+F(app.Selected.goalChangeSeconds,"0.#")+" s y M3 desde los "+F(app.Selected.secondChangeSeconds,"0.#")+" s."
                        : "La meta del piloto cambia a los "+F(app.Selected.goalChangeSeconds,"0.#")+" s. Si un NPC llega antes, espera junto a la primera baliza.";
                    break;
                default:
                    help = Opposite
                        ? "La meta queda exactamente a 180°. El PFL3 recibe su dirección, pero sus señales izquierda y derecha se compensan y apenas gira."
                        : InitialError > 178.9 && InitialError < 179.1
                            ? "Ahora la meta queda a 179°. Ese grado de diferencia rompe el equilibrio entre las señales izquierda y derecha del PFL3."
                            : "El proporcional gira según el ángulo que falta. El PFL3 convierte la diferencia entre sus señales derecha e izquierda en una orden de giro.";
                    break;
            }
            Text(help, 1090, 190, 296, 150);
            Box(new Rect(1090, 347, 300, 1), edge);
            if (preparing)
            {
                Text("Dirección inicial a la meta", 1090, 378, 299, 31, small);
                Text(Degrees(Bearing), 1090, 411, 299, 41, heading);
                Text("Ángulo que deben corregir", 1090, 469, 299, 30, small);
                Text(Degrees(InitialError), 1090, 502, 299, 41, heading);
            }
            else if (Scenario == ScenarioKind.Open)
            {
                TrialEngine pfl3 = app.Engines[1];
                Text("Actividad PFL3", 1090, 370, 300, 39, heading);
                double scale = Math.Max(1, Math.Max(pfl3.LeftActivity, pfl3.RightActivity));
                ActivityBar("Izquierda", pfl3.LeftActivity, scale, 421);
                ActivityBar("Derecha", pfl3.RightActivity, scale, 473);
                double turn = pfl3.Samples.Count == 0 ? 0 : pfl3.Samples[pfl3.Samples.Count - 1].omega;
                Text("Orden de giro   " + Degrees(turn) + "/s", 1090, 536, 304, 34, readout);
            }
            else if (Scenario == ScenarioKind.Obstacles)
            {
                Text(app.ScreenState == LabScreen.Results ? "Contactos" : "Orientación", 1090, 370, 300, 42, heading);
                for (int i = 0; i < app.Engines.Count; i++)
                {
                    TrialEngine e = app.Engines[i];
                    string value = e.Collisions.ToString();
                    if (app.ScreenState != LabScreen.Results)
                    {
                        if (e.Finished) value = State(e.State);
                        else
                        {
                            TrialSample last = e.Samples.Count == 0 ? null : e.Samples[e.Samples.Count - 1];
                            bool detour = last != null && Math.Abs(Angles.Wrap(last.error - last.goalError)) > .0001;
                            value = detour ? "Rodeando" : "Hacia la meta";
                        }
                    }
                    Marker(new Vector2(1099, 438 + 60*i), e.Kind);
                    Text(e.Kind == ControllerKind.Pfl3 ? "PFL3" : "Proporcional", 1117, 424+60*i, 132, 35, small);
                    Text(value, 1249, 424+60*i, 142, 41, body);
                }
                Text("Separación máx.  "+F(app.PeakSeparation,"0.00")+" m",1090,532,303,35,readout);
            }
            else
            {
                TrialEngine e = app.Engines[0];
                Text("Meta activa", 1090, 370, 300, 42, heading);
                Text("0"+(e.GoalStage+1), 1089, 414, 128, 68, title);
                Text("de "+(e.Definition.HasThirdGoal ? "3" : "2")+" balizas", 1192, 434, 197, 40);
                if (e.Definition.HasThirdGoal)
                {
                    int visits = 0;
                    foreach (var npc in app.Engines)
                        if (npc.VisitedBeacons > e.GoalStage) visits++;
                    Text("Han llegado "+visits+" de "+app.Engines.Count,1090,504,302,35,readout);
                    string next = e.HasNextGoal ? "Siguiente desde "+F(e.NextChangeSeconds,"0.#")+" s" : "Última baliza";
                    Text(next,1090,540,302,31,small);
                }
                else
                {
                    string phase = e.HasNextGoal ? "Cambio en "+F(Math.Max(0,e.NextChangeSeconds-e.Elapsed),"0.0")+" s" : "Baliza final";
                    Text(phase, 1090, 504, 302, 39, readout);
                }
            }
            DrawLegend(preparing);
        }

        void DrawLegend(bool preparing)
        {
            Box(new Rect(1090, 580, 300, 1), edge);
            Text(preparing ? "Controladores" : "Mostrar en la arena", 1090, 597, 300, 32, small);
            if (!preparing) DrawFilter(1090, 631, 303);
            Marker(new Vector2(1100, 691), ControllerKind.Proportional);
            Text("Proporcional", 1117, 677, 123, 31, small);
            Marker(new Vector2(1261, 691), ControllerKind.Pfl3);
            Text("PFL3", 1277, 677, 101, 31, small);
        }

        void ActivityBar(string label, double value, double scale, float y)
        {
            Text(label, 1090, y, 170, 27, small);
            Text(F(value, "0.0"), 1283, y - 1, 110, 29, readout);
            Rounded(new Rect(1090,y+28,300,5),edge,2);
            float w = 300 * Mathf.Clamp01((float)(value / scale));
            if (w > 0) Rounded(new Rect(1090,y+28,w,5),LabWorld.Cyan,2);
        }

        void DrawFilter(float x, float y, float width)
        {
            float a = width*.235f, b = width*.45f;
            if (Button("Ambos", x, y, a, 36, !app.World.OnlyController.HasValue)) app.World.OnlyController = null;
            if (Button("Proporcional", x+a+4, y, b, 36, app.World.OnlyController == ControllerKind.Proportional))
                app.World.OnlyController = ControllerKind.Proportional;
            if (Button("PFL3", x+a+b+8, y, width-a-b-8, 36, app.World.OnlyController == ControllerKind.Pfl3))
                app.World.OnlyController = ControllerKind.Pfl3;
        }

        void DrawGuideTimes()
        {
            TrialEngine[] previous = app.PreviousGuideTrial;
            Text("Controlador", 361, 753, 211, 26, small);
            Text("Llegada", 587, 753, 180, 26, small);
            Text("Recorrido", 779, 753, 152, 26, small);
            string measure = Scenario == ScenarioKind.MovingGoal ? app.Selected.HasThirdGoal ? "Reorient. M2 / M3" : "Reorientación" : Scenario == ScenarioKind.Obstacles ? "Contactos" : "Dist. a meta";
            bool replayGoal = app.IsReplay && Scenario == ScenarioKind.MovingGoal;
            if (replayGoal) measure = "Latencia a " + app.ReplayBand + "°";
            Text(measure, 945, 753, 206, 26, small);
            if (replayGoal)
            {
                if (Button(app.FirstArrival ? "Hasta la 1.ª llegada" : "Hasta su llegada",1160,747,239,33))
                    app.FirstArrival = !app.FirstArrival;
            }
            else if (previous != null && app.WorkshopB && (previous[0].Recovery!=null)!=app.RecoveryEnabled)
                Text(previous[0].Recovery==null?"Antes · Local":"Antes · Con rescate",1182,753,215,26,small);
            else if (previous != null) Text("Antes (" + Degrees(previous[0].Definition.initialHeading) + ")", 1182, 753, 210, 26, small);
            else if (app.Selected.HasThirdGoal) Text("Balizas tocadas",1182,753,210,26,small);
            Box(new Rect(360, 783, 1030, 1), edge);
            for (int i = 0; i < app.Engines.Count; i++)
            {
                TrialEngine e = app.Engines[i];
                float y = 791 + i*40;
                Marker(new Vector2(370, y+13), e.Kind);
                Text(e.Kind == ControllerKind.Proportional ? "Proporcional" : "PFL3", 390, y, 185, 31);
                string arrival = Arrival(e);
                if (Scenario == ScenarioKind.MovingGoal && !e.Finished && WaitingAtGoal(e)) arrival = "Espera en meta "+(e.GoalStage+1);
                Text(arrival, 587, y, 191, 34);
                Text(F(e.RouteLength,"0.0")+" m",779,y,150,34,readout);
                string value = F(Vec2.Distance(e.Position,e.Goal),"0.0") + " m";
                double? confirmed = null;
                if (replayGoal)
                {
                    confirmed = ReplayWindows.Confirmed(e, app.ReplayBand);
                    double? latency = ReplayWindows.Latency(e, confirmed);
                    value = latency.HasValue ? F(latency.Value) + " s" : PendingAlignment(e);
                }
                else if (Scenario == ScenarioKind.Obstacles) value = e.Collisions.ToString();
                else if (Scenario == ScenarioKind.MovingGoal)
                {
                    value = e.ReorientationSeconds.HasValue ? F(e.ReorientationSeconds.Value) : "—";
                    if (app.Selected.HasThirdGoal) value+=" / "+(e.SecondReorientationSeconds.HasValue ? F(e.SecondReorientationSeconds.Value) : "—");
                    value+=" s";
                }
                Text(value,945,y,203,34,readout);
                if (replayGoal)
                {
                    double? end = e.ArrivalSeconds;
                    if (app.FirstArrival) end = ReplayWindows.FirstFinish(app.Engines);
                    double? margin = end - confirmed;
                    string label = !margin.HasValue ? "—" : F(Math.Abs(margin.Value))+(margin.Value < -1e-9 ? " s tarde" : " s");
                    Text(label,1182,y,210,34,readout);
                }
                else if (previous != null) Text(Arrival(previous[i]),1182,y,207,34);
                else if (app.Selected.HasThirdGoal) Text(e.VisitedBeacons+" / 3",1182,y,207,34,readout);
            }
        }

        Vector2 MapPoint(Vec2 position)
        {
            Vector3 uv = app.World.Camera.WorldToViewportPoint(LabWorld.At(position));
            Rect arena = LabApp.GuideArena;
            return new Vector2(arena.x + uv.x*arena.width, arena.yMax - uv.y*arena.height);
        }

        void DrawGuideMap(bool preparing)
        {
            TrialDefinition d = app.Selected;
            Vector2 start = MapPoint(d.start);
            MapLabel("Salida", start + new Vector2(13, 9), 65);
            if (Scenario == ScenarioKind.MovingGoal)
            {
                int stage=preparing ? 0 : app.Engines[0].GoalStage;
                for(int i=0;i<(d.HasThirdGoal ? 3 : 2);++i)
                {
                    string state=i==stage ? "Activa" : i<stage ? "Anterior" : "Próxima";
                    if (d.HasThirdGoal && i<stage) state="Visitada";
                    Vector2 label=MapPoint(d.GoalAt(i))+new Vector2(14,-15);
                    label.x=Mathf.Clamp(label.x,LabApp.GuideArena.x,LabApp.GuideArena.xMax-110);
                    label.y=Mathf.Clamp(label.y,LabApp.GuideArena.y,LabApp.GuideArena.yMax-27);
                    MapLabel((i+1)+" · "+state,label,110);
                }
            }
            else MapLabel("Meta", MapPoint(d.goal) + new Vector2(13,-15), 57);
            foreach (CircleObstacle obstacle in d.obstacles)
            {
                Vector2 pos = MapPoint(obstacle.center);
                Text((obstacle.id+1).ToString(),pos.x-5,pos.y-10,25,27,caption);
            }
            if (preparing)
            {
                Marker(start, ControllerKind.Proportional);
                Marker(start, ControllerKind.Pfl3);
            }
            else foreach (TrialEngine engine in app.Engines)
                if (app.World.Shows(engine.Kind))
                {
                    var r=engine.Recovery;
                    if(r!=null && r.FirstAttempt.HasValue)
                    {
                        Vector2 at=MapPoint(r.Origin);
                        Color tint=engine.Kind==ControllerKind.Pfl3?LabWorld.Cyan:LabWorld.Amber;
                        Stroke(at+new Vector2(-6,-6),at+new Vector2(6,6),tint,3);
                        Stroke(at+new Vector2(-6,6),at+new Vector2(6,-6),tint,3);
                        if(!engine.Finished && r.Following)
                        {
                            Vector2 v=MapPoint(r.Path[r.TargetIndex]);
                            Rounded(new Rect(v.x-4,v.y-4,8,8),tint,4);
                        }
                    }
                    Marker(MapPoint(engine.Position),engine.Kind);
                }
        }

        void MapLabel(string label, Vector2 origin, float width)
        {
            origin.x=Mathf.Clamp(origin.x,LabApp.GuideArena.x,LabApp.GuideArena.xMax-width);
            origin.y=Mathf.Clamp(origin.y,LabApp.GuideArena.y,LabApp.GuideArena.yMax-27);
            Surface(new Rect(origin.x, origin.y, width, 27),background,edge,3);
            Text(label,origin.x+6,origin.y+2,width-9,25,small);
        }

        void Marker(Vector2 point, ControllerKind kind)
        {
            if (kind == ControllerKind.Pfl3)
            {
                Rounded(new Rect(point.x-3.5f,point.y-3.5f,7,7),LabWorld.Cyan,3.5f);
                return;
            }
            float x = point.x-7, y = point.y-7;
            Box(new Rect(x,y,14,2),LabWorld.Amber);
            Box(new Rect(x,y+12,14,2),LabWorld.Amber);
            Box(new Rect(x,y+2,2,10),LabWorld.Amber);
            Box(new Rect(x+12,y+2,2,10),LabWorld.Amber);
        }
    }
}
