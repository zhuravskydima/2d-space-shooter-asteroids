using UnityEngine;
using TMPro; //TextMeshPro
using UnityEngine.UI; //Slider

public class HUDManager : MonoBehaviour
{
    [Header("Score UI")]
    [SerializeField] private TextMeshProUGUI m_scoreText;
    [SerializeField] private TextMeshProUGUI m_highScoreText;

    [Header("Health UI")]
    [SerializeField] private Slider m_healthSlider;
    [SerializeField] private TextMeshProUGUI m_criticalWarningText;

    private void OnEnable()
    {
        //коли UI вмикається
        GameManager.OnScoreChanged += UpdateScoreDisplay;
        ShipController.OnHealthChanged += UpdateHealthDisplay;
        ShipController.OnCriticalTimerChanged += UpdateCriticalTimer;
        GameManager.OnGameOver += ShowGameOverScreen;
    }

    private void OnDisable()
    {
        //ВІДПИСУЮ
        GameManager.OnScoreChanged -= UpdateScoreDisplay;
        ShipController.OnHealthChanged -= UpdateHealthDisplay;
        ShipController.OnCriticalTimerChanged -= UpdateCriticalTimer;
        GameManager.OnGameOver -= ShowGameOverScreen;
    }

    private void Start()
    {
        //текст тривоги на старті (hide)
        if (m_criticalWarningText != null)
        {
            m_criticalWarningText.gameObject.SetActive(false);
        }

        //load best рахунок
        if (GameManager.Instance != null && m_highScoreText != null)
        {
            m_highScoreText.text = $"BEST: {GameManager.Instance.HighScore}";
        }
    }

    //ТІЛЬКИ тоді коли щось змінилося
    private void UpdateScoreDisplay(int newScore)
    {
        if (m_scoreText != null)
        {
            m_scoreText.text = $"SCORE: {newScore}";
        }

        //рекорд у реальному часі якщо побили його
        if (GameManager.Instance != null && newScore > GameManager.Instance.HighScore)
        {
            if (m_highScoreText != null) m_highScoreText.text = $"BEST: {newScore}";
        }
    }

    private void UpdateHealthDisplay(float currentHealth, float maxHealth)
    {
        if (m_healthSlider != null)
        {
            m_healthSlider.maxValue = maxHealth;
            m_healthSlider.value = currentHealth;
        }

        //полагодили (хп > 0), ховаємо текст
        if (currentHealth > 0 && m_criticalWarningText != null)
        {
            m_criticalWarningText.gameObject.SetActive(false);
        }
    }

    private void UpdateCriticalTimer(float timeLeft)
    {
        if (m_criticalWarningText != null)
        {
            m_criticalWarningText.gameObject.SetActive(true);
            m_criticalWarningText.text = $"CRITICAL FAILURE!\nHOLD REPAIR: {timeLeft:F1}s";
        }
    }

    private void ShowGameOverScreen()
    {
        if (m_criticalWarningText != null)
        {
            m_criticalWarningText.gameObject.SetActive(true);
            m_criticalWarningText.color = Color.white;
            m_criticalWarningText.text = "--- GAME OVER ---\nPRESS SPACE TO RESTART";
        }
    }
}