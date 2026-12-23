using UnityEngine;

[RequireComponent(typeof(Assets.Scripts.RunElement))]
public sealed class MustangPowerup : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float duration = 12f;
    [SerializeField, Min(1f)] private float speedMultiplier = 1.5f;
    [SerializeField, Min(0f)] private float fadeDuration = 3f;
    [SerializeField] private AudioClip track;

    internal float Duration => Mathf.Max(0.1f, duration);
    internal float SpeedMultiplier => Mathf.Max(1f, speedMultiplier);
    internal float FadeDuration => Mathf.Clamp(fadeDuration, 0f, Duration);
    internal AudioClip Track => track;

    private void Awake()
    {
        if (track != null && track.loadState == AudioDataLoadState.Unloaded)
            track.LoadAudioData();
    }
}
