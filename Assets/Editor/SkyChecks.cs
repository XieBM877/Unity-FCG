using System;
using System.IO;
using System.Linq;
using FCG.SkyRelay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FCG.Editor
{
    public static class SkyChecks
    {
        [Serializable] struct Replay { public string stage, keys; }
        [Serializable] sealed class Replays { public Replay[] runs; }
        const int Ticks = 18;

        static void Expect(bool ok, string what)
        {
            if (!ok) throw new InvalidOperationException("FCG: " + what);
        }

        [MenuItem("FCG/Check routes")]
        public static void CheckRoutes()
        {
            var preview = EditorSceneManager.OpenPreviewScene(SkyTools.Scene);
            try
            {
                var game = preview.GetRootGameObjects().Select(g => g.GetComponent<SkyGame>()).First(g => g != null);
                var source = new SerializedObject(game).FindProperty("routes");
                var traces = JsonUtility.FromJson<Replays>(File.ReadAllText("Tools/RouteInputs.json")).runs;
                Expect(source.arraySize == 12 && traces.Length == source.arraySize, "Campaign size");
                var book = Postbook.Read("", traces.Length);
                int posts = 0;
                for (int i = 0; i < traces.Length; i++)
                {
                    var data = (TextAsset)source.GetArrayElementAtIndex(i).objectReferenceValue;
                    Expect(data.name == traces[i].stage && book.Unlocked == i, "Unlock order: " + data.name);
                    var route = JsonUtility.FromJson<Route>(data.text);
                    Expect(route.mail.Length == 3 && route.letters.Length == 3 && route.letters.All(l => !string.IsNullOrWhiteSpace(l)), route.name + " letters");
                    Expect(route.Guardian == ((i + 1) % 4 == 0 ? (i + 1) / 4 : 0), route.name + " guardian");
                    var f = new Flight(route);
                    bool held = false, charged = false;
                    // One sample every 150 ms. J is a down edge, G stays held, . releases.
                    foreach (char key in traces[i].keys)
                    {
                        Expect(key == '.' || (held ? key == 'G' : key == 'J'), "Invalid key transition");
                        held = key != '.';
                        for (int tick = 0; tick < Ticks; tick++)
                        {
                            int previous = f.Checkpoint;
                            f.Step(f.CruiseDirection, key == 'J' && tick == 0, true, held);
                            charged |= f.Power > 0;
                            if (previous == f.Checkpoint) continue;
                            posts++;
                            book.stages[i].relay = RelayPoint.Capture(f);
                            var loaded = Postbook.Read(JsonUtility.ToJson(book), traces.Length);
                            var restored = new Flight(route, loaded.stages[i].relay);
                            Expect(restored.Checkpoint == f.Checkpoint && restored.Hearts == 3 &&
                                   restored.Gems == f.Gems && restored.Mail == f.Mail && restored.Cleared.SequenceEqual(f.Cleared), route.name + " resume");
                        }
                    }
                    Expect(f.State == Phase.Delivered && f.BossLife == 0 && f.Hits == 0 && f.Mail == 7 && charged && f.Checkpoint > 0,
                        $"{data.name} x={f.X} y={f.Y} phase={f.State} hits={f.Hits} mail={f.Mail} boss={f.BossLife}");
                    float end = f.X;
                    f.Step(-1, true, true);
                    Expect(f.X == end, "Movement after delivery");
                    book.Deliver(i, f);
                    book = Postbook.Read(JsonUtility.ToJson(book), traces.Length);
                    Expect(book.stages[i].Medals == 3 && book.Letters == (i + 1) * 3 && book.Bonus == (i == 11), "Postbook after " + data.name);
                    var fall = new Flight(route);
                    for (int t = 0; t < 1600; t++) fall.Step(1, false, true);
                    Expect(fall.State == Phase.Failed && fall.Hearts == 0, "Fall: " + data.name);
                    var replayBook = Postbook.Read(JsonUtility.ToJson(book), traces.Length);
                    replayBook.Deliver(i, new Flight(route));
                    Expect(replayBook.stages[i].letters == 7 && replayBook.stages[i].bestGems == f.Gems, "Replay lowered best");
                    Debug.Log($"FCG CHECK {data.name}: {f.Time:F2}s, gems={f.Gems}, mail=3, no damage");
                }
                Expect(book.Medals == 36 && book.Finished && book.Bonus, "Final unlock");
                book.stages[0].letters = 6;
                Expect(book.Finished && !book.Bonus && book.Letters == 35, "Ordinary ending");
                CheckPlatforms();
                Debug.Log($"FCG PASS: 12 routes, {posts} relay restores, 36 letters, 36 medals, both endings");
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        }

        static void CheckPlatforms()
        {
            var route = new Route { platforms = new[] { new Platform { x = 0, y = 252, width = 400, kind = "glass" },
                    new Platform { x = 0, y = 297, width = 400 } },
                gems = Array.Empty<Vector2>(), mail = Array.Empty<Vector2>(), drones = Array.Empty<Drone>() };
            var run = new Flight(route);
            for (int i = 0; i < 150; i++) run.Step(0, false, false);
            Expect(run.Broken(0) && !run.Grounded, "Glass collapse");
            for (int i = 0; i < 240; i++) run.Step(0, false, false);
            Expect(!run.Broken(0) && run.Support == 1, "Glass regeneration");
            Array.Resize(ref route.platforms, 1);
            route.platforms[0].kind = "lift";
            run = new Flight(route);
            for (int i = 0; i < 260; i++) run.Step(0, false, false);
            Expect(run.Grounded && Mathf.Abs(run.Y - route.Last.Height(run.Time)) < .1f, "Lift ride");
            route.platforms[0].kind = "spring";
            run = new Flight(route);
            for (int i = 0; i < 62; i++) run.Step(0, false, false);
            Expect(run.Y < 105, "Spring");
            route.platforms[0].kind = "thorn";
            run = new Flight(route);
            for (int i = 0; i < 70; i++) run.Step(1, false, false);
            Expect(run.Hits == 1 && run.Hearts == 2, "Thorn invulnerability");
            run = new Flight(route);
            for (int i = 0; i < 100; i++) run.Step(0, i == 0, false, true);
            Expect(run.Gliding && run.Y < 215, "Glide");
        }
    }
}
