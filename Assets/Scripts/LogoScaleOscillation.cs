using UnityEngine;
using UnityEngine.Serialization;

[DisallowMultipleComponent]
public sealed class LogoScaleOscillation : MonoBehaviour
{
    [SerializeField, Range(0.1f, 1f)] private float minimumScale = 0.92f;
    [FormerlySerializedAs("beatsPerMinute")]
    [SerializeField, Min(1f)] private float cyclesPerMinute = 72f;

    private Vector3 restingScale;
    private float cyclePhase;

    private void OnEnable()
    {
        restingScale = transform.localScale;
        cyclePhase = 0f;
    }

    private void Update()
    {
        cyclePhase = Mathf.Repeat(cyclePhase + Time.unscaledDeltaTime * cyclesPerMinute / 60f, 1f);
        float wave = Mathf.Sin((cyclePhase * 2f + 0.5f) * Mathf.PI);
        float scale = Mathf.Lerp(minimumScale, 1f, (wave + 1f) * 0.5f);
        transform.localScale = restingScale * scale;
    }

    private void OnDisable()
    {
        transform.localScale = restingScale;
    }
}
