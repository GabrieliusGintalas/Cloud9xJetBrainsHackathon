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
        AudioClip ping, thud, pop, miss, whoosh, roar;
        int chain;

        void Awake()
        {
            pitched = CreateSource();
            plain = CreateSource();
            var random = new System.Random(1);
            float Noise() => (float)random.NextDouble() * 2f - 1f;
            float Tone(float frequency, float t) => Mathf.Sin(2f * Mathf.PI * frequency * t);

            ping = Clip("Ping", 0.35f, t => (Tone(880f, t) + 0.4f * Tone(2217f, t)) * Mathf.Exp(-14f * t) * 0.5f);
            thud = Clip("Thud", 0.18f, t => Tone(130f - 200f * t, t) * Mathf.Exp(-22f * t) * 0.9f);
            pop = Clip("Pop", 0.12f, t => Tone(500f + 3000f * t, t) * Mathf.Exp(-30f * t) * 0.5f);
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

        /// <summary>Climbs a semitone with every headshot in a row.</summary>
        public void Headshot()
        {
            pitched.pitch = Mathf.Pow(2f, Mathf.Min(chain++, MaxChainSteps) / 12f);
            pitched.PlayOneShot(ping, volume);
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

        public void Zip()
        {
            plain.PlayOneShot(pop, volume);
            plain.PlayOneShot(whoosh, volume);
        }

        public void Finish() => plain.PlayOneShot(roar, volume);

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
