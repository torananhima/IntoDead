using System;
using UnityEngine;

public class CutscenePlayer : MonoBehaviour
{
    [SerializeField] Animator animator;
    Camera mainCam;
    Player player;

    public Action onCutsceneFinish;
    private void Start()
    {
        animator = GetComponent<Animator>();
        mainCam = Camera.main;
        player = GameManager.player;
    }

    public void Play()
    {
        UIManager.instance.CloseUI();
        player.gameObject.SetActive(false);
        animator.SetTrigger("Play");
        mainCam.gameObject.SetActive(false);
    }

    public void OnCutsceneFinish()
    {
        UIManager.instance.OpenUI();
        mainCam.gameObject.SetActive(true);
        player.gameObject.SetActive(true);
        onCutsceneFinish?.Invoke();
        gameObject.SetActive(false);
    }
}
