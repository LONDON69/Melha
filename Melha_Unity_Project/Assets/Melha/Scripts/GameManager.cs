using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace Melha
{
    public enum GameState { Playing, Paused, Won, Lost }

    /// <summary>Rules, HUD, sound and flow of one level.</summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }

        [Header("Level")]
        public int level = 1;
        public string levelName = "The Table", intro = "";
        public float timeLimit = 120f, parTime = 70f, fallY = -9f;
        public string fallText = "You fell off the table!";
        public int sugarTotal;

        [Header("Rules")]
        public float maxSalt = 100f, sugarHeal = 3f, invulnTime = 1.2f, fallDamage = 25f;

        [Header("References")]
        public PlayerController player; public CameraFollow cam; public Transform goal;
        public Material particleMat;

        [Header("UI")]
        public GameObject hudPanel, pausePanel, winPanel, losePanel;
        public RectTransform saltFill, progressFill, introCard;
        public Image saltFillImage, flash, fade, musicIcon, soundIcon;
        public Text timerText, sugarText, toastText, loseReasonText, winStatsText, comboText;
        public Image[] winStars; public Sprite starOn, starOff;
        public Button nextButton;

        [Header("Audio")]
        public AudioSource music, sfx, pitched;
        public AudioClip clipJump, clipDouble, clipPickup, clipDrop, clipHurt, clipWin, clipLose, clipClick, clipBounce, clipStar, clipCheckpoint, clipStomp, clipCrumble, clipFire;

        public GameState State { get; private set; } = GameState.Playing;
        public float Salt { get; private set; }
        public int Sugar { get; private set; }
        public int Hits { get; private set; }
        public int Falls { get; private set; }
        public float PlayTime { get; private set; }
        public bool Invulnerable => invuln > 0f;
        public bool NoDeath;                         // used by the level tester only

        float timeLeft, invuln, toastTimer, flashAlpha, comboT, startZ, musicVol; int combo; bool leaving;
        Color flashColor = Color.white; Vector3 respawn;

        void Awake() { I = this; Salt = maxSalt; timeLeft = timeLimit; Time.timeScale = 1f; }

        IEnumerator Start()
        {
            respawn = player.transform.position; startZ = respawn.z; musicVol = music.volume;
            hudPanel.SetActive(true); pausePanel.SetActive(false); winPanel.SetActive(false); losePanel.SetActive(false);
            ApplyAudio(); music.Play(); Toast(intro, 4.5f);
            fade.gameObject.SetActive(true); introCard.gameObject.SetActive(true);
            for (float t = 0f; t < 2.4f; t += Time.unscaledDeltaTime)
            {
                fade.color = new Color(0.05f, 0.08f, 0.16f, 1f - Mathf.Clamp01(t / 0.5f));
                float s = t < 0.35f ? Ease(t / 0.35f) : t > 2f ? 1f - Ease((t - 2f) / 0.4f) : 1f;
                introCard.localScale = Vector3.one * Mathf.Max(0f, s);
                yield return null;
            }
            introCard.gameObject.SetActive(false); if (!leaving) fade.gameObject.SetActive(false);
        }

        static float Ease(float x) { x = Mathf.Clamp01(x); float c = 1.70158f; return 1f + (c + 1f) * Mathf.Pow(x - 1f, 3f) + c * Mathf.Pow(x - 1f, 2f); }

        void Update()
        {
            if (Inputs.Pause() && (State == GameState.Playing || State == GameState.Paused)) TogglePause();
            if (State == GameState.Playing)
            {
                PlayTime += Time.deltaTime; invuln -= Time.deltaTime;
                if (!NoDeath) timeLeft -= Time.deltaTime;
                if (timeLeft <= 0f) { timeLeft = 0f; Lose("Time's up!"); }
                if (Inputs.Restart()) Restart();
            }
            else if (State == GameState.Lost && Inputs.Restart()) Restart();
            UpdateHud();
        }

        // ---- buttons
        public void Click() { Play(clipClick, 0.7f); }
        public void TogglePause()
        {
            Click(); bool p = State == GameState.Playing; State = p ? GameState.Paused : GameState.Playing;
            Time.timeScale = p ? 0f : 1f; pausePanel.SetActive(p);
        }
        public void Restart() { Click(); Go(SceneManager.GetActiveScene().name); }
        public void Home() { Click(); Go("Menu"); }
        public void Next() { Click(); Go(level < SaveData.LevelCount ? "Level" + (level + 1) : "Menu"); }
        public void ToggleMusic() { SaveData.Music = !SaveData.Music; ApplyAudio(); Click(); }
        public void ToggleSound() { SaveData.Sound = !SaveData.Sound; ApplyAudio(); Click(); }
        void ApplyAudio()
        {
            music.mute = !SaveData.Music; sfx.mute = pitched.mute = !SaveData.Sound;
            musicIcon.color = SaveData.Music ? Color.white : new Color(1f, 1f, 1f, 0.3f); soundIcon.color = SaveData.Sound ? Color.white : new Color(1f, 1f, 1f, 0.3f);
        }
        void Go(string scene) { if (!leaving) { leaving = true; StartCoroutine(Leave(scene)); } }
        IEnumerator Leave(string scene)
        {
            fade.gameObject.SetActive(true);
            for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime) { fade.color = new Color(0.05f, 0.08f, 0.16f, t / 0.3f); yield return null; }
            Time.timeScale = 1f; SceneManager.LoadScene(scene);
        }

        // ---- events
        public void AddSugar(Vector3 at)
        {
            Sugar++; Salt = Mathf.Min(maxSalt, Salt + sugarHeal);
            combo = comboT > 0f ? combo + 1 : 1; comboT = 1.3f;
            pitched.pitch = 1f + Mathf.Min(combo - 1, 10) * 0.07f; pitched.PlayOneShot(clipPickup, 0.7f);
            sugarText.rectTransform.localScale = Vector3.one * 1.35f;
        }

        /// <summary>Lose salt. Continuous damage (heat, puddles) ignores the short protection after a hit.</summary>
        public void Damage(float amount, string reason, bool continuous = false)
        {
            if (State != GameState.Playing) return;
            if (!continuous)
            {
                if (invuln > 0f) return;
                invuln = invulnTime; Hits++;
                Play(clipHurt, 1f); Flash(new Color(1f, 0.25f, 0.3f), 0.35f); cam.Shake(0.3f); player.OnHit();
            }
            Salt -= amount;
            if (Salt <= 0f) { if (NoDeath) Salt = 20f; else { Salt = 0f; Lose(reason); } }
        }

        public void Fell()
        {
            if (State != GameState.Playing) return;
            Falls++; invuln = 0f; FX.Burst(player.transform.position + Vector3.up * 2f, new Color(0.7f, 0.9f, 1f), 30, 7f, 0.4f, 0.8f, 1.2f);
            Damage(fallDamage, fallText);
            if (State != GameState.Playing) return;
            player.Teleport(respawn + Vector3.up * 0.5f); cam.Snap(); invuln = 2f; Flash(new Color(0.05f, 0.08f, 0.16f), 0.9f);
        }

        public void Checkpoint(Vector3 p) { respawn = p; Play(clipCheckpoint, 0.8f); Toast("Checkpoint!", 1.6f); Salt = Mathf.Min(maxSalt, Salt + 15f); }

        public void Win()
        {
            if (State != GameState.Playing) return;
            State = GameState.Won; music.volume = musicVol * 0.35f; Play(clipWin, 1f); player.Celebrate();
            bool s2 = Sugar >= Mathf.CeilToInt(sugarTotal * 0.7f), s3 = PlayTime <= parTime;
            int stars = 1 + (s2 ? 1 : 0) + (s3 ? 1 : 0);
            if (!NoDeath) SaveData.Finish(level, stars);
            string Tick(bool b) => b ? "<color=#7CFF8A>done</color>" : "<color=#FF9A9A>not yet</color>";
            winStatsText.text = $"Sugar  {Sugar}/{sugarTotal}   (goal {Mathf.CeilToInt(sugarTotal * 0.7f)})  {Tick(s2)}\nTime  {Clock(PlayTime)}   (goal {Clock(parTime)})  {Tick(s3)}";
            StartCoroutine(WinRoutine(stars));
        }

        IEnumerator WinRoutine(int stars)
        {
            foreach (var s in winStars) { s.sprite = starOff; }
            yield return new WaitForSeconds(1.3f);
            hudPanel.SetActive(false); winPanel.SetActive(true);
            for (int i = 0; i < stars; i++)
            {
                yield return new WaitForSeconds(0.25f);
                winStars[i].sprite = starOn; pitched.pitch = 1f + i * 0.15f; pitched.PlayOneShot(clipStar, 0.9f);
                for (float t = 0f; t < 0.3f; t += Time.deltaTime) { winStars[i].rectTransform.localScale = Vector3.one * Ease(t / 0.3f); yield return null; }
                winStars[i].rectTransform.localScale = Vector3.one;
            }
        }

        public void Lose(string reason)
        {
            if (State != GameState.Playing) return;
            State = GameState.Lost; music.volume = musicVol * 0.35f; Play(clipLose, 0.9f); player.Dissolve();
            loseReasonText.text = reason; StartCoroutine(LoseRoutine());
        }
        IEnumerator LoseRoutine() { yield return new WaitForSeconds(1f); hudPanel.SetActive(false); losePanel.SetActive(true); }

        public void Play(AudioClip clip, float volume) { if (clip && sfx) sfx.PlayOneShot(clip, volume); }
        public void PlayAt(AudioClip clip, Vector3 pos, float volume)
        {
            if (!clip || !player) return;
            float v = volume * Mathf.Clamp01(1f - Vector3.Distance(pos, player.transform.position) / 32f);
            if (v > 0.03f) sfx.PlayOneShot(clip, v);
        }
        public void Toast(string msg, float time = 3f) { toastText.text = msg; toastTimer = time; }
        public void Flash(Color c, float alpha) { flashColor = c; flashAlpha = alpha; }
        static string Clock(float t) => $"{(int)(t / 60f)}:{(int)(t % 60f):00}";

        void UpdateHud()
        {
            float dt = Time.deltaTime, k = Mathf.Clamp01(Salt / maxSalt);
            saltFill.anchorMax = new Vector2(Mathf.Lerp(saltFill.anchorMax.x, Mathf.Max(k, 0.09f), 10f * dt), 1f);
            saltFillImage.color = k > 0.35f ? new Color(0.45f, 0.86f, 1f) : Color.Lerp(new Color(1f, 0.3f, 0.35f), new Color(1f, 0.7f, 0.6f), Mathf.PingPong(Time.time * 3f, 1f));
            timerText.text = Clock(timeLeft); timerText.color = timeLeft > 15f ? Color.white : new Color(1f, 0.45f, 0.4f);
            sugarText.text = $"{Sugar}/{sugarTotal}";
            sugarText.rectTransform.localScale = Vector3.Lerp(sugarText.rectTransform.localScale, Vector3.one, 9f * dt);
            comboT -= dt; comboText.text = combo >= 3 && comboT > 0f ? $"SWEET x{combo}" : "";
            if (goal) progressFill.anchorMax = new Vector2(Mathf.Clamp(Mathf.InverseLerp(startZ, goal.position.z, player.transform.position.z), 0.04f, 1f), 1f);
            toastTimer -= dt; var c = toastText.color; c.a = Mathf.Clamp01(toastTimer / 0.5f); toastText.color = c;
            flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, dt * 1.6f); c = flashColor; c.a = flashAlpha; flash.color = c;
        }
    }
}
