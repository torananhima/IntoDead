using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseManager : MonoBehaviour
{
    [SerializeField] GameObject pauseMenu;
    public static PauseManager Instance;
    private GameManager gameManager;
    private void Awake()
    {
        if(Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        gameManager = GameManager.GetInstance();
        pauseMenu.SetActive(false);

    }
    private void OnEnable()
    {
        GameManager.OnPaused += OnPause;
        GameManager.OnUnPaused += OnUnPause;
    }
    private void OnDisable()
    {
        GameManager.OnPaused -= OnPause;
        GameManager.OnUnPaused -= OnUnPause;
    }

    public void OnPause()
    {
        pauseMenu.SetActive(true);
    }
    public void OnUnPause()
    {
        pauseMenu.SetActive(false);
    }

    public void OpenSetting()
    {
        Debug.Log("No setting");
    }
    public void Resume()
    {
        gameManager.UnPause();
    }
    public void Restart()
    {
        gameManager.Restart();
    }
    public void ReturnToMainMenu()
    {
        gameManager.ReturnToMainMenu();
    }
    public void LoadScene(int buildIndex)
    {
        gameManager.LoadNextLevel(buildIndex);
    }
}