using UnityEngine;

public sealed class ParallaxLayer : MonoBehaviour
{
    [SerializeField] private SpriteRenderer strip;
    [SerializeField] private Camera viewCamera;
    [SerializeField, Min(0f)] private float factor = 1f;

    private double distanceTraveled;
    private float repeatWidth;
    private float localRepeatWidth;
    private float initialLeft;
    private float pivotFraction;

    private void Awake()
    {
        if (strip == null || strip.sprite == null || viewCamera == null)
            return;

        Sprite sprite = strip.sprite;
        localRepeatWidth = sprite.rect.width / sprite.pixelsPerUnit;
        repeatWidth = localRepeatWidth * Mathf.Abs(strip.transform.lossyScale.x);
        initialLeft = strip.bounds.min.x;
        pivotFraction = sprite.pivot.x / sprite.rect.width;
    }

    internal void SetRunDistance(double distance) => distanceTraveled = distance;

    private void LateUpdate()
    {
        if (repeatWidth <= 0f) return;

        Transform stripTransform = strip.transform;
        Vector3 position = stripTransform.position;
        float depth = viewCamera.transform.InverseTransformPoint(position).z;
        float viewLeft = viewCamera.ViewportToWorldPoint(new Vector3(0f, .5f, depth)).x;
        float viewRight = viewCamera.ViewportToWorldPoint(new Vector3(1f, .5f, depth)).x;

        // Keep at least one full repeat outside each edge of the viewport.
        int repeats = Mathf.CeilToInt((viewRight - viewLeft) / repeatWidth) + 3;
        Vector2 size = strip.size;
        float width = repeats * localRepeatWidth;
        if (size.x != width)
            strip.size = new Vector2(width, size.y);

        // Derive the phase from the run distance so resizing the view cannot reset it.
        double phase = (viewLeft - initialLeft + distanceTraveled * factor) % repeatWidth;
        if (phase < 0d) phase += repeatWidth;
        position.x = (float)(viewLeft - repeatWidth - phase + repeats * repeatWidth * pivotFraction);
        stripTransform.position = position;
    }
}
