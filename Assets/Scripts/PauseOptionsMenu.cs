using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public sealed class PauseOptionsMenu : MonoBehaviour
{
    [SerializeField] private CanvasGroup pausePanel;
    [SerializeField] private Button optionsButton;
    [SerializeField] private OptionsMenu optionsMenu;
    [SerializeField] private InputSystemUIInputModule uiInput;
    [SerializeField, Min(0.01f)] private float slideDuration = 0.2f;

    private RectTransform viewport;
    private CanvasGroup optionsPanel;
    private bool sliding;

    internal OptionsMenu Options => optionsMenu;

    private void Awake()
    {
        viewport = (RectTransform)transform;
        optionsPanel = optionsMenu.GetComponent<CanvasGroup>();
        optionsButton.onClick.AddListener(OpenOptions);
        optionsMenu.BackButton.onClick.AddListener(CloseOptions);
    }

    private void LateUpdate()
    {
        if (optionsMenu.gameObject.activeSelf && uiInput.cancel.action.WasPressedThisFrame())
            CloseOptions();
    }

    internal bool TryHandlePause()
    {
        if (sliding) return true;
        if (!optionsMenu.gameObject.activeSelf) return false;

        CloseOptions();
        return true;
    }

    private void OpenOptions() => StartCoroutine(Slide(true));

    private void CloseOptions() => StartCoroutine(Slide(false));

    private IEnumerator Slide(bool opening)
    {
        if (sliding || optionsMenu.gameObject.activeSelf == opening) yield break;

        sliding = true;
        CanvasGroup outgoing = opening ? pausePanel : optionsPanel;
        CanvasGroup incoming = opening ? optionsPanel : pausePanel;
        RectTransform outgoingRect = (RectTransform)outgoing.transform;
        RectTransform incomingRect = (RectTransform)incoming.transform;
        Vector2 outgoingPosition = outgoingRect.anchoredPosition;
        Vector2 incomingPosition = incomingRect.anchoredPosition;
        Vector2 direction = opening ? Vector2.up : Vector2.down;

        MenuSlide.SetInput(outgoing, false);
        MenuSlide.SetInput(incoming, false);
        EventSystem.current.SetSelectedGameObject(null);
        incomingRect.anchoredPosition = incomingPosition - direction * viewport.rect.height;
        incoming.gameObject.SetActive(true);

        yield return MenuSlide.Animate(slideDuration, progress =>
        {
            Vector2 travel = direction * viewport.rect.height;
            outgoingRect.anchoredPosition = outgoingPosition + travel * progress;
            incomingRect.anchoredPosition = incomingPosition - travel * (1f - progress);
        });

        outgoing.gameObject.SetActive(false);
        outgoingRect.anchoredPosition = outgoingPosition;
        incomingRect.anchoredPosition = incomingPosition;
        MenuSlide.SetInput(incoming, true);
        sliding = false;

        if (opening) optionsMenu.FocusFirstControl();
        else optionsButton.Select();
    }
}
