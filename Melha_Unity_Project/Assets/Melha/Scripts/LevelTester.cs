#if UNITY_EDITOR
using UnityEngine;

namespace Melha
{
    /// <summary>Plays a level by itself along its LevelPath, to prove it can be finished. Editor only.</summary>
    public class LevelTester : MonoBehaviour
    {
        public string log, shots, name0; public bool god = true, fallOnce;
        LevelPath path; int i, bounces, shotN; float stuck, shotT, sinceJump = 9f; bool jumped, done; string report = ""; PlayerController p; GameManager gm; float doneT;

        void Out(string s) { System.IO.File.AppendAllText(log, s + "\n"); }
        void Start()
        {
            Application.runInBackground = true; gm = GameManager.I; path = FindAnyObjectByType<LevelPath>(); if (!gm) { shotT = 1f; return; }
            p = gm.player; gm.NoDeath = god; Inputs.Auto = true; Application.logMessageReceived += (m, st, t) => { if (t == LogType.Exception || t == LogType.Error) Out("  LOG " + m + " " + st.Split('\n')[0]); };
        }
        void Shot() { ScreenCapture.CaptureScreenshot($"{shots}/{name0}_{shotN++:00}.png"); }
        void Update()
        {
            if ((shotT -= Time.unscaledDeltaTime) < 0f) { shotT = gm ? 3.5f : 1.5f; Shot(); }
            if (!gm) { var m = FindAnyObjectByType<MenuController>(); if (shotN == 2) m.OpenLevels(); if (shotN == 4) m.OpenHelp(); if (shotN == 6) { Out("menu ok"); UnityEditor.EditorApplication.isPlaying = false; } return; }
            if (gm.State != GameState.Playing)
            {
                Inputs.AutoMove = Vector2.zero; if (!done) { done = true; Out($"level {name0}: {gm.State} time {gm.PlayTime:0.0} hits {gm.Hits} falls {gm.Falls} sugar {gm.Sugar}/{gm.sugarTotal} salt {gm.Salt:0} wp {i}/{path.points.Count} {report}"); }
                if ((doneT += Time.unscaledDeltaTime) > 4.5f) { Shot(); UnityEditor.EditorApplication.isPlaying = false; enabled = false; } return;
            }
            if (i >= path.points.Count) i = path.points.Count - 1;
            var w = path.points[i]; Vector3 t = w.World, me = p.transform.position, d = t - me; float dy = d.y; d.y = 0f; float dist = d.magnitude; stuck += Time.deltaTime; sinceJump += Time.deltaTime;
            if (gm.Falls > falls) { falls = gm.Falls; report += $" fell@{i}"; int best = 0; for (int k = 0; k <= i; k++) if (path.points[k].World.z <= me.z + 1f && !path.points[k].on) best = k; i = best; jumped = false; stuck = 0f; return; }
            if (stuck > 16f) { report += $" STUCK@{i} me {me} target {t}"; Out("  " + report); gm.Lose("stuck"); return; }
            bool arrived = w.bounce ? p.Bounces > bounces && dist < 2.6f : dist < 0.9f && p.Grounded && Mathf.Abs(dy) < 1.3f;
            if (arrived) { bounces = p.Bounces; i++; jumped = false; stuck = 0f; return; }
            if (fallOnce && i >= 9 && falls == 0) { Inputs.AutoMove = new Vector2(1f, 0f); return; }   // walk off the edge to test the respawn
            Vector3 n = dist > 0.05f ? d / dist : Vector3.zero; float mag = Mathf.Clamp01(dist / 1.1f);
            if (w.jump && !jumped)
            {
                if (p.Grounded && dist < 10.5f && dy < 3f && Mathf.Abs(d.x) < 4.2f) { Inputs.AutoJump = true; jumped = true; sinceJump = 0f; Inputs.AutoMove = new Vector2(n.x, n.z); }
                else Inputs.AutoMove = w.on && dist < 14f ? Vector2.zero : new Vector2(n.x, n.z) * 0f;
                return;
            }
            Inputs.AutoMove = new Vector2(n.x, n.z) * mag;
            if (jumped && sinceJump > 0.25f && !p.Grounded && p.VelocityY < -1f && (dist > 2.2f || dy > -0.4f)) { Inputs.AutoJump = true; sinceJump = -9f; }
            if (jumped && p.Grounded && sinceJump > 0.6f && dist > 1.2f && stuck > 5f) jumped = false;
        }
        int falls;
        void OnDestroy() { Inputs.Auto = false; }
    }
}
#endif
