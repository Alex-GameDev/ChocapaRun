using UnityEngine;
using System.Collections.Generic;
using Assets.Scripts;
public class Lane : MonoBehaviour
{
    [SerializeField] Transform player_point;
    [SerializeField] Transform spawn_point;
    [SerializeField] int collision_layer;


    public Vector3 PlayerPosition => player_point.position;
    public Vector3 SpawnPosition => spawn_point.position;
    public float Depth => transform.position.z;

    public int ObstacleLayer => collision_layer;

    private readonly List<RunElement> items = new();

    public void AddElement(RunElement worlditem, int x_offset)
    {
        foreach (var collider in worlditem.GetComponentsInChildren<Collider2D>(true))
            collider.gameObject.layer = ObstacleLayer;

        worlditem.transform.position = SpawnPosition + (5f * x_offset * Vector3.right);
        items.Add(worlditem);
    }

    public void RemoveElement(RunElement worlditem)
    {
        items.Remove(worlditem);
    }
}
