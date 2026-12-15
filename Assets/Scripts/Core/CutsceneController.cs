using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

public class CutsceneController : MonoBehaviour
{
    [SerializeField] private PlayableDirector director;
    [SerializeField] private bool playOnStart = true;
    [SerializeField] private bool playOnce = true;
    [SerializeField] private bool allowSkip = true;
    [SerializeField] private PlayerController player;

    private bool hasPlayed;
    private bool isPlaying;

    private void Awake()
    {
        if (director == null)
        {
            director = GetComponent<PlayableDirector>();
        }

        if (player == null)
        {
            player = FindFirstObjectByType<PlayerController>();
        }
    }

    private void OnEnable()
    {
        if (director != null)
        {
            director.stopped += OnCutsceneStopped;
        }
    }

    private void OnDisable()
    {
        if (director != null)
        {
            director.stopped -= OnCutsceneStopped;
        }
    }

    private void Start()
    {
        if (playOnStart)
        {
            PlayCutscene();
        }
    }

    private void Update()
    {
        if (!isPlaying || !allowSkip)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            SkipCutscene();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (playOnStart || !other.CompareTag("Player"))
        {
            return;
        }

        PlayCutscene();
    }

    public void PlayCutscene()
    {
        if (director == null || isPlaying || (hasPlayed && playOnce))
        {
            return;
        }

        hasPlayed = true;
        isPlaying = true;

        if (player == null)
        {
            player = FindFirstObjectByType<PlayerController>();
        }

        if (player != null)
        {
            player.SetControlEnabled(false);
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetTimerRunning(false);
        }

        director.Play();
    }

    public void SkipCutscene()
    {
        if (director == null || !isPlaying)
        {
            return;
        }

        director.time = director.duration;
        director.Evaluate();
        director.Stop();
    }

    private void OnCutsceneStopped(PlayableDirector stoppedDirector)
    {
        isPlaying = false;

        if (player != null)
        {
            player.SetControlEnabled(true);
        }

        if (GameManager.Instance != null && !GameManager.Instance.IsGameOver)
        {
            GameManager.Instance.SetTimerRunning(true);
        }
    }
}
