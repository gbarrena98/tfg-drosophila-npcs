using System;

namespace NpcLab.Core
{
    // Playable courses have their own identities and never enter the development pilot.
    public static class ArenaCourses
    {
        public static TrialDefinition Challenge(ScenarioKind scenario)
        {
            var d = new TrialDefinition { schemaVersion = "2", datasetRole = "showcase-challenge",
                scenario = (int)scenario, start = new Vec2(0,-8), index = -1 };
            if (scenario == ScenarioKind.Obstacles)
            {
                d.configurationId = "B-SLALOM";
                d.initialHeading = 90;
                d.goal = d.secondGoal = new Vec2(0,8);
                d.obstacles = new[] {
                    new CircleObstacle(0,new Vec2(0,-3.8),1), new CircleObstacle(1,new Vec2(1,-.5),1.5),
                    new CircleObstacle(2,new Vec2(-1.1,2.6),1.45), new CircleObstacle(3,new Vec2(1.2,5.3),1),
                    CircleObstacle.Rectangle(4,new Vec2(-4,4.2),2.8,.8,28),
                    CircleObstacle.Rectangle(5,new Vec2(4,-3.5),2.8,.8,-28)
                };
            }
            else if (scenario == ScenarioKind.MovingGoal)
            {
                d.configurationId = "C-RELEVO";
                d.goal = new Vec2(0,6.5); d.secondGoal = new Vec2(.8,-6.5); d.thirdGoal = new Vec2(4.5,7);
                d.goalChangeSeconds = 10; d.secondChangeSeconds = 16;
            }
            else throw new ArgumentException("Elige un circuito B o C.");
            d.Validate();
            return d;
        }

        public static TrialDefinition EmptyWorkshop() => new TrialDefinition {
            schemaVersion = "2", configurationId = "B-TALLER", datasetRole = "free-workshop",
            scenario = (int)ScenarioKind.Obstacles, index = -1, start = new Vec2(0,-8),
            goal = new Vec2(0,8), secondGoal = new Vec2(0,8), initialHeading = 0
        };

        // Fixed geometry from the obstacle editor. Opening it never replaces the player's draft.
        public static TrialDefinition BlindAlley()
        {
            var d=EmptyWorkshop();
            d.configurationId="B-TALLER-AF546EDD21";
            d.obstacles=new[] {
                new CircleObstacle(0,new Vec2(-4.3,0.7999999999999999),2.25),
                CircleObstacle.Rectangle(1,new Vec2(-2.9000000000000004,3.8),2.5,1,29.999999999999996),
                CircleObstacle.Rectangle(2,new Vec2(0.4,3),2.5,1,0),
                CircleObstacle.Rectangle(3,new Vec2(2,4.8),2.5,1,0),
                CircleObstacle.Rectangle(4,new Vec2(1.9000000000000001,1.4),2.5,1,0),
                CircleObstacle.Rectangle(5,new Vec2(-1.3,-0.2),2.5,1,0),
                CircleObstacle.Rectangle(6,new Vec2(0.4,-1.9),2.5,1,0),
                CircleObstacle.Rectangle(7,new Vec2(2.400000000000001,-0.3),2.5,1,0),
                CircleObstacle.Rectangle(8,new Vec2(4.8,3),2.5,1,0),
                new CircleObstacle { id=9, shape=ObstacleShape.Polygon, center=new Vec2(5,5.833333333333333),
                    vertices=new[] { new Vec2(-1.6,0.36666666666666714), new Vec2(0.5,-1.1333333333333329), new Vec2(1.0999999999999996,0.7666666666666666) } },
                new CircleObstacle { id=10, shape=ObstacleShape.Polygon, center=new Vec2(-2,6.133333333333333),
                    vertices=new[] { new Vec2(-4.1,1.166666666666667), new Vec2(1.3,-1.7333333333333325), new Vec2(2.8,0.5666666666666673) } },
                CircleObstacle.Rectangle(11,new Vec2(-7.5,0.9),2.5,1,0),
                CircleObstacle.Rectangle(12,new Vec2(-8.7,1.5999999999999999),2.5,1,0)
            };
            d.Validate();
            return d;
        }

        public static TrialDefinition RelayWorkshop()
        {
            var relay = Challenge(ScenarioKind.MovingGoal);
            relay.configurationId = "C-TALLER";
            relay.datasetRole = "free-workshop";
            return relay;
        }
    }
}
