using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using TMPro;

public class MainMenuManager : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField] private Button m_playButton;
    [SerializeField] private Button m_quitButton;
    [SerializeField] private Button m_muteButton;          //звук ВКЛ/ВИКЛ
    [SerializeField] private TMP_Text m_muteButtonText;    //("Sound: ON")

    [Header("Hover & Click Sound System")]
    [Tooltip("Кнопки меню, які мають звук при наведенні миші")]
    [SerializeField] private List<Button> m_menuButtons = new List<Button>();

    [Header("Scene Settings")]
    [Tooltip("Назва ігрової сцени")]
    [SerializeField] private string m_gameSceneName = "GameScene";

    [Header("Audio Sources")]
    [SerializeField] private AudioSource m_bgmSource;      //для фонової музики
    [SerializeField] private AudioSource m_sfxSource;      //для ефектів (кліки, наведення)

    [Header("Audio Clips")]
    [SerializeField] private AudioClip m_bgmClip;          //Main-menu-scene-leberch-space-ambient
    [SerializeField] private AudioClip m_buttonHoverClip;  //звук при наведенні миші
    [SerializeField] private AudioClip m_buttonClickClip;  //звук при кліку

    private bool m_isMuted = false;

    void Start()
    {
        Time.timeScale = 1f;

        //load стан звуку (вперше граємо, то 0 - звук є)
        m_isMuted = PlayerPrefs.GetInt("GameMuted", 0) == 1;
        ApplyMuteState();

        //події кліку
        if (m_playButton != null) m_playButton.onClick.AddListener(StartGame);
        if (m_quitButton != null) m_quitButton.onClick.AddListener(QuitGame);
        if (m_muteButton != null) m_muteButton.onClick.AddListener(ToggleMute);

        //звуки наведення та кліку для всього списку кнопок
        InitButtonSounds();

        //космічний ембіент 
        PlayBackgroundMusic();
    }

    private void InitButtonSounds()
    {
        foreach (Button btn in m_menuButtons)
        {
            if (btn == null) continue;

            //звук кліку на кожну кнопку зі списку
            btn.onClick.AddListener(PlayClickSound);

            //динамічний EventTrigger для відстеження наведення миші (PointerEnter)
            EventTrigger trigger = btn.gameObject.GetComponent<EventTrigger>();
            if (trigger == null)
            {
                trigger = btn.gameObject.AddComponent<EventTrigger>();
            }

            EventTrigger.Entry entry = new EventTrigger.Entry();
            entry.eventID = EventTriggerType.PointerEnter;
            entry.callback.AddListener((eventData) => { PlayHoverSound(); });
            trigger.triggers.Add(entry);
        }
    }

    private void PlayBackgroundMusic()
    {
        if (m_bgmSource != null && m_bgmClip != null)
        {
            m_bgmSource.clip = m_bgmClip;
            m_bgmSource.loop = true; //музика меню loop
            m_bgmSource.Play();
        }
    }

    private void PlayHoverSound()
    {
        if (m_sfxSource != null && m_buttonHoverClip != null)
        {
            m_sfxSource.PlayOneShot(m_buttonHoverClip);
        }
    }

    private void PlayClickSound()
    {
        if (m_sfxSource != null && m_buttonClickClip != null)
        {
            m_sfxSource.PlayOneShot(m_buttonClickClip);
        }
    }

    private void ToggleMute()
    {
        m_isMuted = !m_isMuted;

        // стан в пам'ять
        // (1 - вимкнено, 0 - увімкнено)
        PlayerPrefs.SetInt("GameMuted", m_isMuted ? 1 : 0);
        PlayerPrefs.Save();

        ApplyMuteState();
    }

    private void ApplyMuteState()
    {
        //вирубити ВСІ звуки в грі
        AudioListener.pause = m_isMuted;

        //текст на кнопці в залежності від стану
        if (m_muteButtonText != null)
        {
            m_muteButtonText.text = m_isMuted ? "SOUND: OFF" : "SOUND: ON";
        }
    }

    private void StartGame()
    {
        SceneManager.LoadScene(m_gameSceneName);
    }

    private void QuitGame()
    {
        Debug.Log("Виходимо з гри!");
        Application.Quit();
    }
}