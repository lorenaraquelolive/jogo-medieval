using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private GameObject victoryPanel;
    [SerializeField] private GameObject gameOverPanel;

    public int Rings { get; private set; }
    public float ElapsedTime { get; private set; }
    public bool IsGameOver { get; private set; }
    public bool IsTimerRunning { get; private set; } = true;

    public event Action<int> OnRingsChanged;
    public event Action<float> OnTimerChanged;
    public event Action OnVictory;
    public event Action OnGameOver;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        if (victoryPanel != null)
        {
            victoryPanel.SetActive(false);
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }
    }

    private void Update()
    {
        if (!IsTimerRunning || IsGameOver)
        {
            return;
        }

        ElapsedTime += Time.deltaTime;
        OnTimerChanged?.Invoke(ElapsedTime);
    }

    public void AddRings(int amount)
    {
        if (amount <= 0 || IsGameOver)
        {
            return;
        }

        Rings += amount;
        OnRingsChanged?.Invoke(Rings);
    }

    public void SetTimerRunning(bool running)
    {
        IsTimerRunning = running;
    }

    public void TriggerVictory()
    {
        if (IsGameOver)
        {
            return;
        }

        IsGameOver = true;
        IsTimerRunning = false;

        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            player.SetControlEnabled(false);
        }

        if (victoryPanel != null)
        {
            victoryPanel.SetActive(true);
        }

        OnVictory?.Invoke();
    }

    public void TriggerGameOver()
    {
        if (IsGameOver)
        {
            return;
        }

        IsGameOver = true;
        IsTimerRunning = false;

        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            player.SetControlEnabled(false);
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        OnGameOver?.Invoke();
    }

    public void RestartLevel()
    {
        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.buildIndex);
    }

    public void LoadScene(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }
}
