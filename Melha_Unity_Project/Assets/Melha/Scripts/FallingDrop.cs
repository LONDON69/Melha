using UnityEngine;

namespace Melha
{
    public class FallingDrop : MonoBehaviour
    {
        [HideInInspector] public WaterDropper dropper;
        // keeps these built-in parts in the exe build (CreatePrimitive needs them)
        MeshFilter keepA; MeshRenderer keepB; CapsuleCollider keepC; BoxCollider keepD; SphereCollider keepE;
        float vy, groundY, startY;
        Transform shadow;
        bool done;

        void Start()
        {
            startY = transform.position.y;
            groundY = Physics.Raycast(transform.position, Vector3.down, out RaycastHit h, 200f, ~(1 << 2), QueryTriggerInteraction.Ignore) ? h.point.y : -500f;
            var s = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(s.GetComponent<Collider>());
            s.GetComponent<Renderer>().sharedMaterial = dropper.shadowMat;
            shadow = s.transform;
            shadow.position = new Vector3(transform.position.x, groundY + 0.03f, transform.position.z);
            shadow.localScale = new Vector3(0.2f, 0.005f, 0.2f);
        }

        void Update()
        {
            vy += 30f * Time.deltaTime;
            transform.position += Vector3.down * vy * Time.deltaTime;
            float k = 1f - Mathf.Clamp01((transform.position.y - groundY) / Mathf.Max(0.1f, startY - groundY));
            float s = Mathf.Lerp(0.3f, 1.8f, k);
            if (shadow) shadow.localScale = new Vector3(s, 0.005f, s);
            if (GameManager.I && transform.position.y < GameManager.I.fallY + 4f && groundY < -400f) { Splash(false); return; }
            if (transform.position.y <= groundY + 0.05f) Splash(true);
        }

        void OnTriggerEnter(Collider c)
        {
            if (done || !c.GetComponent<PlayerController>()) return;
            GameManager.I.Damage(dropper.damage, "A water drop dissolved you!");
            Splash(false);
        }

        void Splash(bool makePuddle)
        {
            if (done) return;
            done = true;
            var gm = GameManager.I;
            Vector3 p = transform.position;
            FX.Burst(p + Vector3.up * 0.2f, new Color(0.45f, 0.7f, 1f), 18, 5f, 0.3f, 0.55f, 1.6f);
            if (gm) gm.PlayAt(gm.clipDrop, p, 0.9f);
            if (makePuddle)
            {
                var root = new GameObject("Puddle");
                root.transform.position = new Vector3(p.x, groundY, p.z);
                var bc = root.AddComponent<BoxCollider>();
                bc.isTrigger = true; bc.size = new Vector3(2.2f, 1.2f, 2.2f); bc.center = new Vector3(0f, 0.6f, 0f);
                var vis = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(vis.GetComponent<Collider>());
                vis.GetComponent<Renderer>().sharedMaterial = dropper.puddleMat;
                vis.transform.SetParent(root.transform, false);
                vis.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                vis.transform.localScale = new Vector3(2.4f, 0.01f, 2.4f);
                root.AddComponent<Puddle>();
            }
            if (shadow) Destroy(shadow.gameObject);
            Destroy(gameObject);
        }
    }
}
