using UnityEngine;
using System.Collections.Generic;

public class Lane : MonoBehaviour
{
    [SerializeField] Transform player_point;
    [SerializeField] Transform spawn_point;
    
    public Vector3 PlayerPosition => player_point.position;
    public Vector3 SpawnPosition => spawn_point.position;
    public float Depth => transform.position.z;
    internal int ObstacleLayer { get; set; }

    private readonly List<(Transform root, SpriteRenderer sprite)> items = new();
    private Lanes lanes;

    private void Awake()
    {
        lanes = GetComponentInParent<Lanes>();
    }

    public void AddElement(Transform worlditem)
    {
        var sprite = worlditem.GetComponentInChildren<SpriteRenderer>();
        items.Add((worlditem, sprite));
        foreach (var collider in worlditem.GetComponentsInChildren<Collider2D>(true))
            collider.gameObject.layer = ObstacleLayer;

        Vector3 position = worlditem.position;
        position.z = Depth;
        worlditem.position = position;
        if (sprite != null) sprite.sortingOrder = lanes.GetObstacleSortingOrder(this);
    }

    public void Update()
    {
        int sortingOrder = lanes.GetObstacleSortingOrder(this);
        for (int i = items.Count - 1; i >= 0; i--)
        {
            var (root, sprite) = items[i];
            if (root == null)
            {
                items.RemoveAt(i);
                continue;
            }

            Vector3 position = root.position;
            position.x -= 30f * Time.deltaTime;
            position.z = Depth;
            root.position = position;
            if (sprite != null) sprite.sortingOrder = sortingOrder;
        }
    }
}
