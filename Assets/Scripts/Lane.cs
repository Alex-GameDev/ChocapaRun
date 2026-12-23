using UnityEngine;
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

    internal void PlaceRow(GameObject row, float originX)
    {
        var position = SpawnPosition;
        position.x += row.transform.position.x - originX;
        row.transform.position = position;

        foreach (var collider in row.GetComponentsInChildren<Collider2D>(true))
        {
            collider.gameObject.layer = ObstacleLayer;
            if (collider.GetComponentInParent<RunElement>() is { Kind: RunElementKind.Obstacle })
                collider.gameObject.tag = "Obstacle";
        }
    }
}
