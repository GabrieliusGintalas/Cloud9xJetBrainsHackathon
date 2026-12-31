using UnityEngine;

namespace Flickstep
{
    /// <summary>A light idle, side-step and flinch, posed straight on the bones.</summary>
    public class EnemyPose : MonoBehaviour
    {
        public enum Bone { Spine, Head, LeftArm, RightArm, LeftForearm, RightForearm, LeftLeg, RightLeg }

        const float FlinchTime = 0.18f;

        [Tooltip("In the same order as the Bone enum.")]
        public Transform[] bones;
        [Tooltip("Each bone's T-pose rotation, relative to this object.")]
        public Quaternion[] rest;
        [Tooltip("Keeps a crowd from breathing in step.")]
        public float phase;

        /// <summary>World-space side-step velocity. Zero while standing still.</summary>
        public Vector3 Velocity { get; set; }

        float flinch;

        public void Flinch() => flinch = 1f;

        void OnEnable() => flinch = 0f;

        void LateUpdate()
        {
            flinch = Mathf.Max(0f, flinch - Time.deltaTime / FlinchTime);
            Apply(Time.time + phase);
        }

        public void Apply(float time)
        {
            float breath = Mathf.Sin(time * 2.1f);
            float sway = Mathf.Sin(time * 1.3f);
            float side = transform.InverseTransformDirection(Velocity).x;
            float step = Mathf.Sin(time * 11f) * Mathf.Clamp01(Mathf.Abs(side));
            float lean = -Mathf.Clamp(side, -1f, 1f) * 4f;

            Rotate(Bone.Spine, breath * 1.2f - flinch * 16f, sway * 2f, lean + sway * 0.8f);
            Rotate(Bone.Head, -flinch * 10f, sway * 5f, 0f);
            // From the T-pose, about 75 degrees brings the arms down to the sides.
            Rotate(Bone.LeftArm, -4f - breath * 2f, 0f, 74f + breath * 1.5f - step * 6f);
            Rotate(Bone.RightArm, -4f - breath * 2f, 0f, -74f - breath * 1.5f - step * 6f);
            Rotate(Bone.LeftForearm, -16f - breath * 2f, 0f, 78f);
            Rotate(Bone.RightForearm, -16f - breath * 2f, 0f, -78f);
            Rotate(Bone.LeftLeg, 0f, 0f, -4f + step * 14f);
            Rotate(Bone.RightLeg, 0f, 0f, 4f - step * 14f);
        }

        void Rotate(Bone bone, float x, float y, float z)
        {
            int i = (int)bone;
            bones[i].rotation = transform.rotation * Quaternion.Euler(x, y, z) * rest[i];
        }
    }
}
