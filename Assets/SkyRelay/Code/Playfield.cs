using UnityEngine;

namespace FCG.SkyRelay
{
    public sealed partial class SkyCanvas
    {
        static readonly string[] GuardianArt = { "", "crab", "owl", "whale" };
        public Vector2 CruiseKey => new Vector2(Mid, bottom - 26);
        static readonly Color32[] DroneColors = { Color.white, new Color32(255, 188, 80, 255), new Color32(190, 124, 255, 255) };

        void World(Flight flight, float pan)
        {
            Route route = flight.Route;
            float t = flight.Time;
            for (int i = 0; i < route.platforms.Length; i++)
            {
                Platform p = route.platforms[i];
                if (p.End < pan || p.x > pan + Width) continue;
                float y = p.Height(t);
                if (flight.Broken(i))
                {
                    for (int a = 4; a < p.width; a += 11) Fill(p.x + a - pan, y, 5, 2, Faded);
                    continue;
                }
                if (p.kind == "lift")
                    for (int a = -22; a <= 22; a += 6) Fill(p.Middle - pan, p.y + a, 2, 3, Aqua);
                Ground(p.x - pan, y, p.width, p.bridge, p.kind, flight.Glass[i] > 0 && (int)(t * 12) % 2 == 0);
                if (p.kind == "thorn") Center("thorn", p.Middle - pan, y - 12);
                if (p.checkpoint) Draw(i <= flight.Checkpoint ? "post1" : "post0", p.Post - pan - 23, y - 74);
            }
            Draw("sign", 15 - pan, route.platforms[0].y - 49, .93f);
            Draw(flight.State == Phase.Delivered ? "post1" : "post0", route.Goal - pan - 30, route.Last.y - 96, 1.3f);
            if (flight.BossLife > 0) Guardian(flight, pan);
            for (int i = 0; i < route.gems.Length; i++)
            {
                if (flight.Collected[i]) continue;
                Vector2 v = route.gems[i];
                float wave = Mathf.Sin(t * 4 + i);
                Center("gem", v.x - pan, v.y + 3 * wave, .88f);
                if (wave > .68f) Center("star", v.x - pan - 6, v.y - 6, .65f);
            }
            for (int i = 0; i < route.mail.Length; i++)
            {
                if ((flight.Mail & (1 << i)) != 0) continue;
                Vector2 v = route.mail[i];
                float y = v.y + Mathf.Sin(t * 3 + i) * 4;
                Center("mail", v.x - pan, y);
                Center("star", v.x - pan + 14, y - 10, .83f + Mathf.Sin(t * 5) * .33f);
                if ((game.Record.letters & (1 << i)) != 0) Center("medal", v.x - pan - 12, y - 10, .54f);
            }
            for (int i = 0; i < route.drones.Length; i++)
            {
                if (flight.Cleared[i]) continue;
                Drone drone = route.drones[i];
                var v = drone.At(t);
                Center((int)(t * 13) % 2 == 0 ? "bot0" : "bot1", v.x - pan, v.y, 1, false, DroneColors[drone.kind]);
                if (drone.kind == 2) Center("orb", v.x - pan, v.y + 2, flight.Sentinels[i] < .5f ? .8f : .4f);
            }
            foreach (Flight.Shot s in flight.Shots)
                Center(s.hostile ? "orb" : "pulse", s.position.x - pan, s.position.y, 1, s.velocity.x < 0);
            foreach (Flight.Burst b in flight.Bursts)
            {
                for (int j = 0; j < 6; j++)
                {
                    float dist = 5 + (.32f - b.life) * 71;
                    float a = j * Mathf.PI / 3 + b.life;
                    Center(b.gold ? "star" : "pulse", b.position.x - pan + Mathf.Cos(a) * dist,
                        b.position.y + Mathf.Sin(a) * dist, b.life * (b.gold ? 3 : 1.8f));
                }
            }
            float hero = flight.X - pan;
            if (flight.Gliding) Center("wing", hero, flight.Y - 51);
            if (flight.Shield > 0) Center("bubble", hero, flight.Y - 22, .7f);
            if (flight.Shield <= 0 || (int)(t * 14) % 2 == 0)
            {
                string frame = !flight.Grounded ? "pilot6" : flight.Running ? Pilots[(int)(t * 12) % 4] : Mathf.Sin(t * 3) > 0 ? "pilot0" : "pilot5";
                Draw(frame, hero - (flight.Facing > 0 ? 32 : 26), flight.Y - 46, 1, flight.Facing < 0);
            }
            if (game.Page == Page.Play) Hud(flight);
        }

        void Guardian(Flight flight, float pan)
        {
            int type = flight.Route.Guardian;
            float x = flight.Core.x - pan, y = flight.Core.y;
            Center(GuardianArt[type], x + (type == 3 ? 41 : 0), y - (type == 2 ? 6 : 0), 1, false,
                flight.HitFlash > 0 ? new Color(1,.5f,.5f,.7f) : Color.white);
            Center(flight.Armored ? "bubble" : "orb", x, y, flight.Armored ? 1.28f : 1.04f + .15f * Mathf.Sin(flight.Time * 9));
            if (flight.InArena && flight.Warning < .52f)
            {
                for (int i = 0; i < 22; i++) Fill(x - i * 19, flight.Route.Last.y - 19, 9, 2, new Color32(255, 92, 67, 200));
                Center("orb", x - 32, flight.Route.Last.y - 18, 1.2f - flight.Warning);
            }
        }

        void Hud(Flight flight)
        {
            Route route = flight.Route;
            float y = safeTop + 24;
            for (int h = 0; h < 3; h++)
                Center("heart", safeLeft + 25 + h * 23, y, .83f, false, h < flight.Hearts ? Color.white : Faded);
            Center("gem", safeLeft + 93, y, .9f);
            Number(flight.Gems, safeLeft + 119, y);
            Fill(safeLeft + 87, y + 13, 48, 4, Ink);
            Fill(safeLeft + 88, y + 14, 46 * (flight.Power > 0 ? flight.Power / 6 : flight.Gems % 6 / 6f), 2, flight.Power > 0 ? Aqua : Brass);
            Letters(safeRight - 103, y, flight.Mail);
            Plate(Mid, y, 130, 28, Ink, Teal);
            Text(flight.InArena ? route.boss : pageHeading, Mid, y - 1, 14, Paper);
            Fill(Mid - 61, y + 16, 122, 6, Ink);
            float progress = flight.InArena ? (float)flight.BossLife / flight.MaxLife : flight.X / route.Goal;
            Fill(Mid - 60, y + 17, 120 * progress, 4, flight.InArena ? flight.Armored ? Aqua : new Color32(255,88,60,255) : Brass);
            if (flight.NoticeTime > 0 || flight.InArena && flight.Armored)
            {
                Plate(Mid, 63 + safeTop, 173, 23, Ink, Teal);
                Text(flight.Armored ? "护罩开启  注意闪避" : flight.Notice, Mid, 62 + safeTop, 12, Aqua);
            }
            Plate(Mid, CruiseKey.y, 98, 28, Ink, game.Cruise ? Aqua : Faded);
            Text(game.Cruise ? "停止巡航" : "自动巡航", Mid, CruiseKey.y - 1, 14, game.Cruise ? Aqua : Paper);
            Key("left", LeftKey, game.Left); Key("right", RightKey, game.Right || game.Cruise && flight.CruiseDirection != 0);
            Key("a", AKey, game.Jump); Key("b", BKey, game.Fire || game.Cruise);
        }
    }
}
