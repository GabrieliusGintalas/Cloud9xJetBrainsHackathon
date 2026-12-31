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
        AudioClip shot, ping, thud, chime, smash, miss, whoosh, roar, blast, tick;
        AudioClip[] fanfares;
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
            tick = Clip("Tick", 0.04f, t => Tone(1500f, t) * Mathf.Exp(-120f * t) * 0.35f);
            // One for each tier of Celebration, each longer and higher than the one before.
            float[] notes = { 523f, 659f, 784f, 1047f, 1319f, 1568f };
            fanfares = new AudioClip[4];
            for (int tier = 1; tier < fanfares.Length; tier++)
            {
                int count = tier + 3 - (tier == 1 ? 1 : 0);
                fanfares[tier] = Clip($"Fanfare {tier}", count * 0.09f + 1.1f, t =>
                {
                    float sum = 0f;
                    for (int i = 0; i < count; i++)
                    {
                        float since = t - i * 0.09f;
                        if (since > 0f) sum += (Tone(notes[i], since) + 0.35f * Tone(notes[i] * 2f, since) + 0.15f * Tone(notes[i] * 3f, since)) * Mathf.Exp(-3.2f * since);
                    }
                    return sum * 0.2f;
                });
            }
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

        /// <summary>One step of the rolling rank.</summary>
        public void Tick(float progress)
        {
            pitched.pitch = Mathf.Lerp(0.8f, 1.6f, progress);
            pitched.PlayOneShot(tick, volume);
        }

        /// <param name="tier">1 for the top ten, 2 for the top five, 3 for the best time.</param>
        public void Celebrate(int tier)
        {
            plain.PlayOneShot(blast, volume);
            plain.PlayOneShot(fanfares[tier], volume);
            if (tier > 1) plain.PlayOneShot(roar, volume);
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
