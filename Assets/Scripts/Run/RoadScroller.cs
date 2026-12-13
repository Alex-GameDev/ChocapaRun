using System.Collections.Generic;
using UnityEngine;

public sealed class RoadScroller : MonoBehaviour
{
    [SerializeField] private float leftRecycleX = -100f;

    [SerializeField] private List<SpriteRenderer> tiles = new();
    [SerializeField] private float factor = 1f;
    [SerializeField] private float loopWithOffset = 0f;
    private float loopWidth;

    private void Awake()
    {
        foreach (var tile in tiles)
        {
            loopWidth += tile.bounds.size.x;
        }
        loopWidth -= loopWithOffset;
    }

    internal void Scroll(float distance)
    {
        if (!isActiveAndEnabled || loopWidth <= 0f || distance <= 0f) return;

        distance *= factor;
        foreach (SpriteRenderer tile in tiles)
        {
            Vector3 position = tile.transform.position;
            position.x -= distance;
            float rightEdge = tile.bounds.max.x - distance;

            if (rightEdge < leftRecycleX)
                position.x += Mathf.Ceil((leftRecycleX - rightEdge) / loopWidth) * loopWidth;

            tile.transform.position = position;
        }
    }
}
