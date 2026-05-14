using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelLoader : MonoBehaviour
{
    public Animator transition;

    public void LoadLevel(string scene)
    {
        StartCoroutine(AsynchronousLoad(scene));
    }

    private IEnumerator AsynchronousLoad(string scene)
    {
        yield return null;

        if (transition != null)
            transition.SetTrigger("Start");

        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(scene);
        asyncLoad.allowSceneActivation = false;

        while (!asyncLoad.isDone)
        {
            if (asyncLoad.progress >= 0.9f)
                asyncLoad.allowSceneActivation = true;

            yield return null;
        }
    }
}