using System;
using UnityEngine;

namespace FCG.SkyRelay
{
    [Serializable]
    public sealed class RelayPoint
    {
        public int platform, mail, hits;
        public bool[] gems, drones;

        public bool Fits(Route r) => platform > 0 && platform < r.platforms.Length && r.platforms[platform].checkpoint
            && gems?.Length == r.gems.Length && drones?.Length == r.drones.Length && mail >= 0 && mail < 8;

        public static RelayPoint Capture(Flight run) => new RelayPoint {
            platform = run.Checkpoint, mail = run.Mail, hits = run.Hits,
            gems = (bool[])run.Collected.Clone(), drones = (bool[])run.Cleared.Clone()
        };
    }

    [Serializable]
    public sealed class Postmark
    {
        public bool delivered, flawless;
        public int letters, bestGems;
        public RelayPoint relay;
        public int Medals => (delivered ? 1 : 0) + (letters == 7 ? 1 : 0) + (flawless ? 1 : 0);
        public int Count => (letters & 1) + ((letters >> 1) & 1) + ((letters >> 2) & 1);
    }

    [Serializable]
    public sealed class Postbook
    {
        const string Key = "FCG.SkyRelay.Campaign.1";
        public Postmark[] stages;
        public int current;
        public int Unlocked
        {
            get
            {
                int i = 0;
                while (i + 1 < stages.Length && stages[i].delivered) i++;
                return i;
            }
        }
        public bool Finished => stages[stages.Length - 1].delivered;
        public int Letters { get { int sum = 0; foreach (var s in stages) sum += s.Count; return sum; } }
        public int Medals { get { int sum = 0; foreach (var s in stages) sum += s.Medals; return sum; } }
        public bool Bonus => Finished && Letters == stages.Length * 3;

        public static Postbook Load(int count) => Read(PlayerPrefs.GetString(Key, ""), count);

        public static Postbook Read(string json, int count)
        {
            Postbook book = null;
            if (!string.IsNullOrEmpty(json))
            {
                try { book = JsonUtility.FromJson<Postbook>(json); }
                catch (ArgumentException) { Debug.LogWarning("Unreadable postbook. Starting at Windport."); }
            }
            book ??= new Postbook();
            Array.Resize(ref book.stages, count);
            for (int i = 0; i < count; i++) book.stages[i] ??= new Postmark();
            book.current = Mathf.Clamp(book.current, 0, book.Unlocked);
            return book;
        }

        public void Deliver(int i, Flight run)
        {
            Postmark stamp = stages[i];
            stamp.delivered = true;
            stamp.flawless |= run.Hits == 0;
            stamp.letters |= run.Mail;
            stamp.bestGems = Mathf.Max(stamp.bestGems, run.Gems);
            stamp.relay = null;
            current = Unlocked;
        }

        public void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }
}
