using UnityEngine;

namespace Melha
{
    /// <summary>Tiny particle helper so we don't need prefabs.</summary>
    public static class FX
    {
        static ParticleSystem Make(Vector3 pos, Transform parent)
        {
            var go = new GameObject("FX");
            go.transform.position = pos;
            if (parent) go.transform.SetParent(parent, true);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = go.GetComponent<ParticleSystemRenderer>();
            if (GameManager.I && GameManager.I.particleMat) r.sharedMaterial = GameManager.I.particleMat;
            return ps;
        }

        static void Fade(ParticleSystem ps, Color col)
        {
            var colOver = ps.colorOverLifetime; colOver.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(col, 0f), new GradientColorKey(col, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            colOver.color = new ParticleSystem.MinMaxGradient(g);
            var size = ps.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
        }

        public static void Burst(Vector3 pos, Color col, int count, float speed = 4f, float size = 0.25f, float life = 0.7f, float gravity = 0.5f)
        {
            var ps = Make(pos, null);
            var main = ps.main;
            main.duration = 0.5f; main.loop = false; main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = col;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;
            var em = ps.emission; em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.25f;
            Fade(ps, col);
            ps.Play();
        }

        /// <summary>Looping ambient particles: heat sparks, or a swirl around the blender.</summary>
        public static void Loop(Vector3 pos, Color col, float radius, float rate, Transform parent, bool swirl = false, float life = 2.2f, float speed = 0.6f)
        {
            var ps = Make(pos, parent);
            var main = ps.main;
            main.loop = true; main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.55f, life);
            main.startSpeed = swirl ? 0f : speed;
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.35f);
            main.startColor = new Color(col.r, col.g, col.b, swirl ? 0.6f : 0.9f);
            main.gravityModifier = swirl ? 0f : -0.12f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = rate * (swirl ? 3f : 1f);
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = radius;
            sh.rotation = new Vector3(-90f, 0f, 0f);
            if (swirl)
            {
                var vel = ps.velocityOverLifetime; vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.Local;
                vel.orbitalY = new ParticleSystem.MinMaxCurve(2.2f);
                vel.radial = new ParticleSystem.MinMaxCurve(-2.5f);
                vel.y = new ParticleSystem.MinMaxCurve(0.4f);
            }
            Fade(ps, col);
            ps.Play();
        }
    }
}
