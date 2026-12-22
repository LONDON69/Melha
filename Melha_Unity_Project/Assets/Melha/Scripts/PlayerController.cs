using UnityEngine;

namespace Melha
{
    /// <summary>The grain of salt: run, jump, double jump, bounce, stomp, ride platforms.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public Transform visual, shadow;
        public TrailRenderer trail;
        public float speed = 9f, acceleration = 75f, airAcceleration = 48f;
        public float jumpSpeed = 11.5f, doubleJumpSpeed = 10f, gravity = 26f, fallGravity = 34f, turnSpeed = 16f;
        public AudioSource sizzle;

        [HideInInspector] public Vector3 pull;      // set every frame by the blender
        public bool Grounded { get; private set; }
        public float VelocityY => velocity.y;
        public int Bounces { get; private set; }

        CharacterController cc;
        Vector3 velocity, knock;
        float coyote, jumpBuffer, squash, celebrateT, dissolveT = -1f, hotTimer, flip, dust;
        bool canDouble, launched, wasGrounded;
        MovingPlatform ride; HotSurface hot;
        Renderer[] rends; Vector3 baseScale; Quaternion visualRot = Quaternion.identity, baseRot;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            rends = visual.GetComponentsInChildren<Renderer>();
            baseScale = visual.localScale;
            baseRot = Quaternion.Euler(0f, 180f, 0f) * visual.rotation;   // the Blender face looks backwards
        }

        void Update()
        {
            var gm = GameManager.I; float dt = Time.deltaTime;
            if (dt <= 0f || !gm) return;
            if (dissolveT >= 0f) { DoDissolve(dt); return; }

            bool playing = gm.State == GameState.Playing;
            Vector3 wish = Vector3.zero;
            if (playing)
            {
                Vector2 mv = Inputs.Move();
                wish = new Vector3(mv.x, 0f, mv.y);
                if (Inputs.Jump()) jumpBuffer = 0.14f;
            }

            coyote = Grounded ? 0.12f : coyote - dt;
            if (Grounded) { canDouble = true; launched = false; }
            jumpBuffer -= dt;

            Vector3 h = Vector3.MoveTowards(new Vector3(velocity.x, 0f, velocity.z), wish * speed, (Grounded ? acceleration : airAcceleration) * dt);
            velocity.x = h.x; velocity.z = h.z;
            if (Grounded && velocity.y < 0f) velocity.y = -3f;

            if (jumpBuffer > 0f && coyote > 0f)
            {
                velocity.y = jumpSpeed; jumpBuffer = coyote = 0f; squash = -0.35f; ride = null;
                gm.Play(gm.clipJump, 0.5f); Dust(8);
            }
            else if (jumpBuffer > 0f && canDouble && !Grounded)
            {
                velocity.y = doubleJumpSpeed; jumpBuffer = 0f; canDouble = false; launched = false; squash = -0.3f; flip = 1f;
                gm.Play(gm.clipDouble, 0.6f);
                FX.Burst(transform.position, new Color(0.85f, 0.95f, 1f), 14, 4f, 0.28f, 0.45f, 0.2f);
            }
            bool cut = velocity.y > 0f && !launched && playing && !Inputs.JumpHeld();   // short tap = small hop
            velocity.y -= (velocity.y < 0f ? fallGravity : cut ? gravity * 2.1f : gravity) * dt;
            velocity.y = Mathf.Max(velocity.y, -28f);

            Physics.SyncTransforms();                    // platforms moved earlier this frame
            if (ride && Grounded) cc.Move(ride.Delta);
            hot = null; ride = null;
            cc.Move((velocity + knock + pull) * dt);
            pull = Vector3.zero;
            knock = Vector3.Lerp(knock, Vector3.zero, 5f * dt);
            Grounded = cc.isGrounded;
            if (!wasGrounded && Grounded) { squash = 0.32f; Dust(10); }
            wasGrounded = Grounded;
            if ((cc.collisionFlags & CollisionFlags.Above) != 0 && velocity.y > 0f) velocity.y = 0f;

            if (hot)
            {
                hotTimer = 0.15f;
                if (playing) gm.Damage(hot.damagePerSecond * dt, "Fried on the hot plate!", true);
                if (Random.value < 0.3f) FX.Burst(transform.position + Vector3.up * 0.2f, new Color(1f, 0.6f, 0.2f), 2, 2f, 0.25f, 0.5f, -0.3f);
            }
            else hotTimer -= dt;
            if (sizzle)
            {
                bool on = hotTimer > 0f && playing && SaveData.Sound;
                if (on && !sizzle.isPlaying) sizzle.Play(); else if (!on && sizzle.isPlaying) sizzle.Stop();
            }

            // running dust, facing, squash & stretch, wobble, flip, size = salt left
            if (Grounded && wish.sqrMagnitude > 0.2f && (dust -= dt) < 0f) { dust = 0.13f; Dust(2); }
            if (wish.sqrMagnitude > 0.01f) visualRot = Quaternion.Slerp(visualRot, Quaternion.LookRotation(wish), turnSpeed * dt);
            if (celebrateT > 0f) { celebrateT -= dt; visualRot = Quaternion.Slerp(visualRot, Quaternion.LookRotation(Vector3.back), 6f * dt); if (Grounded && celebrateT > 0.4f) { velocity.y = 8f; squash = -0.3f; } }
            flip = Mathf.MoveTowards(flip, 0f, dt * 2.4f);
            float lean = Grounded ? h.magnitude / speed * 9f : 0f, hop = Grounded ? Mathf.Abs(Mathf.Sin(Time.time * 15f)) * 0.12f * h.magnitude / speed : 0f;
            float size = Mathf.Lerp(0.6f, 1f, gm.Salt / gm.maxSalt);
            visual.rotation = visualRot * Quaternion.Euler(lean + (1f - flip) * 360f * (flip > 0f ? 1f : 0f), 0f, 0f) * baseRot;
            Vector3 centre = Vector3.up * (0.5f * size);
            visual.position = transform.position + Vector3.up * hop + centre - visualRot * Quaternion.Euler((1f - flip) * 360f * (flip > 0f ? 1f : 0f), 0f, 0f) * centre;
            squash = Mathf.Lerp(squash, 0f, 10f * dt);
            visual.localScale = Vector3.Scale(baseScale * size, new Vector3(1f + squash * 0.5f, 1f - squash, 1f + squash * 0.5f));

            bool blink = gm.Invulnerable && playing && Mathf.Repeat(Time.time * 12f, 1f) > 0.5f;
            foreach (var r in rends) if (r) r.enabled = !blink;
            if (shadow)
            {
                bool hit = Physics.Raycast(transform.position + Vector3.up * 0.4f, Vector3.down, out RaycastHit rh, 30f, ~(1 << 2), QueryTriggerInteraction.Ignore);
                shadow.gameObject.SetActive(hit);
                if (hit) { shadow.position = rh.point + Vector3.up * 0.04f; float s = Mathf.Lerp(1.25f, 0.5f, rh.distance / 9f) * size; shadow.localScale = new Vector3(s, 0.005f, s); }
            }
            if (playing && transform.position.y < gm.fallY) gm.Fell();
        }

        void Dust(int n) { FX.Burst(transform.position + Vector3.up * 0.1f, new Color(1f, 1f, 1f, 0.8f), n, 2.2f, 0.26f, 0.4f, -0.05f); }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.normal.y < 0.45f) return;
            var mp = hit.collider.GetComponentInParent<MovingPlatform>(); if (mp) ride = mp;
            var hs = hit.collider.GetComponentInParent<HotSurface>(); if (hs) hot = hs;
            var cr = hit.collider.GetComponentInParent<Crumbler>(); if (cr) cr.Step();
        }

        public void Bounce(float v)
        {
            velocity.y = v; canDouble = true; launched = true; squash = -0.4f; coyote = 0f; Grounded = false; ride = null; Bounces++;
        }
        public void Push(Vector3 v) { knock += v; }
        public void OnHit() { squash = 0.45f; }

        public void Teleport(Vector3 p)
        {
            cc.enabled = false; transform.position = p; cc.enabled = true;
            velocity = knock = pull = Vector3.zero; ride = null; Physics.SyncTransforms();
            if (trail) trail.Clear();
        }

        public void Celebrate()
        {
            celebrateT = 3f; velocity = Vector3.up * 9f;
            FX.Burst(transform.position + Vector3.up, new Color(1f, 0.9f, 0.5f), 45, 8f, 0.4f, 1.3f, 0.6f);
            FX.Burst(transform.position + Vector3.up, new Color(0.5f, 0.85f, 1f), 30, 7f, 0.35f, 1.3f, 0.6f);
        }

        public void Dissolve()
        {
            dissolveT = 0f; if (shadow) shadow.gameObject.SetActive(false); if (sizzle) sizzle.Stop();
            FX.Burst(transform.position + Vector3.up * 0.5f, Color.white, 45, 4f, 0.3f, 1.4f, 0.8f);
        }

        void DoDissolve(float dt)
        {
            dissolveT += dt; float k = Mathf.Clamp01(1f - dissolveT / 1.1f);
            visual.localScale = baseScale * 0.6f * k;
        }
    }
}
