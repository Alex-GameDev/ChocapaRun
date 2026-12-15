using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class CharacterSlot : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
{
    private static readonly Color FocusBorderColor = new(.55f, .76f, 1f);

    [SerializeField] private string skinLabel = PlayerAppearance.DefaultSkinLabel;
    [SerializeField] private AudioClip[] selectionClips = Array.Empty<AudioClip>();
    [SerializeField] private AudioClip[] defeatClips = Array.Empty<AudioClip>();
    [SerializeField] private RawImage preview;
    [SerializeField] private Image selectionBorder;

    private Animator model;
    private Action onFocused;
    private Color selectedBorderColor;
    private bool focused;
    private bool selected;

    internal string SkinLabel => string.IsNullOrEmpty(skinLabel) ? PlayerAppearance.DefaultSkinLabel : skinLabel;
    internal AudioClip[] DefeatClips => defeatClips;
    internal Button Button => GetComponent<Button>();

    internal AudioClip PickSelectionClip()
    {
        AudioClip[] clips = Array.FindAll(selectionClips, clip => clip != null);
        return clips.Length == 0 ? null : clips[UnityEngine.Random.Range(0, clips.Length)];
    }

    internal void Initialize(Animator model, RenderTexture atlas, Rect region, Action onFocused)
    {
        this.model = model;
        this.onFocused = onFocused;
        selectedBorderColor = selectionBorder.color;
        preview.texture = atlas;
        preview.uvRect = region;
        SetSelected(false);
    }

    public void OnSelect(BaseEventData eventData)
    {
        focused = true;
        RefreshPreview();
        onFocused?.Invoke();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        focused = false;
        RefreshPreview();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (Button.IsInteractable()) Button.Select();
    }

    internal void SetSelected(bool selected)
    {
        this.selected = selected;
        model.speed = selected ? 1f : 0f;
        RefreshPreview();
    }

    private void RefreshPreview()
    {
        selectionBorder.enabled = selected || focused;
        selectionBorder.color = selected ? selectedBorderColor : FocusBorderColor;
        float opacity = selected ? 1f : focused ? .7f : .45f;
        preview.color = new Color(1f, 1f, 1f, opacity);
    }
}
