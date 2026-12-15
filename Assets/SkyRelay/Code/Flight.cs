using System;
using System.Collections.Generic;
using UnityEngine;

namespace FCG.SkyRelay
{
    [Serializable]
    public struct Platform
    {
        public int x, y, width;
        public bool bridge, checkpoint;
        public int End => x + width;
        public int Post => x + 46;
    }

    [Serializable]
    public struct Drone
    {
        public float x, y, range;
        public Vector2 At(float t) => new Vector2(x + range * Mathf.Sin(t * 1.9f + x), y + 6 * Mathf.Sin(t * 3 + y));
    }

    [Serializable]
    public sealed class Route
    {
        public string name;
        public Platform[] platforms;
        public Vector2[] gems;
        public Drone[] drones;
        public Platform Last => platforms[platforms.Length - 1];
        public int Goal => Last.End - 64;
    }

    public enum Cue { Jump, Pulse, Gem, Hit, Crash, Post, Delivery, Confirm }
    public enum Phase { Playing, Failed, Delivered }

    // All positions are in logical pixels, Y increasing downwards. Player origin: soles.
    public sealed class Flight
    {
        public struct Shot { public Vector2 position; public int direction; }
        public struct Burst { public Vector2 position; public float life; public bool gold; }
        public const float StepSeconds = 1f / 120;
        public readonly Route Route;
        public readonly bool[] Collected, Cleared;
        public readonly List<Shot> Shots = new List<Shot>(12);
        public readonly List<Burst> Bursts = new List<Burst>(12);
        public int Hearts { get; private set; } = 3;
        public int Gems { get; private set; }
        public int Facing { get; private set; } = 1;
        public Phase State { get; private set; }
        public float X { get; private set; } = 84;
        public float Y { get; private set; }
        public float Time { get; private set; }
        public float Shield { get; private set; }
        public bool Grounded { get; private set; } = true;
        public bool Running { get; private set; }
        public int Checkpoint { get; private set; }
        public event Action<Cue> Sound;
        float vy, grace, reload, jumpBuffer;
        bool airJump = true;

        public Flight(Route route)
        {
            Route = route;
            Collected = new bool[route.gems.Length];
            Cleared = new bool[route.drones.Length];
            Y = route.platforms[0].y;
        }

        public void Step(int direction, bool jump, bool fire)
        {
            if (State != Phase.Playing) return;
            const float dt = StepSeconds;
            Time += dt;
            Shield = Mathf.Max(0, Shield - dt);
            reload -= dt;
            Running = direction != 0;
            if (Running) Facing = direction;
            X = Mathf.Clamp(X + direction * 202 * dt, 15, Route.Last.End - 15);
            grace = Grounded ? .085f : grace - dt;
            jumpBuffer = jump ? .1f : jumpBuffer - dt;
            if (jumpBuffer > 0 && (grace > 0 || airJump))
            {
                if (grace <= 0) airJump = false;
                grace = jumpBuffer = 0;
                vy = -412;
                Sound?.Invoke(Cue.Jump);
            }
            vy += 1000 * dt;
            float floor = Y + vy * dt;
            Grounded = false;
            for (int i = 0; i < Route.platforms.Length; i++)
            {
                Platform p = Route.platforms[i];
                if (X < p.x - 7 || X > p.End + 7 || Y > p.y) continue;
                // Passing above a mailbox should also light it, even on the high route.
                if (p.checkpoint && i > Checkpoint && X >= p.Post - 14)
                {
                    Checkpoint = i;
                    Flash(new Vector2(p.Post, p.y - 53), true);
                    Sound?.Invoke(Cue.Post);
                }
                if (floor < p.y) continue;
                floor = p.y;
                vy = 0;
                Grounded = airJump = true;
            }
            if (floor < 54) { floor = 54; vy = 0; }
            Y = floor;
            if (Y > 391) { Damage(true); return; }
            if (Grounded && X >= Route.Goal - 15 && Y == Route.Last.y)
            {
                State = Phase.Delivered;
                Sound?.Invoke(Cue.Delivery);
                return;
            }
            if (fire && reload <= 0)
            {
                reload = .16f;
                Shots.Add(new Shot { position = new Vector2(X + 17 * Facing, Y - 19), direction = Facing });
                Sound?.Invoke(Cue.Pulse);
            }
            AdvanceEffects();
            var center = new Vector2(X, Y - 19);
            for (int i = 0; i < Collected.Length; i++)
            {
                if (Collected[i] || (Route.gems[i] - center).sqrMagnitude > 26 * 26) continue;
                Collected[i] = true;
                Gems++;
                Flash(Route.gems[i], true);
                Sound?.Invoke(Cue.Gem);
            }
            for (int i = 0; i < Cleared.Length; i++)
            {
                if (Cleared[i] || Mathf.Abs(Route.drones[i].x - X) > 540) continue;
                var enemy = Route.drones[i].At(Time);
                for (int j = Shots.Count - 1; j >= 0; j--)
                {
                    Vector2 gap = Shots[j].position - enemy;
                    if (Mathf.Abs(gap.x) > 24 || Mathf.Abs(gap.y) > 15) continue;
                    Shots.RemoveAt(j);
                    Cleared[i] = true;
                    Flash(enemy, false);
                    Sound?.Invoke(Cue.Crash);
                    break;
                }
                if (!Cleared[i] && Shield <= 0 && Mathf.Abs(center.x - enemy.x) < 24 && Mathf.Abs(center.y - enemy.y) < 25)
                    Damage(false);
            }
        }

        void Damage(bool fell)
        {
            Sound?.Invoke(Cue.Hit);
            Shield = 1.5f;
            if (--Hearts == 0) { State = Phase.Failed; return; }
            if (!fell) return;
            Platform p = Route.platforms[Checkpoint];
            X = Checkpoint == 0 ? 84 : p.Post;
            Y = p.y;
            vy = jumpBuffer = 0;
            airJump = Grounded = true;
            Shots.Clear();
        }

        void Flash(Vector2 at, bool gold) => Bursts.Add(new Burst { position = at, life = .32f, gold = gold });

        void AdvanceEffects()
        {
            for (int i = Shots.Count - 1; i >= 0; --i)
            {
                Shot shot = Shots[i];
                shot.position.x += shot.direction * 515 * StepSeconds;
                if (Mathf.Abs(shot.position.x - X) > 420) Shots.RemoveAt(i);
                else Shots[i] = shot;
            }
            for (int i = Bursts.Count - 1; i >= 0; --i)
            {
                Burst b = Bursts[i];
                b.life -= StepSeconds;
                if (b.life <= 0) Bursts.RemoveAt(i);
                else Bursts[i] = b;
            }
        }
    }
}
