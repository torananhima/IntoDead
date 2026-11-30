using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum GameState
{
    Gameplay,
    Paused,
    End
}

public class GameManager : MonoBehaviour
{
    public static GameState currentGameState;
    public static Player player;
    private static GameManager instance;
    public float gameTimer;

    public static Action OnGameStart;

    public static Action OnPaused;
    public static Action OnUnPaused;

    public static Action OnGameEnd;

    public static Action OnWin;
    public static Action OnLose;

    [SerializeField] GameObject loadingScene;
    [SerializeField] Image loading_fill;
    [SerializeField] TMP_Text loading_text;

    [SerializeField] InputActionReference pauseInput;

    [SerializeField] List<ItemInstance> playerItems;
    Coroutine Timer;
    bool wasPressedPause;

    public static GameManager GetInstance()
    {
        if (instance == null)
        {
            instance = new GameManager();
        }
        return instance;
    }
    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        player = FindAnyObjectByType<Player>().GetComponent<Player>();

        loadingScene.SetActive(false);
        Time.timeScale = 1;
    }

    private void Start()
    {
        Timer = StartCoroutine(GameTimer());
    }

    IEnumerator GameTimer()
    {
        while (true)
        {
            gameTimer += Time.deltaTime;
            yield return null;
        }
    }
    private void OnEnable()
    {
        pauseInput.action.performed += TogglePause;
        SceneManager.sceneLoaded += OnSceneLoad;
    }

    private void OnDisable()
    {
        pauseInput.action.performed -= TogglePause;
    }
    public void ChangeGameState(GameState newState)
    {
        switch (newState)
        {
            case GameState.Gameplay:
                if (currentGameState == GameState.Paused) OnUnPaused?.Invoke();
                currentGameState = GameState.Gameplay;
                Time.timeScale = 1;
                break;
            case GameState.Paused:
                currentGameState = GameState.Paused;
                OnPaused?.Invoke();
                Time.timeScale = 0;
                break;
            case GameState.End:
                currentGameState = GameState.End;
                OnGameEnd?.Invoke();
                break;
            default:
                currentGameState = GameState.Gameplay;
                break;

        }
    }

    private void OnSceneLoad(Scene scene, LoadSceneMode loadSceneMode)
    {
        Time.timeScale = 1;
    }

    private void TogglePause(InputAction.CallbackContext context)
    {
        if (context.action.IsPressed())
        {
            if (currentGameState == GameState.Paused)
            {
                ChangeGameState(GameState.Gameplay);
                OnUnPaused?.Invoke();
            }
            else
            {
                ChangeGameState(GameState.Paused);
                OnPaused?.Invoke();
            }
        }
    }
    public void Pause()
    {
        if (currentGameState == GameState.Paused) return;
        ChangeGameState(GameState.Paused);
        OnPaused?.Invoke();
    }
    public void UnPause()
    {
        if (currentGameState == GameState.Gameplay) return;
        ChangeGameState(GameState.Gameplay);
        OnUnPaused?.Invoke();
    }

    public void Win()
    {
        OnWin?.Invoke();
        OnGameEnd?.Invoke();

        Time.timeScale = 0;
    }
    public void Lose()
    {
        OnLose?.Invoke();
        OnGameEnd?.Invoke();

        ShowLoseScreen();

        Time.timeScale = 0;
    }

    public void ShowWinScreen()
    {
        UIManager.instance.ShowWinScreen();
    }

    public void ShowLoseScreen()
    {
        UIManager.instance.ShowLoseScreen();
    }

    public void Restart()
    {
        StartCoroutine(LoadSceneSequence(SceneManager.GetActiveScene().buildIndex));
    }
    public void ReturnToMainMenu()
    {
        StartCoroutine(LoadSceneSequence(0));
    }
    public void LoadNextLevel(int buildIndex)
    {
        StartCoroutine(LoadSceneSequence(buildIndex));
        PlayerInventory inventory = FindFirstObjectByType<PlayerInventory>();

        if (inventory != null)
        {
            PlayerInventoryContext.Save(inventory);
        }

        if(player != null)
        {
            PlayerContext.Save(player);
        }
    }
    private IEnumerator LoadSceneSequence(int buildIndex)
    {
        loadingScene.SetActive(true);
        float progress = 0;
        AsyncOperation operation = SceneManager.LoadSceneAsync(buildIndex);

        operation.allowSceneActivation = false;
        while (!operation.isDone)
        {
            progress = Mathf.Clamp01(operation.progress / 0.9f);
            loading_text.text = Mathf.Round(progress * 100f) + "%";
            loading_fill.fillAmount = progress / 1;
            if (progress >= 0.9f)
            {
                operation.allowSceneActivation = true;
            }

            yield return null;
        }
    }
}