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
        public string kind;
        public int End => x + width;
        public int Post => x + 46;
        public int Middle => x + width / 2;
        public float Height(float time) => kind == "lift" ? y + 22 * Mathf.Sin(time * 2.1f + x) : y;
    }

    [Serializable]
    public struct Drone
    {
        public float x, y, range;
        public int kind;
        public Vector2 At(float t) => new Vector2(x + range * Mathf.Sin(t * 1.9f + x),
            y + (kind == 1 ? 44 : 6) * Mathf.Sin(t * 3 + y));
    }

    [Serializable]
    public sealed class Route
    {
        public string name, intro, reply, sender, tip, weather, boss;
        public string[] letters;
        public Platform[] platforms;
        public Vector2[] gems, mail;
        public Drone[] drones;
        public Platform Last => platforms[platforms.Length - 1];
        public int Goal => Last.End - 64;
        public int Guardian => boss == "闸蟹" ? 1 : boss == "铜耳鸮" ? 2 : boss == "引航鲸" ? 3 : 0;
    }

    public enum Cue { Jump, Pulse, Gem, Hit, Crash, Post, Delivery, Confirm, Letter, Boost, Spring, Warning, Unlock }
    public enum Phase { Playing, Failed, Delivered }

    // Positions are logical pixels, Y increases downwards. The player's origin is at the soles.
    public sealed class Flight
    {
        public struct Shot { public Vector2 position, velocity; public bool hostile; }
        public struct Burst { public Vector2 position; public float life; public bool gold; }
        public const float StepSeconds = 1f / 120;
        public readonly Route Route;
        public readonly bool[] Collected, Cleared;
        public readonly float[] Glass, Sentinels;
        public readonly List<Shot> Shots = new List<Shot>(24);
        public readonly List<Burst> Bursts = new List<Burst>(12);
        public int Hearts { get; private set; } = 3;
        public int Gems { get; private set; }
        public int Mail { get; private set; }
        public int Hits { get; private set; }
        public int Facing { get; private set; } = 1;
        public Phase State { get; private set; }
        public float X { get; private set; } = 84;
        public float Y { get; private set; }
        public float Time { get; private set; }
        public float Shield { get; private set; }
        public float Power { get; private set; }
        public int Support { get; private set; }
        public bool Grounded => Support >= 0;
        public bool Running { get; private set; }
        public bool Gliding { get; private set; }
        public int Checkpoint { get; private set; }
        public string Notice { get; private set; }
        public float NoticeTime { get; private set; }
        public event Action<Cue> Sound;
        float vy, grace, reload, jumpBuffer;
        bool airJump = true;

        public int BossLife { get; private set; }
        public int MaxLife => 6 + Route.Guardian * 6;
        public float BossTime { get; private set; }
        public float HitFlash { get; private set; }
        public bool InArena => BossLife > 0 && X >= Route.Last.x + 32;
        public int CruiseDirection => InArena && X >= Route.Goal - 340 ? 0 : 1;
        public bool Armored => Route.Guardian == 3 && BossTime % 4.8f > 3.2f;
        public Vector2 Core => new Vector2(Route.Goal - 126, Route.Last.y - 32 -
            (Route.Guardian == 1 ? 7 : 44) * (.5f + .5f * Mathf.Sin(BossTime * 2.5f)));
        public float Warning { get; private set; } = 1.75f;
        int volley;

        public Flight(Route route, RelayPoint saved = null)
        {
            Route = route;
            Collected = new bool[route.gems.Length];
            Cleared = new bool[route.drones.Length];
            Glass = new float[route.platforms.Length];
            Sentinels = new float[route.drones.Length];
            for (int i = 0; i < Sentinels.Length; i++) Sentinels[i] = 1.35f;
            BossLife = route.Guardian == 0 ? 0 : MaxLife;
            if (saved != null && saved.Fits(route))
            {
                saved.gems.CopyTo(Collected, 0);
                saved.drones.CopyTo(Cleared, 0);
                foreach (bool item in Collected) if (item) Gems++;
                Mail = saved.mail;
                Hits = saved.hits;
                Checkpoint = saved.platform;
                Shield = 1.5f;
            }
            Respawn();
        }

        public void Step(int direction, bool jump, bool fire, bool hold = false)
        {
            if (State != Phase.Playing) return;
            Time += StepSeconds;
            Shield = Mathf.Max(0, Shield - StepSeconds);
            Power = Mathf.Max(0, Power - StepSeconds);
            HitFlash -= StepSeconds;
            NoticeTime -= StepSeconds;
            reload -= StepSeconds;
            Move(direction, jump, hold);
            if (State == Phase.Failed) return;
            if (Y > 391) { Damage(true); return; }
            if (Grounded && X >= Route.Goal - 15 && BossLife == 0)
            {
                State = Phase.Delivered;
                Sound?.Invoke(Cue.Delivery);
                return;
            }
            var center = new Vector2(X, Y - 19);
            Gather(center);
            if (fire && reload <= 0)
            {
                reload = Power > 0 ? .12f : .16f;
                Vector2 origin = center + Vector2.right * (17 * Facing);
                Shoot(origin, Facing * 515, 0, false);
                if (Power > 0)
                {
                    Shoot(origin, Facing * 495, -100, false);
                    Shoot(origin, Facing * 495, 100, false);
                }
                Sound?.Invoke(Cue.Pulse);
            }
            if (InArena) Guardian();
            AdvanceEffects(center);
            if (State == Phase.Playing) Patrols(center);
        }

        void Move(int direction, bool jump, bool hold)
        {
            const float dt = StepSeconds;
            Running = direction != 0;
            if (Running) Facing = direction;
            X = Mathf.Clamp(X + direction * 202 * dt, 15, BossLife > 0 ? Core.x - 68 : Route.Last.End - 15);
            if (Grounded) Y = Route.platforms[Support].Height(Time);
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
            Gliding = hold && !Grounded && vy > 90;
            if (Gliding) vy = 90;
            float floor = Y + vy * dt;
            Support = -1;
            for (int i = 0; i < Route.platforms.Length; i++)
            {
                Platform p = Route.platforms[i];
                if (Glass[i] > 0) Glass[i] = Mathf.Max(0, Glass[i] - dt);
                if (X < p.x - 7 || X > p.End + 7 || Broken(i)) continue;
                float surface = p.Height(Time);
                if (Y > Mathf.Max(surface, p.Height(Time - dt)) + .001f) continue;
                if (p.checkpoint && i > Checkpoint && X >= p.Post - 14)
                {
                    Checkpoint = i;
                    Hearts = 3;
                    Flash(new Vector2(p.Post, p.y - 53), true);
                    Notify("中继站已点亮  体力回满", Cue.Post);
                }
                if (vy >= 0 && floor >= surface)
                {
                    floor = surface;
                    Support = i;
                }
            }
            if (floor < 54) { floor = 54; vy = 0; }
            Y = floor;
            if (!Grounded) return;
            vy = 0;
            airJump = true;
            Gliding = false;
            Platform land = Route.platforms[Support];
            if (land.kind == "glass" && Glass[Support] == 0) Glass[Support] = 3.1f;
            if (land.kind == "spring")
            {
                vy = -560;
                grace = jumpBuffer = 0;
                Support = -1;
                Flash(new Vector2(X, Y), true);
                Sound?.Invoke(Cue.Spring);
            }
            if (land.kind == "thorn" && Mathf.Abs(X - land.Middle) < 32 && Shield <= 0) Damage(false);
        }

        public bool Broken(int index) => Glass[index] > 0 && Glass[index] <= 2;

        void Gather(Vector2 center)
        {
            for (int i = 0; i < Collected.Length; i++)
            {
                if (Collected[i] || (Route.gems[i] - center).sqrMagnitude > 26 * 26) continue;
                Collected[i] = true;
                Flash(Route.gems[i], true);
                if (++Gems % 6 == 0)
                {
                    Power = 6;
                    Notify("晶石充满  三向脉冲", Cue.Boost);
                }
                else Sound?.Invoke(Cue.Gem);
            }
            for (int i = 0; i < Route.mail.Length; i++)
            {
                if ((Mail & (1 << i)) != 0 || (Route.mail[i] - center).sqrMagnitude > 29 * 29) continue;
                Mail |= 1 << i;
                Hearts = Mathf.Min(3, Hearts + 1);
                Flash(Route.mail[i], true);
                Notify(Mail == 7 ? "本段信件已集齐" : "拾回漂流信", Cue.Letter);
            }
        }

        void Patrols(Vector2 center)
        {
            for (int i = 0; i < Cleared.Length; i++)
            {
                Drone drone = Route.drones[i];
                if (Cleared[i] || Mathf.Abs(drone.x - X) > 540) continue;
                Vector2 enemy = drone.At(Time);
                for (int j = Shots.Count - 1; j >= 0; j--)
                {
                    if (Shots[j].hostile) continue;
                    Vector2 gap = Shots[j].position - enemy;
                    if (Mathf.Abs(gap.x) > 24 || Mathf.Abs(gap.y) > 15) continue;
                    Shots.RemoveAt(j);
                    Cleared[i] = true;
                    Flash(enemy, false);
                    Sound?.Invoke(Cue.Crash);
                    break;
                }
                if (Cleared[i]) continue;
                if (drone.kind == 2 && Mathf.Abs(enemy.x - X) < 295 && (Sentinels[i] -= StepSeconds) <= 0)
                {
                    Sentinels[i] = 2.45f;
                    var velocity = (center - enemy).normalized * 127;
                    Shoot(enemy, velocity.x, velocity.y, true);
                }
                if (Shield <= 0 && Mathf.Abs(center.x - enemy.x) < 24 && Mathf.Abs(center.y - enemy.y) < 25)
                    Damage(false);
            }
        }

        void Guardian()
        {
            BossTime += StepSeconds;
            float previous = Warning;
            Warning -= StepSeconds;
            if (previous >= .52f && Warning < .52f) Sound?.Invoke(Cue.Warning);
            if (Warning > 0) return;
            int rank = Route.Guardian;
            bool enraged = BossLife * 2 <= MaxLife;
            Warning = 2.65f - rank * .23f - (enraged ? .38f : 0);
            float speed = -147 - rank * 17;
            Vector2 origin = new Vector2(Core.x - 32, Route.Last.y - 18);
            Shoot(origin, speed, 0, true);
            if (rank == 2 || (rank == 3 && volley % 2 == 0))
                Shoot(origin + Vector2.right * 60, speed, 0, true);
            if (rank == 3 && volley % 2 == 1)
                Shoot(origin + Vector2.up * -102, speed, 0, true);
            volley++;
        }

        void Shoot(Vector2 position, float vx, float vy, bool hostile)
        {
            Shots.Add(new Shot { position = position, velocity = new Vector2(vx, vy), hostile = hostile });
        }

        void AdvanceEffects(Vector2 center)
        {
            for (int i = Shots.Count - 1; i >= 0; --i)
            {
                Shot s = Shots[i];
                s.position += s.velocity * StepSeconds;
                if (Mathf.Abs(s.position.x - X) > 450 || s.position.y < -12 || s.position.y > 370)
                    Shots.RemoveAt(i);
                else if (s.hostile && Mathf.Abs(s.position.x - center.x) < 18 && Mathf.Abs(s.position.y - center.y) < 24)
                {
                    Shots.RemoveAt(i);
                    if (Shield <= 0) Damage(false);
                }
                else if (!s.hostile && InArena && Mathf.Abs(s.position.x - Core.x) < 39 && Mathf.Abs(s.position.y - Core.y) < 27)
                {
                    Shots.RemoveAt(i);
                    if (Armored || HitFlash > 0) continue;
                    HitFlash = .085f;
                    if (--BossLife == 0)
                    {
                        Flash(Core, true);
                        Shots.Clear();
                        Notify("航道开放  前往终点邮箱", Cue.Unlock);
                        break;
                    }
                }
                else Shots[i] = s;
            }
            for (int i = Bursts.Count - 1; i >= 0; --i)
            {
                Burst b = Bursts[i];
                b.life -= StepSeconds;
                if (b.life <= 0) Bursts.RemoveAt(i);
                else Bursts[i] = b;
            }
        }

        void Damage(bool fell)
        {
            Hits++;
            Sound?.Invoke(Cue.Hit);
            if (--Hearts <= 0) { State = Phase.Failed; return; }
            Shield = 1.65f;
            if (fell) Respawn();
        }

        void Respawn()
        {
            Platform p = Route.platforms[Checkpoint];
            X = Checkpoint == 0 ? 84 : p.Post;
            Y = p.y;
            Support = Checkpoint;
            vy = grace = jumpBuffer = 0;
            airJump = true;
            Gliding = false;
            Shots.Clear();
        }

        void Notify(string message, Cue cue)
        {
            Notice = message;
            NoticeTime = 1.4f;
            Sound?.Invoke(cue);
        }

        void Flash(Vector2 at, bool gold) => Bursts.Add(new Burst { position = at, life = .32f, gold = gold });
    }
}
