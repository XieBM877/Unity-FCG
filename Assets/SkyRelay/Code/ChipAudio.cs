using System;
using UnityEngine;

namespace FCG.SkyRelay
{
    public sealed class ChipAudio : IDisposable
    {
        const string MuteKey = "FCG.SkyRelay.Mute";
        const int Rate = 24000;
        readonly AudioSource source;
        readonly AudioClip[] clips = new AudioClip[8];
        public bool Muted => source.mute;

        public ChipAudio(GameObject owner)
        {
            source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.mute = PlayerPrefs.GetInt(MuteKey) != 0;
            Make(Cue.Jump, .045f, 262, 392, 523);
            Make(Cue.Pulse, .021f, 740, 494, 247);
            Make(Cue.Gem, .055f, 988, 1319);
            Make(Cue.Hit, .08f, 247, 185, 98);
            Make(Cue.Crash, .04f, 196, 130, 82);
            Make(Cue.Post, .07f, 659, 784, 988);
            Make(Cue.Delivery, .12f, 523, 659, 784, 1047, 784, 1047, 1319);
            Make(Cue.Confirm, .055f, 440, 659);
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
            source.mute = !source.mute;
            PlayerPrefs.SetInt(MuteKey, source.mute ? 1 : 0);
            if (!source.mute) Play(Cue.Confirm);
        }
        public void Dispose()
        {
            foreach (var clip in clips) UnityEngine.Object.Destroy(clip);
        }
    }
}
