using System;
using FCG.SkyRelay;
using UnityEditor;
using UnityEngine;

namespace FCG.Editor
{
    public static class SkyChecks
    {
        [MenuItem("FCG/Check routes")]
        public static void CheckRoutes()
        {
            foreach (var file in new[] { "Windport", "Cloudline" })
            {
                var text = AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/SkyRelay/Levels/{file}.json");
                var route = JsonUtility.FromJson<Route>(text.text);
                var run = new Flight(route);
                // Verify a continuous path using only the basic jump near each edge.
                for (int tick = 0; tick < 3600 && run.State == Phase.Playing; tick++)
                {
                    bool jump = false;
                    if (run.Grounded)
                    {
                        foreach (var p in route.platforms)
                            if (run.Y == p.y && p.End >= run.X && p.End - run.X <= 9) jump = true;
                    }
                    run.Step(1, jump, true);
                }
                if (run.State != Phase.Delivered || run.Gems == 0 || run.Checkpoint == 0 || run.Hearts < 3)
                    throw new Exception($"{file}: {run.State} at {run.X},{run.Y}; hearts {run.Hearts}; gems {run.Gems}; checkpoint {run.Checkpoint}");
                float end = run.X;
                run.Step(-1, true, true);
                if (run.X != end) throw new Exception("Movement after delivery");
                var fall = new Flight(route);
                for (int i = 0; i < 1500; i++) fall.Step(1, false, true);
                if (fall.State != Phase.Failed || fall.Hearts != 0) throw new Exception("No failure on three falls");
                var air = new Flight(route);
                for (int i = 0; i < 92; i++) air.Step(0, i == 0 || i == 45, false);
                if (air.Y > route.platforms[0].y - 145) throw new Exception("Air jump failed");
                Debug.Log($"FCG CHECK {file}: delivered with {run.Hearts} hearts, {run.Gems} gems. Falls and air jump OK.");
            }
        }
    }
}
