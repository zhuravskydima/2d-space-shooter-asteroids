using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PauseManager : MonoBehaviour
{
    [Header("UI Panels")]
    [SerializeField] private GameObject m_pauseMenuPanel;

    [Header("Buttons")]
    [SerializeField] private Button m_resumeButton;   //продовжити
    [SerializeField] private Button m_mainMenuButton; //головне меню

    private bool m_isPaused = false;

    void Start()
    {
        if (m_resumeButton != null)
        {
            m_resumeButton.onClick.AddListener(ResumeGame);
        }

        if (m_mainMenuButton != null)
        {
            m_mainMenuButton.onClick.AddListener(GoToMainMenu);
        }
    }

    void Update()
    {
        //еscape
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (m_isPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }
    }

    public void PauseGame()
    {
        m_isPaused = true;
        m_pauseMenuPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void ResumeGame()
    {
        m_isPaused = false;
        m_pauseMenuPanel.SetActive(false);
        Time.timeScale = 1f;
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenuScene"); 
        Debug.Log("Перехід у main mеню!");
    }
}