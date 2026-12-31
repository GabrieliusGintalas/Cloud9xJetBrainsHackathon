using UnityEngine;

namespace Flickstep
{
    /// <summary>Shared particles for hits and drops. Nothing here can block a shot.</summary>
    public class HitEffects : MonoBehaviour
    {
        [Tooltip("Cubes in the enemy color.")]
        public ParticleSystem shards;
        [Tooltip("Small bright flecks.")]
        public ParticleSystem sparks;
        [Tooltip("Used in turn, so one smash can finish while the next one starts.")]
        public TargetSmash[] smashes;
        public Material targetShards;

        int nextSmash;

        public void BodyShot(Vector3 point, Vector3 shotDirection)
        {
            Burst(sparks, point, -shotDirection, 7, 5f, 0.05f, 0.22f);
            Burst(shards, point, -shotDirection, 6, 4f, 0.09f, 0.35f);
        }

        /// <summary>The head goes off like a small bomb: bright flecks in every direction, and chunks behind them.</summary>
        public void Headshot(Vector3 point, Vector3 shotDirection)
        {
            Burst(sparks, point, Vector3.zero, 46, 13f, 0.1f, 0.3f);
            Burst(shards, point, -shotDirection * 0.4f, 26, 8.5f, 0.15f, 0.5f);
        }

        /// <summary>A few chips off a target that holds.</summary>
        public void Crack(Vector3 point, Vector3 shotDirection) => Burst(sparks, point, -shotDirection, 12, 5f, 0.08f, 0.3f);

        /// <summary>The whole figure breaks into cubes.</summary>
        public void Shatter(Vector3 feet, Vector3 shotDirection)
        {
            for (int i = 0; i < 28; i++)
            {
                Vector3 point = feet + new Vector3(Random.Range(-0.28f, 0.28f), Random.Range(0.1f, Enemy.HeadHeight), Random.Range(-0.2f, 0.2f));
                Burst(shards, point, shotDirection, 1, 4.5f, 0.17f, 0.5f);
            }
        }

        public void Impact(Vector3 point, Vector3 normal) => Burst(sparks, point, normal, 6, 3f, 0.04f, 0.2f);

        public void SmashTarget(Transform target, float radius, Ray shot, bool isFinish = false)
        {
            // The finish target hangs on a wall, so its pieces come back out instead of vanishing through it.
            if (isFinish) smashes[nextSmash].Play(target, radius, shot, targetShards, -9f, -2f);
            else smashes[nextSmash].Play(target, radius, shot, targetShards, 5f, 13f);
            nextSmash = (nextSmash + 1) % smashes.Length;
        }

        /// <summary>Removes the enemy's pieces, which would be in the player's face on landing.</summary>
        public void ClearParticles()
        {
            shards.Clear();
            sparks.Clear();
        }

        public void ClearAll()
        {
            ClearParticles();
            foreach (TargetSmash smash in smashes) smash.Stop();
        }

        static void Burst(ParticleSystem system, Vector3 point, Vector3 direction, int count, float speed, float size, float life)
        {
            for (int i = 0; i < count; i++)
            {
                system.Emit(new ParticleSystem.EmitParams
                {
                    position = point,
                    velocity = (direction + Random.insideUnitSphere * 1.1f + Vector3.up * 0.4f) * (speed * Random.Range(0.4f, 1f)),
                    startSize = size * Random.Range(0.6f, 1.2f),
                    startLifetime = life * Random.Range(0.7f, 1.2f),
                    rotation3D = Random.insideUnitSphere * 180f,
                    angularVelocity3D = Random.insideUnitSphere * 500f
                }, 1);
            }
        }
    }
}
