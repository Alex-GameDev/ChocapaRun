using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

public class LeaderboardMenu
{
    private readonly OnlineLeaderboard leaderboard;
    private readonly GameObject results;
    private readonly RectTransform panel;
    private readonly Button openButton;
    private readonly Button backButton;
    private readonly Button previousButton;
    private readonly Button nextButton;
    private readonly Button retryButton;
    private readonly Text status;
    private readonly Text[] ranks = new Text[OnlineLeaderboard.PageSize];
    private readonly Text[] names = new Text[OnlineLeaderboard.PageSize];
    private readonly Text[] scores = new Text[OnlineLeaderboard.PageSize];
    private int request;
    private int offset;

    public bool IsOpen => panel.gameObject.activeSelf;
    internal CanvasGroup Panel { get; }
    internal Button BackButton => backButton;

    public LeaderboardMenu(OnlineLeaderboard leaderboard, Button restart, Button mainMenu, Action open)
        : this(leaderboard, (RectTransform)mainMenu.transform.parent.parent, mainMenu,
            mainMenu.transform.parent.GetComponent<Image>().color)
    {
        var resultsPanel = (RectTransform)mainMenu.transform.parent;
        results = resultsPanel.gameObject;

        var mainMenuRect = (RectTransform)mainMenu.transform;
        mainMenuRect.anchoredPosition = new Vector2(120, -161);
        mainMenuRect.sizeDelta = new Vector2(230, 68);
        FitButtonLabel(mainMenu.GetComponentInChildren<Text>(true));
        openButton = CloneButton(mainMenu, resultsPanel, "Ver puntuaciones", -120, -161, 230, 68);
        openButton.onClick.AddListener(() => open());

        var restartNavigation = restart.navigation;
        restartNavigation.selectOnDown = openButton;
        restartNavigation.selectOnUp = openButton;
        restart.navigation = restartNavigation;
        mainMenu.navigation = ButtonNavigation(restart, restart, openButton, null);
        openButton.navigation = ButtonNavigation(restart, restart, null, mainMenu);

        backButton.onClick.AddListener(Close);
        SubmissionStatus = CreateText(resultsPanel, mainMenu.GetComponentInChildren<Text>(true).font, "",
            0, -218, 530, 32, 21, TextAnchor.MiddleCenter);
    }

    internal LeaderboardMenu(OnlineLeaderboard leaderboard, RectTransform parent, Button buttonTemplate, Color background)
    {
        this.leaderboard = leaderboard;
        panel = CreateRect(parent, "Puntuaciones en línea", 0, 0, 630, 510);
        panel.gameObject.AddComponent<Image>().color = background;
        Panel = panel.gameObject.AddComponent<CanvasGroup>();
        panel.gameObject.SetActive(false);
        var font = buttonTemplate.GetComponentInChildren<Text>(true).font;
        CreateText(panel, font, "Puntuaciones en línea", 0, 210, 560, 55, 37, TextAnchor.MiddleCenter);
        CreateText(panel, font, "Puesto", -232, 153, 100, 34, 24, TextAnchor.MiddleCenter);
        CreateText(panel, font, "Jugador", -10, 153, 330, 34, 24, TextAnchor.MiddleLeft);
        CreateText(panel, font, "Puntos", 220, 153, 120, 34, 24, TextAnchor.MiddleRight);
        for (int i = 0; i < ranks.Length; i++)
        {
            int y = 114 - i * 31;
            ranks[i] = CreateText(panel, font, "", -232, y, 100, 30, 25, TextAnchor.MiddleCenter);
            names[i] = CreateText(panel, font, "", -10, y, 330, 30, 25, TextAnchor.MiddleLeft);
            names[i].horizontalOverflow = HorizontalWrapMode.Wrap;
            scores[i] = CreateText(panel, font, "", 220, y, 120, 30, 25, TextAnchor.MiddleRight);
        }

        status = CreateText(panel, font, "", 0, -149, 570, 40, 23, TextAnchor.MiddleCenter);
        previousButton = CloneButton(buttonTemplate, panel, "Anterior", -200, -209, 175, 56);
        backButton = CloneButton(buttonTemplate, panel, "Volver", 0, -209, 175, 56);
        nextButton = CloneButton(buttonTemplate, panel, "Siguiente", 200, -209, 175, 56);
        retryButton = CloneButton(buttonTemplate, panel, "Reintentar", 200, -209, 175, 56);
        previousButton.onClick.AddListener(() => _ = LoadPageAsync(offset - OnlineLeaderboard.PageSize));
        nextButton.onClick.AddListener(() => _ = LoadPageAsync(offset + OnlineLeaderboard.PageSize));
        retryButton.onClick.AddListener(() => _ = LoadPageAsync(offset));
        status.text = "Cargando puntuaciones…";
        SetPageControls(false, false);
    }

    public Text SubmissionStatus { get; }
    public Task Submission { get; set; }

    public void Open()
    {
        results.SetActive(false);
        panel.gameObject.SetActive(true);
        LoadFirstPage();
    }

    public void Close()
    {
        CancelPageDisplay();
        panel.gameObject.SetActive(false);
        results.SetActive(true);
        openButton.Select();
    }

    internal void LoadFirstPage() => _ = LoadPageAsync(0);

    internal void CancelPageDisplay() => request++;

    private async Task LoadPageAsync(int requestedOffset)
    {
        int currentRequest = ++request;
        offset = requestedOffset;
        backButton.Select();
        SetPageControls(false, false);
        for (int i = 0; i < ranks.Length; i++)
            ranks[i].text = names[i].text = scores[i].text = "";

        if (!leaderboard.IsConfigured)
        {
            status.text = "La clasificación en línea no está configurada.";
            return;
        }

        status.text = "Cargando puntuaciones…";
        try
        {
            if (Submission != null) await Submission;
            if (!IsCurrent(currentRequest)) return;

            var page = await leaderboard.GetPageAsync(offset);
            if (!IsCurrent(currentRequest)) return;

            int count = page.Results.Count;
            if (count == 0 && offset > 0)
            {
                await LoadPageAsync(0);
                return;
            }

            for (int i = 0; i < count; i++)
            {
                var entry = page.Results[i];
                ranks[i].text = (entry.Rank + 1).ToString();
                names[i].text = OnlineLeaderboard.GetDisplayName(entry);
                scores[i].text = entry.Score.ToString("N0");
            }

            status.text = count == 0 ? "Aún no hay puntuaciones." : $"{offset + 1}–{offset + count} de {page.Total}";
            SetPageControls(offset > 0, offset + count < page.Total);
        }
        catch (Exception exception)
        {
            if (!IsCurrent(currentRequest)) return;

            Debug.LogWarning($"No se pudo consultar la clasificación de UGS. {exception.Message}");
            status.text = "No se pudieron cargar las puntuaciones.";
            SetPageControls(offset > 0, false, true);
        }
    }

    private bool IsCurrent(int currentRequest) => panel != null && IsOpen && currentRequest == request;

    private void SetPageControls(bool hasPrevious, bool hasNext, bool retry = false)
    {
        previousButton.interactable = hasPrevious;
        nextButton.interactable = hasNext;
        nextButton.gameObject.SetActive(!retry);
        retryButton.gameObject.SetActive(retry);
        backButton.navigation = ButtonNavigation(null, null, hasPrevious ? previousButton : null,
            retry ? retryButton : hasNext ? nextButton : null);
        previousButton.navigation = ButtonNavigation(null, null, null, backButton);
        nextButton.navigation = ButtonNavigation(null, null, backButton, null);
        retryButton.navigation = nextButton.navigation;
    }

    private static Navigation ButtonNavigation(Selectable up, Selectable down, Selectable left, Selectable right) =>
        new() { mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down, selectOnLeft = left, selectOnRight = right };

    private static Button CloneButton(Button template, RectTransform parent, string label, int x, int y, int width, int height)
    {
        Button button = UnityEngine.Object.Instantiate(template, parent);
        button.name = label;
        var rect = (RectTransform)button.transform;
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
        Text buttonLabel = button.GetComponentInChildren<Text>(true);
        buttonLabel.text = label;
        FitButtonLabel(buttonLabel);
        return button;
    }

    private static void FitButtonLabel(Text label)
    {
        RectTransform rect = label.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(8, 4);
        rect.offsetMax = new Vector2(-8, -4);
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 17;
        label.resizeTextMaxSize = 30;
    }

    public static RectTransform CreateRect(RectTransform parent, string name, int x, int y, int width, int height)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.gameObject.layer = parent.gameObject.layer;
        rect.SetParent(parent, false);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    public static Text CreateText(RectTransform parent, Font font, string value, int x, int y, int width, int height,
        int fontSize, TextAnchor alignment)
    {
        var rect = CreateRect(parent, value.Length == 0 ? "Label" : value, x, y, width, height);
        var text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = fontSize;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 16;
        text.resizeTextMaxSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        text.supportRichText = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.text = value;
        return text;
    }
}
