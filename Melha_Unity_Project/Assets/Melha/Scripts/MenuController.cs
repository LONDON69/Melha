using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Melha
{
    /// <summary>Main menu and level select.</summary>
    public class MenuController : MonoBehaviour
    {
        public GameObject homePanel, levelsPanel, helpPanel;
        public RectTransform cover, logo, playButton;
        public Button[] cards; public GameObject[] locks; public Image[] cardStars;   // 3 per card
        public Sprite starOn, starOff;
        public Text totalText; public Image fade, musicIcon, soundIcon;
        public AudioSource music, sfx; public AudioClip click;
        static bool openLevels; bool leaving;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { openLevels = false; }

        void Start()
        {
            Time.timeScale = 1f; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            Refresh();
            Show(openLevels ? levelsPanel : homePanel); ApplyAudio(); music.Play(); StartCoroutine(FadeIn());
        }

        void Refresh()
        {
            for (int i = 0; i < cards.Length; i++)
            {
                bool open = i + 1 <= SaveData.Unlocked;
                cards[i].interactable = open; locks[i].SetActive(!open);
                for (int s = 0; s < 3; s++) cardStars[i * 3 + s].sprite = SaveData.Stars(i + 1) > s ? starOn : starOff;
            }
            totalText.text = $"{SaveData.TotalStars}/{SaveData.LevelCount * 3}";
        }

        void Update()
        {
            float t = Time.unscaledTime;
            cover.localScale = Vector3.one * (1.06f + 0.03f * Mathf.Sin(t * 0.25f)); cover.anchoredPosition = new Vector2(Mathf.Sin(t * 0.2f) * 18f, 0f);
            logo.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.3f) * 1.5f); logo.localScale = Vector3.one * (1f + 0.015f * Mathf.Sin(t * 2.1f));
            playButton.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(t * 3.2f));
            if (homePanel.activeSelf && Inputs.Confirm()) OpenLevels();
            else if (!homePanel.activeSelf && Inputs.Pause()) OpenHome();
            if (Inputs.UnlockAll() && !leaving) { SaveData.AllOpen = true; openLevels = true; Click(); Refresh(); Show(levelsPanel); }
        }

        void Show(GameObject p) { homePanel.SetActive(p == homePanel); levelsPanel.SetActive(p == levelsPanel); helpPanel.SetActive(p == helpPanel); }
        void Click() { sfx.PlayOneShot(click, 0.7f); }
        public void OpenHome() { Click(); Show(homePanel); }
        public void OpenLevels() { Click(); Show(levelsPanel); }
        public void OpenHelp() { Click(); Show(helpPanel); }
        public void ToggleMusic() { SaveData.Music = !SaveData.Music; ApplyAudio(); Click(); }
        public void ToggleSound() { SaveData.Sound = !SaveData.Sound; ApplyAudio(); Click(); }
        public void Quit() { Click(); Application.Quit(); }
        void ApplyAudio()
        {
            music.mute = !SaveData.Music; sfx.mute = !SaveData.Sound;
            musicIcon.color = SaveData.Music ? Color.white : new Color(1f, 1f, 1f, 0.3f); soundIcon.color = SaveData.Sound ? Color.white : new Color(1f, 1f, 1f, 0.3f);
        }
        public void PlayLevel(int n) { if (leaving) return; leaving = true; openLevels = true; Click(); StartCoroutine(Load("Level" + n)); }
        IEnumerator FadeIn() { fade.gameObject.SetActive(true); for (float t = 0f; t < 0.4f && !leaving; t += Time.unscaledDeltaTime) { fade.color = new Color(0.05f, 0.08f, 0.16f, 1f - t / 0.4f); yield return null; } if (!leaving) fade.gameObject.SetActive(false); }
        IEnumerator Load(string s) { fade.gameObject.SetActive(true); for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime) { fade.color = new Color(0.05f, 0.08f, 0.16f, t / 0.3f); yield return null; } SceneManager.LoadScene(s); }
    }
}
