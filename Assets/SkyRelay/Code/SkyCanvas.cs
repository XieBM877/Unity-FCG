using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FCG.SkyRelay
{
    // A single batched UI mesh for the world and HUD. Art and input share the same transform.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SkyCanvas : Graphic
    {
        [Serializable] struct Frame { public string id; public int x, y, w, h; }
        [Serializable] sealed class Atlas { public Frame[] frames; }
        readonly Dictionary<string, Frame> frames = new Dictionary<string, Frame>();
        static readonly string[] Rocks = { "rock0", "rock1", "rock2", "rock3" };
        static readonly string[] Herbs = { "herb0", "herb1", "herb2", "herb3" };
        static readonly string[] Pilots = { "pilot1", "pilot2", "pilot3", "pilot4" };
        static readonly string[] Digits = { "num0", "num1", "num2", "num3", "num4", "num5", "num6", "num7", "num8", "num9" };
        static readonly Color32 Ink = new Color32(14, 23, 50, 244);
        Texture2D texture;
        VertexHelper mesh;
        SkyGame game;
        float scale, top, left, bottom, safeLeft, safeRight, safeTop;
        public override Texture mainTexture => texture;
        public float Width { get; private set; }
        float Mid => Width / 2;
        public Vector2 Menu => new Vector2(safeRight - 28, safeTop + 26);
        public Vector2 LeftKey => new Vector2(safeLeft + 41, bottom - 40);
        public Vector2 RightKey => new Vector2(safeLeft + 109, bottom - 40);
        public Vector2 AKey => new Vector2(safeRight - 41, bottom - 59);
        public Vector2 BKey => new Vector2(safeRight - 108, bottom - 39);
        public float ActionY => game.Page == Page.Title ? 253 : game.Page == Page.Pause ? 192 : game.Page == Page.Help ? 266 : 215;
        public float SecondaryY => game.Page == Page.Title ? 300 : game.Page == Page.Pause ? 276 : 265;

        public void Initialize(Texture2D sheet, TextAsset metadata, SkyGame session)
        {
            game = session;
            texture = sheet;
            texture.filterMode = FilterMode.Point;
            foreach (var frame in JsonUtility.FromJson<Atlas>(metadata.text).frames) frames.Add(frame.id, frame);
            raycastTarget = false;
            Layout(Screen.width, Screen.height, Screen.safeArea);
            SetAllDirty();
        }

        public void Layout(int w, int h, Rect safe)
        {
            scale = Mathf.Min(w / 560f, h / 360f);
            Width = Mathf.Min(896, w / scale);
            left = (w - Width * scale) / 2;
            top = (h + 360 * scale) / 2;
            safeLeft = Mathf.Max(0, (safe.xMin - left) / scale);
            safeRight = Mathf.Min(Width, (safe.xMax - left) / scale);
            safeTop = Mathf.Max(0, (top - safe.yMax) / scale);
            bottom = Mathf.Min(360, (top - safe.yMin) / scale);
        }

        public Vector2 LogicalPoint(Vector2 point) => new Vector2((point.x - left) / scale, (top - point.y) / scale);

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (game == null || texture == null) return;
            mesh = vh;
            bool title = game.Page == Page.Title || game.Page == Page.Help;
            float pan = title ? 0 : Mathf.Clamp(game.Run.X - .33f * Width, 0, game.Run.Route.Last.End - Width);
            Scenery(pan, title);
            if (title) Title();
            else World(game.Run, pan);
            if (game.Page != Page.Play && game.Page != Page.Title) Dialog();
            Center(game.Page == Page.Play ? "pause" : game.Muted ? "muted" : "sound", Menu.x, Menu.y, .53f);
            mesh = null;
        }

        void Scenery(float pan, bool title)
        {
            float t = game.Clock;
            bool dusk = !title && game.Index == 1;
            Draw(dusk ? "dusk" : "sky", 0, 0);
            Center("sun", (title ? .79f : .6f) * Width, dusk ? 149 : 119);
            Tile("banks", pan * .07f, 84);
            for (int i = 0; i < 7; i++)
            {
                float x = Mathf.Repeat(i * 173 - pan * .13f - t * (i % 3 + 2) + 55, 1211) - 114;
                Center(i % 3 == 0 ? "cloud0" : i % 3 == 1 ? "cloud1" : "cloud2", x, 37 + i * 55 % 118);
            }
            Tile("hills0", pan * .16f, 77);
            Tile("hills1", pan * .23f + 140, 85);
            for (int i = -1; i < 6; i++)
            {
                float x = (i * 486) + (title ? Width * .85f : Width * .76f) - pan * .36f;
                if (x < -140 || x > Width + 140) continue;
                bool wind = (i & 1) != 0;
                Center(wind ? "island1" : "island0", x, (wind ? 145 : 130) + Mathf.Sin(t * .8f + i) * 2, wind ? .6f : .83f);
            }
            if (dusk) Fill(0, 0, Width, 360, new Color32(168, 59, 93, 64));
            float ship = Width + 112 - Mathf.Repeat(Width * (title ? .87f : .70f) + 112 + t * 6 + pan * .18f, Width + 224);
            Center("ship", ship, (title ? 84 : 86) + 4 * Mathf.Sin(t * 1.3f), title ? .77f : .65f);
            for (int i = 0; i < 7; i++)
            {
                float x = Mathf.Repeat(i * 193 + t * 14 - pan * .24f, Width + 50) - 25;
                Center("gull", x, 35 + (i * 89) % 104 + 5 * Mathf.Sin(i + t * 2), i % 2 == 0 ? .65f : .9f);
            }
            for (int i = 0; i < 23; i++)
            {
                float s = Mathf.Sin(i * 29 + t * 2.4f);
                if (s > .2f) Center("star", Mathf.Repeat(i * 179 - pan * .48f, Width), 236 + i * 71 % 90, s * .65f);
            }
        }

        void Tile(string id, float offset, float y)
        {
            float x = -Mathf.Repeat(Mathf.Round(offset), 896);
            Draw(id, x, y);
            if (x + 896 < Width) Draw(id, x + 896, y);
        }

        void Title()
        {
            float t = game.Clock;
            float cliff = Mid - 102;
            Ground(-10, 269, Mathf.CeilToInt(cliff + 10), false);
            Ground(Mid + 121, 300, Mathf.CeilToInt(Width - Mid - 121), false);
            Draw("herb2", cliff - 139, 236, 1.1f);
            Draw("post0", Mid + 162, 226);
            Draw("herb1", Mid + 183, 266);
            Draw(Mathf.Sin(t * 3) > 0 ? "pilot0" : "pilot5", cliff - 109, 269 - 92, 2);
            float y = 80 + 2 * Mathf.Sin(t * 1.9f);
            Center("logo", Mid, y, .86f);
            Center("ribbon", Mid, y + 52);
            Center("name", Mid, y + 51, .53f);
            Center("star", Mid - 149, y - 30, 1.0f + .45f * Mathf.Sin(t * 3));
            Center("star", Mid + 151, y + 23, 1.1f + .6f * Mathf.Cos(t * 3));
            if (game.Page == Page.Title)
            {
                Button("start");
                Center("help", Mid, SecondaryY, .70f);
            }
        }

        void Ground(float x, float y, int length, bool bridge)
        {
            int stride = bridge ? 48 : 64;
            for (int i = 0; i < length; i += stride)
            {
                float at = x + i;
                if (at + stride < 0 || at > Width) continue;
                int which = ((i / stride) * 3 + ((int)y / 3)) % 4;
                int w = Mathf.Min(stride, length - i);
                if (!bridge && w >= 52 && which != 1) Draw(Herbs[which], at, y - 33);
                Frame f = frames[bridge ? "bridge" : Rocks[which]];
                f.w = w;
                Quad(f, at, y, w, f.h, Color.white);
            }
        }

        void World(Flight flight, float pan)
        {
            Route route = flight.Route;
            float t = flight.Time;
            for (int i = 0; i < route.platforms.Length; i++)
            {
                Platform p = route.platforms[i];
                if (p.End < pan || p.x > pan + Width) continue;
                Ground(p.x - pan, p.y, p.width, p.bridge);
                if (p.checkpoint) Draw(i <= flight.Checkpoint ? "post1" : "post0", p.Post - pan - 23, p.y - 74);
            }
            Draw("sign", 15 - pan, route.platforms[0].y - 49, .93f);
            Draw(flight.State == Phase.Delivered ? "post1" : "post0", route.Goal - pan - 30, route.Last.y - 96, 1.3f);
            for (int i = 0; i < route.gems.Length; i++)
            {
                if (flight.Collected[i]) continue;
                Vector2 v = route.gems[i];
                float wave = Mathf.Sin(t * 4 + i);
                Center("gem", v.x - pan, v.y + 3 * wave, .88f);
                if (wave > .68f) Center("star", v.x - pan - 6, v.y - 6, .65f);
            }
            for (int i = 0; i < route.drones.Length; i++)
            {
                if (flight.Cleared[i]) continue;
                var v = route.drones[i].At(t);
                Center((int)(t * 13) % 2 == 0 ? "bot0" : "bot1", v.x - pan, v.y);
            }
            foreach (Flight.Shot s in flight.Shots) Center("pulse", s.position.x - pan, s.position.y, 1, s.direction < 0);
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
            if (flight.Shield <= 0 || (int)(t * 14) % 2 == 0)
            {
                string frame = !flight.Grounded ? "pilot6" : flight.Running ? Pilots[(int)(t * 12) % 4] : Mathf.Sin(t * 3) > 0 ? "pilot0" : "pilot5";
                Draw(frame, flight.X - pan - (flight.Facing > 0 ? 32 : 26), flight.Y - 46, 1, flight.Facing < 0);
            }
            for (int h = 0; h < 3; h++)
                Center("heart", safeLeft + 25 + h * 23, safeTop + 25, .83f, false, h < flight.Hearts ? Color.white : new Color(.33f,.41f,.54f,.7f));
            Center("gem", safeLeft + 105, safeTop + 25, .92f);
            Number(flight.Gems, safeLeft + 126, safeTop + 25);
            Center("num/", safeLeft + 145, safeTop + 25, .8f);
            Number(route.gems.Length, safeLeft + 163, safeTop + 25);
            Center(route.name, Mid, safeTop + 24, .72f);
            Fill(Mid - 57, safeTop + 39, 114, 5, Ink);
            Fill(Mid - 56, safeTop + 40, 112 * flight.X / route.Goal, 3, new Color32(255, 208, 62, 255));
            if (game.Page == Page.Play)
            {
                Key("left", LeftKey, game.Left); Key("right", RightKey, game.Right);
                Key("a", AKey, game.Jump); Key("b", BKey, game.Fire);
            }
        }

        void Number(int number, float x, float y)
        {
            Center(Digits[number / 10 % 10], x - 6, y, .86f);
            Center(Digits[number % 10], x + 6, y, .86f);
        }

        void Key(string id, Vector2 pos, bool down) => Center(id, pos.x, pos.y, down ? .84f : .93f, false, new Color(1, 1, 1, down ? 1 : .8f));

        void Dialog()
        {
            Fill(0, 0, Width, 360, new Color32(8, 15, 44, 145));
            Panel(game.Page == Page.Help ? 398 : 262);
            if (game.Page == Page.Help)
            {
                Center("guide", Mid, 91, .68f);
                Center("hint3", Mid, 128, .87f);
                Center("hint1", Mid, 155, .87f);
                Center("hint2", Mid, 177, .87f);
                Center("hint4", Mid, 199, .87f);
                Center("hint6", Mid, 221, .8f);
                Button("ok");
                return;
            }
            if (game.Page == Page.Pause)
            {
                Center("paused", Mid, 110, .82f);
                Center(game.Run.Route.name, Mid, 143, .7f);
                Button("resume");
                Center("restart", Mid, 242, .67f);
            }
            else
            {
                bool lost = game.Run.State == Phase.Failed;
                Center(lost ? "lost" : game.Last ? "complete" : "win", Mid, 115, .8f);
                Center("gem", Mid - 45, 161);
                Number(game.Run.Gems, Mid - 15, 161);
                Center("num/", Mid + 7, 161, .9f);
                Number(game.Run.Route.gems.Length, Mid + 28, 161);
                Button(lost ? "retry" : game.Last ? "again" : "next");
            }
            Center("home", Mid, SecondaryY, .67f);
        }

        void Panel(float width)
        {
            float x = Mid - width / 2;
            Fill(x, 60, width, 240, Ink);
            var edge = new Color32(120, 187, 203, 255);
            Fill(x + 4, 64, width - 8, 2, edge); Fill(x + 4, 294, width - 8, 2, edge);
            Fill(x + 4, 66, 2, 228, edge); Fill(x + width - 6, 66, 2, 228, edge);
        }

        void Button(string label)
        {
            Center("cta", Mid, ActionY);
            Center(label, Mid + 11, ActionY - 2, .58f);
        }

        void Draw(string id, float x, float y, float size = 1, bool flip = false)
        {
            var f = frames[id];
            Quad(f, x, y, f.w * size, f.h * size, Color.white, flip);
        }

        void Center(string id, float x, float y, float size = 1, bool flip = false, Color? tint = null)
        {
            var f = frames[id];
            float w = f.w * size, h = f.h * size;
            Quad(f, x - w / 2, y - h / 2, w, h, tint ?? Color.white, flip);
        }

        void Fill(float x, float y, float w, float h, Color32 tint) => Quad(frames["white"], x, y, w, h, tint);

        void Quad(Frame f, float x, float y, float w, float h, Color32 color, bool flip = false)
        {
            x = Mathf.Round(x); y = Mathf.Round(y);
            if (x >= Width || y >= 360 || x + w <= 0 || y + h <= 0 || w <= 0 || h <= 0) return;
            float l = Mathf.Max(x, 0), r = Mathf.Min(x + w, Width), t = Mathf.Max(0, y), b = Mathf.Min(360, y + h);
            float du = f.w * (flip ? -1 : 1) / w;
            float u0 = f.x + (flip ? f.w : 0);
            float u = (u0 + (l - x) * du) / texture.width, u2 = (u0 + (r - x) * du) / texture.width;
            float v = 1 - (f.y + (t - y) * f.h / h) / texture.height;
            float v2 = 1 - (f.y + (b - y) * f.h / h) / texture.height;
            l = Mathf.Round((l - Mid) * scale); r = Mathf.Round((r - Mid) * scale);
            t = Mathf.Round((180 - t) * scale); b = Mathf.Round((180 - b) * scale);
            int i = mesh.currentVertCount;
            mesh.AddVert(new Vector3(l, t), color, new Vector2(u, v));
            mesh.AddVert(new Vector3(r, t), color, new Vector2(u2, v));
            mesh.AddVert(new Vector3(r, b), color, new Vector2(u2, v2));
            mesh.AddVert(new Vector3(l, b), color, new Vector2(u, v2));
            mesh.AddTriangle(i, i + 1, i + 2); mesh.AddTriangle(i, i + 2, i + 3);
        }
    }
}
