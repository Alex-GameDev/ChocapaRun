using UnityEngine;
using Assets.Scripts;
public class Lane : MonoBehaviour
{
    internal const float RowSpacing = 10f;

    [SerializeField] Transform player_point;
    [SerializeField] Transform spawn_point;
    [SerializeField] int collision_layer;


    public Vector3 PlayerPosition => player_point.position;
    public Vector3 SpawnPosition => spawn_point.position;
    public float Depth => transform.position.z;

    public int ObstacleLayer => collision_layer;

    public void AddElement(RunElement worlditem, int x_offset)
    {
        foreach (var collider in worlditem.GetComponentsInChildren<Collider2D>(true))
            collider.gameObject.layer = ObstacleLayer;

        worlditem.transform.position = SpawnPosition + (RowSpacing * x_offset * Vector3.right);
    }
}
