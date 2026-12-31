using UnityEngine;

namespace Flickstep
{
    /// <summary>The first-person pistol. Purely visual: shots always go to the center of the screen.</summary>
    public class Weapon : MonoBehaviour
    {
        const float FlashTime = 0.04f;
        const float TracerTime = 0.07f;
        const float RaiseTime = 0.25f;

        public PlayerController player;
        public Transform model;
        public Transform slide;
        public Transform muzzle;
        public Transform ejectionPort;
        public Transform flash;
        public LineRenderer tracer;
        public ParticleSystem casings;
        [Min(0f)] public float slideTravel = 0.045f;

        Vector3 slideHome;
        float recoil, slideBack, stagger, raise;
        float flashLeft, tracerLeft;
        Vector2 sway;
        Quaternion lastLook;

        void Awake()
        {
            slideHome = slide.localPosition;
            flash.gameObject.SetActive(false);
            tracer.enabled = false;
            Raise();
        }

        /// <summary>Brings the gun up from below, at the start of a run.</summary>
        public void Raise()
        {
            raise = 1f;
            recoil = slideBack = stagger = 0f;
            lastLook = player.transform.rotation;
        }

        public void Fire(Vector3 end)
        {
            recoil = Mathf.Min(recoil + 1f, 1.3f);
            slideBack = 1f;
            flashLeft = FlashTime;
            flash.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 90f));
            flash.localScale = Vector3.one * Random.Range(0.8f, 1.2f);

            tracerLeft = TracerTime;
            tracer.SetPosition(0, muzzle.position);
            tracer.SetPosition(1, end);

            casings.Emit(new ParticleSystem.EmitParams
            {
                position = ejectionPort.position,
                velocity = player.transform.TransformDirection(Random.Range(1.2f, 1.8f), Random.Range(1.2f, 1.8f), Random.Range(-0.4f, 0.1f)),
                rotation3D = Random.insideUnitSphere * 180f,
                angularVelocity3D = Random.insideUnitSphere * 900f
            }, 1);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            recoil *= Mathf.Exp(-13f * dt);
            raise = Mathf.MoveTowards(raise, 0f, dt / RaiseTime);
            // During the miss delay the slide stays locked back and the gun tips over, so the wait can be read off the gun.
            bool locked = player.IsMissDelayed;
            stagger = Mathf.MoveTowards(stagger, locked ? 1f : 0f, dt * (locked ? 10f : 14f));
            if (!locked) slideBack = Mathf.MoveTowards(slideBack, 0f, dt * 11f);
            float zip = player.IsZipping ? 1f : 0f;

            slide.localPosition = slideHome + Vector3.back * (slideBack * slideTravel);
            Sway(dt);

            float lowered = raise * raise;
            model.localPosition = new Vector3(sway.x * 0.0012f, recoil * 0.014f - stagger * 0.02f - lowered * 0.25f - sway.y * 0.0012f,
                -recoil * 0.06f - zip * 0.03f);
            model.localRotation = Quaternion.Euler(-recoil * 12f + stagger * 7f + lowered * 50f + sway.y * 0.25f, sway.x * 0.25f, stagger * 16f + recoil * 2f);

            flashLeft -= dt;
            flash.gameObject.SetActive(flashLeft > 0f);
            tracerLeft -= dt;
            tracer.enabled = tracerLeft > 0f;
            tracer.widthMultiplier = 0.03f * Mathf.Clamp01(tracerLeft / TracerTime);
        }

        /// <summary>The gun trails slightly behind fast turns.</summary>
        void Sway(float dt)
        {
            Quaternion look = player.transform.rotation;
            Vector3 turn = (Quaternion.Inverse(lastLook) * look).eulerAngles;
            lastLook = look;
            var target = new Vector2(-Mathf.DeltaAngle(0f, turn.y), -Mathf.DeltaAngle(0f, turn.x));
            sway = Vector2.ClampMagnitude(sway + target * 0.35f, 14f) * Mathf.Exp(-14f * dt);
        }
    }
}
