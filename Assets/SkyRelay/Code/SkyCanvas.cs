using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FCG.SkyRelay
{
    // A single batched UI mesh for the world and HUD. Art and input share the same transform.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed partial class SkyCanvas : Graphic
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
        public void Initialize(Texture2D sheet, TextAsset metadata, SkyGame session)
        {
            game = session;
            texture = sheet;
            texture.filterMode = FilterMode.Point;
            foreach (var frame in JsonUtility.FromJson<Atlas>(metadata.text).frames)
            {
                if (frame.id.StartsWith("g:", StringComparison.Ordinal)) alphabet[frame.id[2]] = frame;
                else frames.Add(frame.id, frame);
            }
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
            bool world = game.Page == Page.Play || game.Page == Page.Pause || game.Page == Page.Result;
            bool title = game.Page == Page.Title;
            float pan = world ? Mathf.Clamp(game.Run.X - .33f * Width, 0, game.Current.Last.End - Width) : 0;
            string weather = title ? "sky" : game.Page == Page.Map ? "aurora" :
                game.Page == Page.Ending || game.Page == Page.Bonus ? "dawn" : game.Current.weather;
            Scenery(pan, title, weather);
            if (title) Title();
            if (world) World(game.Run, pan);
            if (game.Page == Page.Map) Map();
            else if (!title && game.Page != Page.Play) Dialog();
            Controls();
            Center(game.Page == Page.Play ? "pause" : game.Muted ? "muted" : "sound", Menu.x, Menu.y, .53f);
            mesh = null;
        }

        void Scenery(float pan, bool title, string weather)
        {
            float t = game.Clock;
            bool dusk = weather == "dusk" || weather == "sunset";
            bool snow = weather == "snow" || weather == "aurora";
            bool wet = weather == "rain" || weather == "storm";
            bool night = weather == "night" || weather == "violet" || weather == "aurora" || wet;
            bool port = weather == "sky" || weather == "mint" || dusk;
            Color tint = night ? new Color32(129, 137, 208, 210) : snow ? new Color32(217, 243, 255, 228) : Color.white;
            if (port) Draw(dusk ? "dusk" : "sky", 0, 0);
            else
            {
                string sky = wet ? "rain" : weather == "violet" ? "night" : weather;
                Quad(frames[sky], 0, 0, Width, 360, Color.white);
                for (int i = 0; i < 77; i++)
                    Fill(Mathf.Repeat(i * 83 - pan * .25f + t * 4, Width), 236 + i * 47 % 124, 2 + i % 15, 1, new Color32(255, 246, 218, 62));
            }
            if (weather == "aurora" || weather == "violet")
                for (int i = 0; i < 3; i++) Draw("veil", -130 + 339 * i, -8 + 13 * Mathf.Sin(t + i));
            if (night && !wet)
                for (int i = 0; i < 49; i++)
                    Center("star", Mathf.Repeat(i * 77 - pan * .06f, Width), 9 + i * 89 % 143, .19f + .14f * Mathf.Sin(i + t));
            Center(night ? "moon" : "sun", (title ? .79f : .6f) * Width, dusk ? 149 : night ? 76 : 119);
            Tile("banks", pan * .07f, 84, tint);
            for (int i = 0; i < 7; i++)
            {
                float x = Mathf.Repeat(i * 173 - pan * .13f - t * (i % 3 + 2) + 55, 1211) - 114;
                Center(i % 3 == 0 ? "cloud0" : i % 3 == 1 ? "cloud1" : "cloud2", x, 37 + i * 55 % 118, 1, false, tint);
            }
            Tile("hills0", pan * .16f, 77, tint);
            Tile("hills1", pan * .23f + 140, 85, tint);
            for (int i = -1; i < 8; i++)
            {
                float x = (i * 486) + (title ? Width * .85f : Width * .76f) - pan * .36f;
                if (x < -140 || x > Width + 140) continue;
                bool wind = (i & 1) != 0;
                Center(wind ? "island1" : "island0", x, (wind ? 145 : 130) + Mathf.Sin(t * .8f + i) * 2, wind ? .6f : .83f, false, tint);
            }
            if (snow || night || weather == "sunset" || weather == "dawn")
            {
                string silhouette = snow ? "pines" : wet || weather == "sunset" ? "yard" : "city";
                for (float x = -Mathf.Repeat(Mathf.Round(pan * .49f), 384); x < Width; x += 384)
                    Quad(frames[silhouette], x, 166, 384, 74, new Color32(211, 217, 255, 203));
            }
            if (weather == "mint") Fill(0, 0, Width, 360, new Color32(59, 251, 150, 55));
            if (weather == "violet") Fill(0, 0, Width, 360, new Color32(168, 52, 189, 62));
            if (weather == "storm") Fill(0, 0, Width, 360, new Color32(14, 15, 55, 101));
            if (wet || snow)
                for (int i = 0; i < 75; i++)
                {
                    float x = Mathf.Repeat(i * 127 - pan * .7f - t * 30, Width);
                    float y = Mathf.Repeat(i * 173 + t * (wet ? 238 : 35 + i % 32), 360);
                    Fill(x, y, wet ? 1 : 2, wet ? 10 : 2, new Color32(221, 252, 255, wet ? (byte)112 : (byte)213));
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

        void Tile(string id, float offset, float y, Color tint)
        {
            float x = -Mathf.Repeat(Mathf.Round(offset), 896);
            Frame f = frames[id];
            Quad(f, x, y, f.w, f.h, tint);
            if (x + 896 < Width) Quad(f, x + 896, y, f.w, f.h, tint);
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
        }

        void Ground(float x, float y, int length, bool bridge, string kind = null, bool fading = false)
        {
            int stride = bridge ? 48 : 64;
            for (int i = 0; i < length; i += stride)
            {
                float at = x + i;
                if (at + stride < 0 || at > Width) continue;
                int which = ((i / stride) * 3 + ((int)y / 3)) % 4;
                int w = Mathf.Min(stride, length - i);
                if (!bridge && w >= 52 && which != 1) Draw(Herbs[which], at, y - 33);
                Frame f = frames[bridge ? string.IsNullOrEmpty(kind) ? "bridge" : kind : Rocks[which]];
                f.w = w;
                Color tint = fading ? new Color32(255, 178, 220, 130) : Color.white;
                if (!bridge && game.Page != Page.Title && game.Index >= 8) tint = new Color32(182, 224, 255, 255);
                Quad(f, at, y, w, f.h, tint);
                if (!bridge && game.Page != Page.Title && (game.Index == 8 || game.Index == 9))
                    Fill(at, y, w, 5, new Color32(229, 251, 255, 255));
            }
        }

        void Number(int number, float x, float y)
        {
            Center(Digits[number / 10 % 10], x - 6, y, .86f);
            Center(Digits[number % 10], x + 6, y, .86f);
        }

        void Key(string id, Vector2 pos, bool down) => Center(id, pos.x, pos.y, down ? .84f : .93f, false, new Color(1, 1, 1, down ? 1 : .8f));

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
