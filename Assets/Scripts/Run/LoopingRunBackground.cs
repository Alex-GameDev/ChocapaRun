using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class LoopingRunBackground : MonoBehaviour
{
    [SerializeField, Min(0f)] private float scrollSpeed = 6f;

    private Camera runCamera;
    private SpriteRenderer background;
    private Vector2 spriteSize;
    private float scrollPhase;

    private void Awake()
    {
        runCamera = GetComponentInParent<Camera>();
        background = GetComponent<SpriteRenderer>();

        if (runCamera == null || background.sprite == null)
        {
            Debug.LogError("LoopingRunBackground needs a sprite and must be a child of the run camera.", this);
            enabled = false;
            return;
        }

        spriteSize = background.sprite.bounds.size;
    }

    private void LateUpdate()
    {
        float depth = transform.localPosition.z;
        Transform cameraTransform = runCamera.transform;
        Vector3 bottomLeft = cameraTransform.InverseTransformPoint(
            runCamera.ViewportToWorldPoint(new Vector3(0f, 0f, depth)));
        Vector3 topRight = cameraTransform.InverseTransformPoint(
            runCamera.ViewportToWorldPoint(new Vector3(1f, 1f, depth)));

        float viewWidth = topRight.x - bottomLeft.x;
        float scale = (topRight.y - bottomLeft.y) / spriteSize.y;
        float tileWidth = spriteSize.x * scale;
        scrollPhase = Mathf.Repeat(scrollPhase + scrollSpeed * Time.deltaTime / tileWidth, 1f);

        // Keep one spare tile so the view stays covered as the image moves left.
        int tileCount = Mathf.CeilToInt(viewWidth / tileWidth) + 1;
        Vector2 rendererSize = new Vector2(spriteSize.x * tileCount, spriteSize.y);
        if (background.size != rendererSize)
            background.size = rendererSize;

        float viewCenterX = (bottomLeft.x + topRight.x) * 0.5f;
        float tileOrigin = viewCenterX - (0.5f + scrollPhase) * tileWidth;
        float firstTileX = bottomLeft.x - Mathf.Repeat(bottomLeft.x - tileOrigin, tileWidth);
        float centerX = firstTileX + tileWidth * tileCount * 0.5f;
        float centerY = (bottomLeft.y + topRight.y) * 0.5f;

        transform.localScale = new Vector3(scale, scale, 1f);
        transform.localPosition = new Vector3(centerX, centerY, depth);
    }
}
