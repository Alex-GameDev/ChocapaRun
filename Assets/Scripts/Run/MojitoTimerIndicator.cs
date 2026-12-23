using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(100)]
public sealed class MojitoTimerIndicator : MaskableGraphic
{
    [SerializeField] private Player player;
    [SerializeField] private Camera runCamera;

    private float remaining = 1f;

    internal void SetRemaining(float fraction)
    {
        remaining = Mathf.Clamp01(fraction);
        SetVerticesDirty();
    }

    private void LateUpdate()
    {
        if (player == null || runCamera == null || canvas == null) return;

        var parent = (RectTransform)rectTransform.parent;
        var screenPoint = runCamera.WorldToScreenPoint(player.MojitoIndicatorPosition);
        var canvasCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPoint, canvasCamera, out var point))
            rectTransform.localPosition = point;
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = GetPixelAdjustedRect();
        float radius = Mathf.Min(rect.width, rect.height) * 0.5f;
        AddSector(mesh, rect.center, radius, 1f, new Color32(24, 24, 24, 245));
        AddSector(mesh, rect.center, radius * 0.81f, 1f, new Color32(85, 85, 85, 255));
        AddSector(mesh, rect.center, radius * 0.81f, remaining, color);
    }

    private static void AddSector(VertexHelper mesh, Vector2 center, float radius, float fraction, Color32 tint)
    {
        if (fraction <= 0f || radius <= 0f) return;

        const int circleSegments = 64;
        int segments = Mathf.CeilToInt(circleSegments * fraction);
        int first = mesh.currentVertCount;
        mesh.AddVert(center, tint, Vector2.zero);
        for (int i = 0; i <= segments; i++)
        {
            float angle = 2f * Mathf.PI * fraction * i / segments;
            Vector2 point = center + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * radius;
            mesh.AddVert(point, tint, Vector2.zero);
            if (i > 0) mesh.AddTriangle(first, first + i, first + i + 1);
        }
    }
}
    