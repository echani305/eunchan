using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("UI")]
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI skullNotificationText;
    public GameObject gameOverPanel;
    public GameObject pausePanel;

    [Header("상태")]
    public int score = 0;
    bool isGameOver = false;
    bool isPaused = false;

    float notificationTimer = 0f;
    const float NOTIFICATION_DURATION = 2f;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        if (gameOverPanel) gameOverPanel.SetActive(false);
        if (pausePanel) pausePanel.SetActive(false);
        if (skullNotificationText) skullNotificationText.gameObject.SetActive(false);
        UpdateScoreUI();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && !isGameOver)
            TogglePause();

        // 알림 타이머
        if (notificationTimer > 0)
        {
            notificationTimer -= Time.unscaledDeltaTime;
            if (notificationTimer <= 0 && skullNotificationText)
                skullNotificationText.gameObject.SetActive(false);
        }
    }

    public void AddScore(int amount)
    {
        if (isGameOver) return;
        score += amount;
        UpdateScoreUI();
    }

    void UpdateScoreUI()
    {
        if (scoreText) scoreText.text = $"Score: {score}";
    }

    public void ShowSkullNotification(string skullName)
    {
        if (skullNotificationText == null) return;
        skullNotificationText.text = $"{skullName} 장착!";
        skullNotificationText.gameObject.SetActive(true);
        notificationTimer = NOTIFICATION_DURATION;
    }

    public void OnPlayerDead()
    {
        if (isGameOver) return;
        isGameOver = true;
        Time.timeScale = 0f;
        if (gameOverPanel) gameOverPanel.SetActive(true);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        isGameOver = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void TogglePause()
    {
        isPaused = !isPaused;
        Time.timeScale = isPaused ? 0f : 1f;
        if (pausePanel) pausePanel.SetActive(isPaused);
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
