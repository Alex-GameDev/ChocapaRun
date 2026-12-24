using System;
using Assets.Scripts;
using UnityEngine;

[Flags]
public enum GenerationPattern
{
    Static = 0,
    Reverse = 1,
    TopToBottom = 1 << 1,
    BottomToTop = 1 << 2,
    SwitchTop = 1 << 3,
    SwitchBottom = 1 << 4,
    Any = Reverse | TopToBottom | BottomToTop | SwitchTop | SwitchBottom
}

public class ObstacleTrial : MonoBehaviour
{
    private static readonly (GenerationPattern Pattern, int[] Lanes)[] LaneMappings =
    {
        (GenerationPattern.Static, new[] { 0, 1, 2 }),
        (GenerationPattern.Reverse, new[] { 2, 1, 0 }),
        (GenerationPattern.TopToBottom, new[] { 2, 0, 1 }),
        (GenerationPattern.BottomToTop, new[] { 1, 2, 0 }),
        (GenerationPattern.SwitchTop, new[] { 1, 0, 2 }),
        (GenerationPattern.SwitchBottom, new[] { 0, 2, 1 })
    };

    [SerializeField] private GenerationPattern pattern = GenerationPattern.Any;
    [SerializeField, Min(0f)] private float minDistanceBefore = 5f;
    [SerializeField, Min(0f)] private float minDistanceAfter = 5f;
    [SerializeField, Min(0f)] private float spawnWeight = 1f;
    [SerializeField] private bool isPowerup;
    [SerializeField] private GameObject L1, L2, L3;

    private Renderer[] renderers;
    private Collider2D[] colliders;

    public float MinDistanceBefore => Mathf.Max(0f, minDistanceBefore);
    public float MinDistanceAfter => Mathf.Max(0f, minDistanceAfter);
    internal float SpawnWeight => Mathf.Max(0f, spawnWeight);
    internal bool IsPowerup => isPowerup;

    internal bool HasContent => IsPopulated(L1) || IsPopulated(L2) || IsPopulated(L3);

    private static bool IsPopulated(GameObject row) =>
        row != null && row.activeSelf &&
        (row.transform.childCount > 0 || row.GetComponent<Renderer>() != null ||
            row.GetComponent<Collider2D>() != null || row.GetComponent<ObstacleResolver>() != null);

    internal void Place(Lanes lanes, System.Random random, RunElement heart, float heartChance)
    {
        GenerationPattern allowed = pattern & GenerationPattern.Any;
        int[] mapping = LaneMappings[0].Lanes;
        int eligible = 0;
        foreach (var (candidate, destinations) in LaneMappings)
        {
            if (allowed == GenerationPattern.Any || (allowed & candidate) != 0)
            {
                if (random.Next(++eligible) == 0)
                    mapping = destinations;
            }
        }

        GameObject[] rows = { L1, L2, L3 };
        for (int i = 0; i < rows.Length; i++)
        {
            GameObject row = rows[i];
            if (row == null || !row.activeSelf) continue;

            foreach (var resolver in row.GetComponentsInChildren<ObstacleResolver>())
                resolver.Generate(random);

            if (heart != null && heartChance > 0f)
            {
                foreach (var coin in row.GetComponentsInChildren<RunElement>())
                {
                    if (coin.Kind != RunElementKind.Coin || random.NextDouble() >= heartChance)
                        continue;

                    var replacement = Instantiate(heart, coin.transform.parent, false);
                    replacement.transform.SetLocalPositionAndRotation(
                        coin.transform.localPosition, coin.transform.localRotation);
                    replacement.transform.localScale = coin.transform.localScale;
                    coin.gameObject.SetActive(false);
                    Destroy(coin.gameObject);
                }
            }

            // Prefab rows run top to bottom. Lanes indexes gameplay lanes bottom to top.
            lanes.GetLane(2 - mapping[i]).PlaceRow(row, transform.position.x);
        }

        renderers = GetComponentsInChildren<Renderer>();
        colliders = GetComponentsInChildren<Collider2D>();
    }

    internal (float Left, float Right) GetHorizontalBounds()
    {
        float left = float.PositiveInfinity;
        float right = float.NegativeInfinity;
        foreach (var renderer in renderers)
        {
            if (renderer != null && renderer.enabled && renderer.gameObject.activeInHierarchy)
                Extend(renderer.bounds);
        }
        foreach (var collider in colliders)
        {
            if (collider != null && collider.enabled && collider.gameObject.activeInHierarchy)
                Extend(collider.bounds);
        }

        return left <= right ? (left, right) : (transform.position.x, transform.position.x);

        void Extend(Bounds bounds)
        {
            left = Mathf.Min(left, bounds.min.x);
            right = Mathf.Max(right, bounds.max.x);
        }
    }
}
