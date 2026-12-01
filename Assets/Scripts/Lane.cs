using UnityEngine;
using System.Collections.Generic;

public class Lane : MonoBehaviour
{
    [SerializeField] Transform player_point;
    [SerializeField] Transform spawn_point;
    
    public Vector3 PlayerPosition => player_point.position;
    public Vector3 SpawnPosition => spawn_point.position;

    private List<Transform> items = new List<Transform>();

    public void AddElement(Transform worlditem)
    {
        items.Add(worlditem);
    }

    public void Update()
    {
        foreach(var item in items)
        {
            item.position -= new Vector3(30f * Time.deltaTime, 0, 0);
        }
    }
}
