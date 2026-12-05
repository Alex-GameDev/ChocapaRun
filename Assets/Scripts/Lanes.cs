
using UnityEngine;

public class Lanes : MonoBehaviour
{
    private static readonly string[] ObstacleLayerNames =
        { "ObstacleLaneBottom", "ObstacleLaneMiddle", "ObstacleLaneTop" };

    [SerializeField] Lane topLane;
    [SerializeField] Lane midLane;
    [SerializeField] Lane botLane;

    private Lane[] lanes;
    private int obstacleLayerMask;

    private void Awake()
    {
        lanes = new[] { botLane, midLane, topLane };
        for (int i = 0; i < lanes.Length; i++)
        {
            int layer = LayerMask.NameToLayer(ObstacleLayerNames[i]);
            lanes[i].ObstacleLayer = layer;
            obstacleLayerMask |= 1 << layer;
        }
    }

    internal int GetOtherObstacleLayers(Lane lane) => obstacleLayerMask & ~(1 << lane.ObstacleLayer);

    public Lane GetLane(int id)
    {
        return lanes[id];
    }

    public int GetObstacleSortingOrder(Lane lane)
    {
        int order = 2;
        foreach (Lane other in lanes)
        {
            if (other.Depth > lane.Depth)
                order += 2;
        }
        return order;
    }
}
