using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneCurtain : MonoBehaviour
{
    [SerializeField] private RectTransform panel;
    [SerializeField, Min(0f)] private float slideDuration = 0.35f;

    public bool TryLoadScene(string sceneName)
    {
        if (panel.gameObject.activeSelf) return false;
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"La escena '{sceneName}' no está disponible en la lista de escenas de la compilación.", this);
            return false;
        }

        StartCoroutine(LoadScene(sceneName));
        return true;
    }

    private IEnumerator LoadScene(string sceneName)
    {
        SetOffset(-1f);
        panel.gameObject.SetActive(true);
        yield return Slide(-1f, 0f);
        yield return null;

        DontDestroyOnLoad(gameObject);
        yield return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);

        yield return Slide(0f, 1f);
        Destroy(gameObject);
    }

    private IEnumerator Slide(float from, float to)
    {
        float elapsed = 0f;
        while (elapsed < slideDuration)
        {
            SetOffset(Mathf.SmoothStep(from, to, elapsed / slideDuration));
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        SetOffset(to);
    }

    private void SetOffset(float offset)
    {
        Vector2 shift = Vector2.right * offset;
        panel.anchorMin = shift;
        panel.anchorMax = Vector2.one + shift;
    }
}
