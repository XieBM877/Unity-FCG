using System;
using UnityEngine;

namespace FCG.SkyRelay
{
    public sealed class ChipAudio : IDisposable
    {
        const string MuteKey = "FCG.SkyRelay.Mute";
        const int Rate = 24000;
        readonly AudioSource source, music;
        readonly AudioClip[] clips = new AudioClip[Enum.GetValues(typeof(Cue)).Length];
        readonly AudioClip[] songs = new AudioClip[4];
        int playing = -1;
        public bool Muted => source.mute;

        public ChipAudio(GameObject owner)
        {
            source = owner.AddComponent<AudioSource>();
            music = owner.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            source.playOnAwake = false;
            music.mute = source.mute = PlayerPrefs.GetInt(MuteKey) != 0;
            Make(Cue.Jump, .045f, 262, 392, 523);
            Make(Cue.Pulse, .021f, 740, 494, 247);
            Make(Cue.Gem, .055f, 988, 1319);
            Make(Cue.Hit, .08f, 247, 185, 98);
            Make(Cue.Crash, .04f, 196, 130, 82);
            Make(Cue.Post, .07f, 659, 784, 988);
            Make(Cue.Delivery, .12f, 523, 659, 784, 1047, 784, 1047, 1319);
            Make(Cue.Confirm, .055f, 440, 659);
            Make(Cue.Letter, .07f, 523, 784, 1047, 1568);
            Make(Cue.Boost, .055f, 392, 523, 659, 784, 1047);
            Make(Cue.Spring, .04f, 220, 330, 494, 740, 1109);
            Make(Cue.Warning, .07f, 185, 370, 185);
            Make(Cue.Unlock, .095f, 330, 494, 659, 740, 988, 1319);
            // Sixteenth-note chip patterns. Zero is a rest; pitches are MIDI notes.
            songs[0] = Song(128, new[]{48,43,45,41,48,43,41,43}, new[]{76,0,79,81,0,79,76,72, 74,0,71,74,79,0,76,74, 72,76,81,0,83,81,79,76, 77,0,76,72,74,0,0,0});
            songs[1] = Song(108, new[]{45,41,48,43,45,41,38,40}, new[]{69,0,76,0,79,76,0,72, 69,0,72,0,76,0,74,72, 67,0,72,76,0,79,0,76, 74,71,67,0,71,0,0,0});
            songs[2] = Song(138, new[]{38,46,41,48,38,46,43,45}, new[]{74,77,0,81,84,0,81,77, 70,74,77,0,82,81,77,74, 72,77,81,84,0,81,77,0, 79,76,72,0,76,0,79,81});
            songs[3] = Song(164, new[]{40,40,36,38,40,40,43,35}, new[]{64,71,64,0,67,71,76,0, 64,71,64,67,76,79,78,76, 72,0,67,72,76,0,72,67, 74,69,66,69,74,76,78,0});
        }

        static AudioClip Song(int bpm, int[] bass, int[] tune)
        {
            int beat = Rate * 30 / bpm;
            float[] data = new float[bass.Length * 8 * beat];
            for (int i = 0; i < bass.Length * 8; i++)
            {
                int note = tune[i % tune.Length];
                float high = 440 * Mathf.Pow(2, (note - 69) / 12f) / Rate;
                float low = 440 * Mathf.Pow(2, (bass[i / 8] - 69 + (i % 4 == 3 ? 7 : 0)) / 12f) / Rate;
                for (int j = 0; j < beat; j++)
                {
                    float pos = j / (float)beat;
                    float envelope = Mathf.Min(1, pos * 28) * (1 - pos);
                    float lead = note == 0 ? 0 : (j * high % 1 < .33f ? .068f : -.034f);
                    float root = (Mathf.Abs(j * low % 1 - .5f) - .25f) * (i % 2 == 0 ? .35f : .1f);
                    float kick = i % 4 == 0 && pos < .36f ? .12f * Mathf.Sin(118 * pos - 86 * pos * pos) * (1 - pos / .36f) : 0;
                    data[i * beat + j] = (lead + root + kick) * envelope;
                }
            }
            var clip = AudioClip.Create("Relay " + bpm, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void Score(int index, bool quiet)
        {
            music.volume = quiet ? .12f : .48f;
            if (playing == index) return;
            playing = index;
            music.clip = songs[index];
            music.Play();
        }

        void Make(Cue cue, float seconds, params int[] notes)
        {
            int length = Mathf.RoundToInt(seconds * Rate);
            var samples = new float[length * notes.Length];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (i % length) / (float)length;
                float phase = (i % length) * notes[i / length] * (2 * Mathf.PI / Rate);
                samples[i] = (.13f * Mathf.Sin(phase) + .035f * Mathf.Sin(3 * phase)) * Mathf.Min(t * 14, 1 - t);
            }
            var clip = AudioClip.Create(cue.ToString(), samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            clips[(int)cue] = clip;
        }

        public void Play(Cue cue) => source.PlayOneShot(clips[(int)cue], cue == Cue.Pulse ? .38f : 1);
        public void Toggle()
        {
            music.mute = source.mute = !source.mute;
            PlayerPrefs.SetInt(MuteKey, source.mute ? 1 : 0);
            PlayerPrefs.Save();
            if (!source.mute) Play(Cue.Confirm);
        }
        public void Dispose()
        {
            foreach (var clip in clips) UnityEngine.Object.Destroy(clip);
            foreach (var song in songs) UnityEngine.Object.Destroy(song);
        }
    }
}
