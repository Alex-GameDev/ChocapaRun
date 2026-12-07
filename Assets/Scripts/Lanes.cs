
using UnityEngine;

public class Lanes : MonoBehaviour
{

    [SerializeField] Lane topLane;
    [SerializeField] Lane midLane;
    [SerializeField] Lane botLane;

    private Lane[] lanes;

    private void Awake()
    {
        lanes = new Lane[] { botLane, midLane, topLane };
    }

    public int Count => lanes.Length;

    public Lane GetLane(int id)
    {
        return lanes[id];
    }
}
