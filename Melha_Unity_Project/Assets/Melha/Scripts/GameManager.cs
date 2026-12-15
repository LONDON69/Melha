using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace Melha
{
    public enum GameState { Title, Playing, Won, Lost }

    /// <summary>Game rules, UI and sound. One per scene.</summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }

        [Header("Rules")]
        public float timeLimit = 180f;
        public float maxSalt = 100f;
        public float sugarHeal = 6f;
        public float invulnTime = 1.1f;
        public int sugarTotal;

        [Header("Scene references")]
        public PlayerController player;
        public CameraFollow cam;

        [Header("UI")]
        public GameObject titlePanel, hudPanel, winPanel, losePanel;
        public RectTransform saltFill;
        public Image saltFillImage, flash;
        public Text timerText, sugarText, toastText, loseReasonText, winStatsText;

        [Header("Audio")]
        public AudioSource music, sfx;
        public AudioClip clipJump, clipPickup, clipDrop, clipHurt, clipWin, clipLose;

        [Header("FX")]
        public Material particleMat;

        [Header("Zone messages (by distance along the table)")]
        public float[] zoneZ = { 1f, 47f, 84f, 114f, 152f, 176f };
        public string[] zoneText =
        {
            "Get back home to the salt shaker!",
            "Careful! Water dissolves you!",
            "Run under the knives when they go up!",
            "The pan is HOT! Jump on the tins!",
            "Don't get sucked into the blender!",
            "Almost home!"
        };

        public GameState State { get; private set; } = GameState.Title;
        public float Salt { get; private set; }
        public int Sugar { get; private set; }
        public bool Invulnerable => invuln > 0f;

        float timeLeft, invuln, toastTimer, flashAlpha, playTime;
        Color flashColor = Color.white;
        int zoneShown = -1;

        void Awake()
        {
            I = this;
            Salt = maxSalt;
            timeLeft = timeLimit;
            Time.timeScale = 1f;
        }

        void Start()
        {
            ShowOnly(titlePanel);
            hudPanel.SetActive(false);
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            if (music) music.Play();
            UpdateHud();
        }

        void Update()
        {
            switch (State)
            {
                case GameState.Title:
                    if (Inputs.StartGame()) StartGame();
                    break;
                case GameState.Playing:
                    timeLeft -= Time.deltaTime; playTime += Time.deltaTime;
                    invuln -= Time.deltaTime;
                    if (timeLeft <= 0f) { timeLeft = 0f; Lose("Time's up! The salt shaker is too far..."); }
                    if (Inputs.Escape()) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
                    if (Inputs.Click() && Cursor.lockState != CursorLockMode.Locked) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
                    if (Inputs.Restart()) Restart();
                    if (Inputs.Recenter() && cam) cam.ResetView();
                    CheckZones();
                    break;
                default:
                    if (Inputs.Restart() || Inputs.StartGame()) Restart();
                    break;
            }
            UpdateHud();
        }

        public void StartGame()
        {
            State = GameState.Playing;
            ShowOnly(null);
            hudPanel.SetActive(true);
            if (cam) cam.ResetView();
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        }

        public void Restart()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void AddSugar(Vector3 at)
        {
            Sugar++;
            Salt = Mathf.Min(maxSalt, Salt + sugarHeal);
            Play(clipPickup, 0.9f);
            Flash(new Color(1f, 0.85f, 0.4f), 0.18f);
        }

        /// <summary>Lose salt. Continuous damage (pan, puddles) ignores the invulnerability window.</summary>
        public void Damage(float amount, string reason, bool continuous = false)
        {
            if (State != GameState.Playing) return;
            if (!continuous)
            {
                if (invuln > 0f) return;
                invuln = invulnTime;
                Play(clipHurt, 1f);
                Flash(new Color(0.3f, 0.6f, 1f), 0.45f);
                if (player) player.OnHit();
            }
            Salt -= amount;
            if (Salt <= 0f) { Salt = 0f; Lose(reason); }
        }

        public void Win()
        {
            if (State != GameState.Playing) return;
            State = GameState.Won;
            Play(clipWin, 1f);
            if (music) music.volume *= 0.35f;
            int m = (int)(playTime / 60f), s = (int)(playTime % 60f);
            winStatsText.text = $"Sugar collected:  {Sugar} / {sugarTotal}\nTime:  {m}:{s:00}\nSalt left:  {Mathf.CeilToInt(Salt)}%";
            ShowOnly(winPanel);
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            if (player) player.Celebrate();
        }

        public void Lose(string reason)
        {
            if (State != GameState.Playing) return;
            State = GameState.Lost;
            Play(clipLose, 1f);
            if (music) music.volume *= 0.35f;
            loseReasonText.text = reason;
            ShowOnly(losePanel);
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            if (player) player.Dissolve();
        }

        public void Play(AudioClip clip, float volume)
        {
            if (clip && sfx) sfx.PlayOneShot(clip, volume);
        }

        public void PlayAt(AudioClip clip, Vector3 pos, float volume)
        {
            if (!clip || !sfx || !player) return;
            float d = Vector3.Distance(pos, player.transform.position);
            float v = volume * Mathf.Clamp01(1f - d / 40f);
            if (v > 0.02f) sfx.PlayOneShot(clip, v);
        }

        public void Toast(string msg)
        {
            toastText.text = msg;
            toastTimer = 3.2f;
        }

        public void Flash(Color c, float alpha)
        {
            flashColor = c; flashAlpha = alpha;
        }

        void CheckZones()
        {
            if (!player) return;
            float z = player.transform.position.z;
            for (int i = zoneZ.Length - 1; i > zoneShown; i--)
            {
                if (z >= zoneZ[i]) { zoneShown = i; Toast(zoneText[i]); break; }
            }
        }

        void ShowOnly(GameObject panel)
        {
            titlePanel.SetActive(panel == titlePanel);
            winPanel.SetActive(panel == winPanel);
            losePanel.SetActive(panel == losePanel);
        }

        void UpdateHud()
        {
            float k = Mathf.Clamp01(Salt / maxSalt);
            if (saltFill) saltFill.anchorMax = new Vector2(k, 1f);
            if (saltFillImage)
                saltFillImage.color = k > 0.3f ? new Color(0.88f, 0.96f, 1f) : Color.Lerp(new Color(1f, 0.3f, 0.3f), Color.white, Mathf.PingPong(Time.time * 3f, 1f));
            if (timerText)
            {
                int m = (int)(timeLeft / 60f), s = (int)(timeLeft % 60f);
                timerText.text = $"{m}:{s:00}";
                timerText.color = timeLeft > 20f ? Color.white : new Color(1f, 0.45f, 0.4f);
            }
            if (sugarText) sugarText.text = $"Sugar  {Sugar}/{sugarTotal}";

            if (toastText)
            {
                toastTimer -= Time.deltaTime;
                var c = toastText.color; c.a = Mathf.Clamp01(toastTimer / 0.6f); toastText.color = c;
            }
            if (flash)
            {
                flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, Time.deltaTime * 1.4f);
                var c = flashColor; c.a = flashAlpha; flash.color = c;
            }
        }
    }
}
