using System;
using UnityEngine;

namespace Flickstep
{
    /// <summary>Original placeholder sounds, synthesized at startup so there are no licenses to track.</summary>
    public class GameAudio : MonoBehaviour
    {
        const int SampleRate = 44100;
        const int MaxChainSteps = 12;

        [Range(0f, 1f)] public float volume = 0.5f;

        AudioSource pitched, plain;
        AudioClip shot, ping, thud, chime, smash, miss, whoosh, roar, blast, crack;
        int chain;

        void Awake()
        {
            pitched = CreateSource();
            plain = CreateSource();
            var random = new System.Random(1);
            float Noise() => (float)random.NextDouble() * 2f - 1f;
            float Tone(float frequency, float t) => Mathf.Sin(2f * Mathf.PI * frequency * t);

            ping = Clip("Ping", 0.35f, t => (Tone(880f, t) + 0.4f * Tone(2217f, t)) * Mathf.Exp(-14f * t) * 0.5f);
            float body = 0f;
            shot = Clip("Shot", 0.3f, t =>
            {
                float crack = Noise();
                body += (crack - body) * 0.25f;
                return crack * Mathf.Exp(-90f * t) * 0.7f + body * Mathf.Exp(-22f * t) * 1.1f + Tone(120f - 160f * t, t) * Mathf.Exp(-26f * t) * 0.8f;
            });
            float rumble = 0f;
            blast = Clip("Blast", 0.45f, t =>
            {
                float noise = Noise();
                rumble += (noise - rumble) * 0.12f;
                return Tone(95f - 90f * t, t) * Mathf.Exp(-13f * t) * 0.9f + rumble * Mathf.Exp(-9f * t) * 1.5f + noise * Mathf.Exp(-70f * t) * 0.35f;
            });
            crack = Clip("Crack", 0.12f, t => (Noise() * 0.5f + Tone(2600f, t) * 0.25f) * Mathf.Exp(-45f * t) + Tone(300f, t) * Mathf.Exp(-40f * t) * 0.5f);
            thud = Clip("Thud", 0.18f, t => Tone(130f - 200f * t, t) * Mathf.Exp(-22f * t) * 0.9f);
            chime = Clip("Chime", 0.4f, t => (Tone(1318f, t) + Tone(t < 0.06f ? 1318f : 1976f, t)) * Mathf.Exp(-11f * t) * 0.3f);
            float previous = 0f;
            smash = Clip("Smash", 0.45f, t =>
            {
                float noise = Noise();
                float hiss = noise - previous;
                previous = noise;
                float tinkle = Tone(3150f, t) * Mathf.Exp(-16f * t) + Tone(4230f, t) * Mathf.Exp(-11f * Mathf.Abs(t - 0.05f)) + Tone(5480f, t) * Mathf.Exp(-13f * Mathf.Abs(t - 0.1f));
                return hiss * Mathf.Exp(-24f * t) * 0.7f + tinkle * Mathf.Exp(-6f * t) * 0.13f + Tone(210f, t) * Mathf.Exp(-34f * t) * 0.6f;
            });
            miss = Clip("Miss", 0.08f, t => Noise() * Mathf.Exp(-60f * t) * 0.3f);

            float smooth = 0f;
            whoosh = Clip("Whoosh", 0.25f, t =>
            {
                smooth += (Noise() - smooth) * Mathf.Lerp(0.35f, 0.03f, t / 0.25f);
                return smooth * Mathf.Sin(Mathf.PI * t / 0.25f) * 0.9f;
            });
            float crowd = 0f;
            roar = Clip("Roar", 2.5f, t =>
            {
                crowd += (Noise() - crowd) * 0.09f;
                float swell = Mathf.Clamp01(t * 5f) * Mathf.Clamp01((2.5f - t) / 1.8f);
                return crowd * swell * (1.6f + 0.4f * Tone(7f, t));
            });
        }

        public void ResetChain() => chain = 0;

        /// <summary>A deep blast under a ping that climbs a semitone with every headshot in a row.</summary>
        public void Headshot()
        {
            pitched.pitch = Mathf.Pow(2f, Mathf.Min(chain++, MaxChainSteps) / 12f);
            pitched.PlayOneShot(ping, volume);
            plain.PlayOneShot(blast, volume);
        }

        public void BodyShot()
        {
            chain = 0;
            plain.PlayOneShot(thud, volume);
        }

        public void Crack() => plain.PlayOneShot(crack, volume);

        public void Miss()
        {
            chain = 0;
            plain.PlayOneShot(miss, volume);
        }

        public void Shot() => plain.PlayOneShot(shot, volume * 0.6f);

        public void Zip(bool bullseye)
        {
            plain.PlayOneShot(smash, volume);
            if (bullseye) plain.PlayOneShot(chime, volume);
            plain.PlayOneShot(whoosh, volume);
        }

        public void Finish()
        {
            plain.PlayOneShot(smash, volume);
            plain.PlayOneShot(roar, volume);
        }

        AudioSource CreateSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            return source;
        }

        static AudioClip Clip(string name, float seconds, Func<float, float> wave)
        {
            var data = new float[(int)(seconds * SampleRate)];
            for (int i = 0; i < data.Length; i++)
                data[i] = Mathf.Clamp(wave(i / (float)SampleRate), -1f, 1f);
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
