using UnityEngine;
using System;
using UnityEngine.SceneManagement; //дл€ перезапуску сцени
using UnityEngine.InputSystem; //дл€ перев≥рки натискань клав≥атури

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public int CurrentScore { get; private set; }
    public int HighScore { get; private set; }

    public static event Action<int> OnScoreChanged;
    public static event Action OnGameOver;

    private bool m_isGameOver = false;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            // DontDestroyOnLoad(gameObject); //¬»ћ Ќ≈ћќ
            LoadHighScore();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Update()
    {
        //чекаЇмо натисканн€ проб≥лу (Space)
        if (m_isGameOver)
        {
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                RestartGame();
            }
        }
    }

    public void AddScore(int points)
    {
        CurrentScore += points;
        OnScoreChanged?.Invoke(CurrentScore);

        if (CurrentScore > HighScore)
        {
            HighScore = CurrentScore;
            PlayerPrefs.SetInt("HighScore", HighScore);
            PlayerPrefs.Save();
        }
    }

    public void TriggerGameOver()
    {
        m_isGameOver = true;
        OnGameOver?.Invoke();
    }

    private void LoadHighScore()
    {
        HighScore = PlayerPrefs.GetInt("HighScore", 0);
    }

    private void RestartGame()
    {
        m_isGameOver = false;
        // reload
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}