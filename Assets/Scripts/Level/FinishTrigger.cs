using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public class FinishTrigger : PlayerTrigger
{
    [SerializeField] CutscenePlayer cutscenePlayer;
    [SerializeField] string nextSceneName;
    [SerializeField] bool isWinTrigger;

    bool isFinish;

    public override void Execute(Collider other)
    {
        if (isFinish)
            return;

        isFinish = true;

        Debug.Log("FINISH");

        if (cutscenePlayer != null)
        {
            cutscenePlayer.onCutsceneFinish -= OnCutsceneFinish;
            cutscenePlayer.onCutsceneFinish += OnCutsceneFinish;

            cutscenePlayer.Play();
        }
        else
        {
            OnCutsceneFinish();
        }
    }

    private void OnCutsceneFinish()
    {
        if (cutscenePlayer != null)
            cutscenePlayer.onCutsceneFinish -= OnCutsceneFinish;

        if (isWinTrigger)
        {
            GameManager.GetInstance().Win();
            GameManager.GetInstance().ShowWinScreen();
            return;
        }

        int nextSceneIndex = GetSceneBuildIndex(nextSceneName);

        if (nextSceneIndex < 0)
        {
            Debug.LogError($"Scene '{nextSceneName}' was not found in Build Settings.");
            return;
        }

        GameManager.GetInstance().LoadNextLevel(nextSceneIndex);

        UIManager.instance.OpenUI();
    }

    private int GetSceneBuildIndex(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
            return -1;

        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(i);
            string name = Path.GetFileNameWithoutExtension(path);

            if (name == sceneName)
                return i;
        }

        return -1;
    }
    protected override void OnDrawGizmos()
    {
        base.OnDrawGizmos();
        if (triggerCol != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(transform.position, triggerCol.size);
        }
    }
}
