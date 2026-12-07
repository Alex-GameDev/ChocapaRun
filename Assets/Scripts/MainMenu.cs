using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private string gameScene = "Run";
    [SerializeField] private CanvasGroup menuButtons;
    [SerializeField] private GameObject quitDialog;
    [SerializeField] private Button playButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Button cancelQuitButton;
    [SerializeField] private Button confirmQuitButton;
    [SerializeField] private SceneCurtain curtain;

    private void Awake()
    {
        playButton.onClick.AddListener(Play);
        quitButton.onClick.AddListener(ShowQuitDialog);
        cancelQuitButton.onClick.AddListener(HideQuitDialog);
        confirmQuitButton.onClick.AddListener(Quit);
    }

    private void Play()
    {
        if (menuButtons.interactable && curtain.TryLoadScene(gameScene))
            menuButtons.interactable = false;
    }

    private void ShowQuitDialog()
    {
        menuButtons.interactable = false;
        quitDialog.SetActive(true);
        EventSystem.current.SetSelectedGameObject(cancelQuitButton.gameObject);
    }

    private void HideQuitDialog()
    {
        quitDialog.SetActive(false);
        menuButtons.interactable = true;
        EventSystem.current.SetSelectedGameObject(quitButton.gameObject);
    }

    private void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
