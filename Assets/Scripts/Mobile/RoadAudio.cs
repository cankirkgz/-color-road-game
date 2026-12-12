using UnityEngine;

namespace RenkYolu.Mobile
{
    internal sealed class RoadAudio
    {
        private readonly AudioSource source;
        private static readonly float[] Notes = { 392, 440, 523.25f, 587.33f, 659.25f, 784, 659.25f, 523.25f };
        private readonly AudioClip[] hops = new AudioClip[Notes.Length];
        private AudioClip tick, shard, clear, fail;

        internal RoadAudio(GameObject target)
        {
            source = target.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.volume = .36f;
        }

        internal bool Muted { set => source.mute = value; }

        internal void Select()
        {
            if (!source.mute)
                source.PlayOneShot(tick ??= Tone("Seçim", .065f, 420), .65f);
        }

        internal void Hop(int step = 0)
        {
            int i = step % hops.Length;
            if (!source.mute)
                source.PlayOneShot(hops[i] ??= Tone("Zıplama " + i, .145f, Notes[i]), .67f);
        }

        internal void Shard()
        {
            if (!source.mute)
                source.PlayOneShot(shard ??= Tone("Kristal", .20f, 630, 880));
        }

        internal void Result(bool won)
        {
            if (source.mute)
                return;
            if (won)
                source.PlayOneShot(clear ??= Tone("Başarı", .40f, 440, 550, 660, 880));
            else
                source.PlayOneShot(fail ??= Tone("Tekrar", .26f, 310, 210));
        }

        private static AudioClip Tone(string title, float duration, params float[] notes)
        {
            const int rate = 22050;
            var samples = new float[Mathf.CeilToInt(rate * duration)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i * notes.Length / (float)samples.Length;
                int index = (int)t;
                float phase = t - index;
                float time = phase * duration / notes.Length;
                float wave = 2 * Mathf.PI * notes[index] * time;
                float envelope = Mathf.Min(1, phase * 15) * Mathf.Pow(1 - phase, 1.65f);
                samples[i] = (Mathf.Sin(wave) * .6f + Mathf.Sin(wave * 2) * .10f) * envelope;
            }

            AudioClip clip = AudioClip.Create(title, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
