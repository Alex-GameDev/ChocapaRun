using System;
using UnityEngine;

[CreateAssetMenu(fileName = "Character", menuName = "Scriptable Objects/Character")]
public class Character : ScriptableObject
{
    [SerializeField] private string skinLabel = PlayerAppearance.DefaultSkinLabel;
    [SerializeField] private AudioClip[] selectionClips = Array.Empty<AudioClip>();
    [SerializeField] private AudioClip[] defeatClips = Array.Empty<AudioClip>();

    internal string SkinLabel => string.IsNullOrEmpty(skinLabel) ? PlayerAppearance.DefaultSkinLabel : skinLabel;

    internal AudioClip PickSelectionClip() => PickClip(selectionClips);
    internal AudioClip PickDefeatClip() => PickClip(defeatClips);

    private static AudioClip PickClip(AudioClip[] candidates)
    {
        AudioClip[] clips = Array.FindAll(candidates, clip => clip != null);
        return clips.Length > 0 ? clips[UnityEngine.Random.Range(0, clips.Length)] : null;
    }
}
