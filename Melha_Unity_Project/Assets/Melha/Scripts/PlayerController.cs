using UnityEngine;

namespace Melha
{
    /// <summary>The little grain of salt. Moves relative to the camera, jumps, shrinks when hurt.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public Transform visual;
        public float speed = 7.5f;
        public float acceleration = 55f;
        public float jumpSpeed = 11f;
        public float gravity = 26f;
        public float turnSpeed = 14f;
        public float killY = -25f;
        public AudioSource sizzle;

        [HideInInspector] public Vector3 pull;   // set every frame by hazards like the blender

        CharacterController cc;
        Vector3 velocity, knock;
        float coyote, jumpBuffer, squash, celebrateT, dissolveT = -1f;
        bool wasGrounded;
        HotSurface hotThisFrame;
        float hotTimer;
        Renderer[] rends;
        Vector3 baseScale;
        Quaternion visualRot = Quaternion.identity, baseRot;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            rends = visual.GetComponentsInChildren<Renderer>();
            baseScale = visual.localScale;
            baseRot = Quaternion.Euler(0f, 180f, 0f) * visual.rotation;   // the Blender face looks backwards
        }

        void Update()
        {
            var gm = GameManager.I;
            float dt = Time.deltaTime;

            if (dissolveT >= 0f) { DoDissolve(dt); return; }

            bool playing = gm != null && gm.State == GameState.Playing;
            Vector3 wish = Vector3.zero;
            if (playing)
            {
                Vector2 mv = Inputs.Move();
                float yaw = gm.cam ? gm.cam.Yaw : 0f;
                Quaternion q = Quaternion.Euler(0f, yaw, 0f);
                wish = q * new Vector3(mv.x, 0f, mv.y);
                if (Inputs.Jump()) jumpBuffer = 0.15f;
            }

            bool grounded = cc.isGrounded;
            coyote = grounded ? 0.12f : coyote - dt;
            jumpBuffer -= dt;

            Vector3 horiz = new Vector3(velocity.x, 0f, velocity.z);
            horiz = Vector3.MoveTowards(horiz, wish * speed, acceleration * dt);
            velocity.x = horiz.x; velocity.z = horiz.z;

            if (grounded && velocity.y < 0f) velocity.y = -2f;
            if (jumpBuffer > 0f && coyote > 0f)
            {
                velocity.y = jumpSpeed; jumpBuffer = 0f; coyote = 0f; squash = -0.35f;
                if (gm) gm.Play(gm.clipJump, 0.55f);
            }
            velocity.y -= gravity * dt;

            hotThisFrame = null;
            cc.Move((velocity + knock + pull) * dt);
            pull = Vector3.zero;
            knock = Vector3.Lerp(knock, Vector3.zero, 5f * dt);

            if (!wasGrounded && cc.isGrounded) squash = 0.3f;
            wasGrounded = cc.isGrounded;
            if ((cc.collisionFlags & CollisionFlags.Above) != 0 && velocity.y > 0f) velocity.y = 0f;

            // hot pan
            if (hotThisFrame != null)
            {
                hotTimer = 0.15f;
                if (playing) gm.Damage(hotThisFrame.damagePerSecond * dt, "You got fried in the pan!", true);
                if (Random.value < 0.25f) FX.Burst(transform.position + Vector3.up * 0.2f, new Color(1f, 0.6f, 0.2f), 2, 2f, 0.25f, 0.5f, -0.3f);
            }
            else hotTimer -= dt;
            if (sizzle)
            {
                bool on = hotTimer > 0f && playing;
                if (on && !sizzle.isPlaying) sizzle.Play();
                else if (!on && sizzle.isPlaying) sizzle.Stop();
            }

            // visuals: face the movement, squash & stretch, shrink with salt
            if (wish.sqrMagnitude > 0.01f)
                visualRot = Quaternion.Slerp(visualRot, Quaternion.LookRotation(wish), turnSpeed * dt);
            if (celebrateT > 0f) { celebrateT -= dt; visualRot *= Quaternion.Euler(0f, 720f * dt, 0f); }
            visual.rotation = visualRot * baseRot;

            squash = Mathf.Lerp(squash, 0f, 10f * dt);
            float size = gm ? Mathf.Lerp(0.55f, 1f, gm.Salt / gm.maxSalt) : 1f;
            float idle = playing ? 0f : Mathf.Sin(Time.time * 3f) * 0.04f;
            visual.localScale = Vector3.Scale(baseScale * size,
                new Vector3(1f + squash * 0.5f, 1f - squash + idle, 1f + squash * 0.5f));

            bool blink = gm && gm.Invulnerable && Mathf.Repeat(Time.time * 12f, 1f) > 0.5f;
            foreach (var r in rends) if (r) r.enabled = !blink;

            if (playing && transform.position.y < killY) gm.Lose("You fell off the table!");
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.normal.y < 0.5f) return;
            var hs = hit.collider.GetComponentInParent<HotSurface>();
            if (hs) hotThisFrame = hs;
        }

        public void Push(Vector3 v) { knock += v; }

        public void OnHit() { squash = 0.45f; }

        public void Celebrate()
        {
            celebrateT = 2.5f;
            velocity.y = jumpSpeed;
            FX.Burst(transform.position + Vector3.up, new Color(1f, 0.9f, 0.5f), 40, 7f, 0.35f, 1.2f, 0.6f);
        }

        public void Dissolve()
        {
            dissolveT = 0f;
            FX.Burst(transform.position + Vector3.up * 0.5f, Color.white, 45, 4f, 0.3f, 1.4f, 0.8f);
            if (sizzle) sizzle.Stop();
        }

        void DoDissolve(float dt)
        {
            dissolveT += dt;
            float k = Mathf.Clamp01(1f - dissolveT / 1.2f);
            visual.localScale = baseScale * 0.55f * k;
            if (Random.value < 0.5f && k > 0f)
                FX.Burst(transform.position + Vector3.up * 0.3f, new Color(0.9f, 0.95f, 1f), 2, 1.5f, 0.2f, 0.8f, -0.2f);
        }
    }
}
