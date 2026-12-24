using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.U2D.Animation;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class CharacterSelectionMenu : MonoBehaviour
{
    private const int Columns = 4;
    private const int Rows = 2;
    private const int PreviewPixels = 256;
    private const float PreviewDepth = 10f;
    private static readonly int WalkState = Animator.StringToHash("Base Layer.Run");

    [SerializeField] private CharacterSlot[] slots;
    [SerializeField] private Button beginButton;
    [SerializeField] private Button backButton;
    [SerializeField] private Camera previewCamera;
    [SerializeField] private Animator modelPrefab;
    [SerializeField] private AudioMixerGroup effectsOutput;

    private RenderTexture atlas;
    private CharacterSlot selectedSlot;
    private AudioSource selectionAudio;

    internal Button BeginButton => beginButton;
    internal Button BackButton => backButton;
    internal CharacterSlot SelectedSlot => selectedSlot;

    private void Awake()
    {
        selectionAudio = gameObject.AddComponent<AudioSource>();
        selectionAudio.playOnAwake = false;
        selectionAudio.spatialBlend = 0f;
        selectionAudio.outputAudioMixerGroup = effectsOutput;

        atlas = new RenderTexture(PreviewPixels * Columns, PreviewPixels * Rows, 24)
        {
            name = "Character Previews",
            wrapMode = TextureWrapMode.Clamp
        };
        previewCamera.targetTexture = atlas;
        previewCamera.orthographicSize = Rows * .5f;
        previewCamera.gameObject.SetActive(true);

        for (int i = 0; i < slots.Length; i++)
        {
            int column = i % Columns;
            int row = i / Columns;
            var region = new Rect(
                (float)column / Columns, (float)(Rows - row - 1) / Rows, 1f / Columns, 1f / Rows);
            CharacterSlot slot = slots[i];
            Character character = slot.Character;
            string skinLabel = character != null ? character.SkinLabel : PlayerAppearance.DefaultSkinLabel;
            Animator model = CreatePreview(skinLabel, column, row);
            slot.Initialize(model, atlas, region, () => FocusColumn(column));
            slot.Button.onClick.AddListener(() => ConfirmSelection(slot));
            SetNavigation(slot.Button,
                column > 0 ? slots[i - 1].Button : null,
                column < Columns - 1 ? slots[i + 1].Button : null,
                row > 0 ? slots[i - Columns].Button : backButton,
                row < Rows - 1 ? slots[i + Columns].Button : beginButton);
        }
    }

    private void OnEnable() => previewCamera.gameObject.SetActive(true);
    private void OnDisable()
    {
        if (previewCamera != null) previewCamera.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (atlas == null) return;
        atlas.Release();
        Destroy(atlas);
    }

    internal void Show()
    {
        gameObject.SetActive(true);
        Select(slots[0]);
        slots[0].Button.Select();
    }

    internal void LockInput() => GetComponent<CanvasGroup>().interactable = false;

    private void ConfirmSelection(CharacterSlot slot)
    {
        Select(slot);
        selectionAudio.Stop();
        Character character = slot.Character;
        selectionAudio.clip = character != null ? character.PickSelectionClip() : null;
        if (selectionAudio.clip != null) selectionAudio.Play();
    }

    private void FocusColumn(int column)
    {
        SetNavigation(beginButton, null, null, slots[Columns + column].Button, null);
        SetNavigation(backButton, null, null, null, slots[column].Button);
    }

    private void Select(CharacterSlot slot)
    {
        if (selectedSlot == slot) return;

        if (selectedSlot != null) selectedSlot.SetSelected(false);
        selectedSlot = slot;
        selectedSlot.SetSelected(true);
    }

    private Animator CreatePreview(string skinLabel, int column, int row)
    {
        Animator model = Instantiate(modelPrefab, previewCamera.transform);
        PlayerAppearance.ApplySkin(model.GetComponent<SpriteLibrary>(), skinLabel);
        model.keepAnimatorStateOnDisable = true;
        model.updateMode = AnimatorUpdateMode.UnscaledTime;
        model.Play(WalkState, 0, 0f);
        model.Update(0f);

        SpriteRenderer[] sprites = model.GetComponentsInChildren<SpriteRenderer>();
        Bounds bounds = sprites[0].bounds;
        foreach (SpriteRenderer sprite in sprites)
            bounds.Encapsulate(sprite.bounds);

        Transform pose = model.transform;
        float scale = .8f / Mathf.Max(bounds.size.x, bounds.size.y);
        Vector3 offset = (bounds.center - pose.position) * scale;
        pose.localScale *= scale;
        pose.localPosition = new Vector3(column + .5f - Columns * .5f, Rows * .5f - row - .5f, PreviewDepth)
            - new Vector3(offset.x, offset.y, 0f);
        return model;
    }

    private static void SetNavigation(Button button, Selectable left, Selectable right, Selectable up, Selectable down)
    {
        button.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit,
            selectOnLeft = left,
            selectOnRight = right,
            selectOnUp = up,
            selectOnDown = down
        };
    }
}
