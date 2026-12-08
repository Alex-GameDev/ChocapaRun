using Assets.Scripts;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable]
public class ObstacleSlot
{
    public RunElement top;
    public RunElement mid;
    public RunElement bot;
}

public class ObstacleSet
{
    public List<RunElement> elements;

    private float init_x;
    private int size;

    public ObstacleSet(List<RunElement> elements, int size)
    {
        this.elements = elements;
        init_x = elements.FirstOrDefault().transform.position.x;
        this.size = size;
    }

    public bool IsCompleted()
    {
        var offset = elements.FirstOrDefault().transform.position.x;
        return Mathf.Abs(offset - init_x) >= size * 5f;
    }
}


[CreateAssetMenu(fileName = "ObstaclePattern", menuName = "Scriptable Objects/ObstaclePattern")]
public class ObstaclePattern : ScriptableObject
{
    [SerializeField, Min(0)] private int minimumScore;
    [SerializeField, Min(0f)] private float weight = 1f;
    [SerializeField] private bool switchable = true;
    [SerializeField] private ObstacleSlot[] slots = Array.Empty<ObstacleSlot>();

    public int RowCount => slots.Length;

    public float GetWeight(double score) => RowCount > 0 && score >= minimumScore ? weight : 0f;


    public ObstacleSet Generate(Lanes lanes, ItemPoolManager poolManager, System.Random random)
    {
        var laneIndexMap = switchable ? this.GetRandomLanes(random) : new int[] { 0, 1, 2 };
        var elements = new List<RunElement>();
        for (int i = 0; i < RowCount; i++)
        {
            var slot = slots[i];
            if (slot.bot != null)
            {
                var item1 = poolManager.GetItem(slot.bot);
                lanes.GetLane(laneIndexMap[0]).AddElement(item1, i);
                elements.Add(item1);
            }
            if (slot.mid != null)
            {
                var item2 = poolManager.GetItem(slot.mid);
                lanes.GetLane(laneIndexMap[1]).AddElement(item2, i);
                elements.Add(item2);
            }
            if (slot.top != null)
            {
                var item3 = poolManager.GetItem(slot.top);
                lanes.GetLane(laneIndexMap[2]).AddElement(item3, i);
                elements.Add(item3);
            }
        }
        return new ObstacleSet(elements, RowCount);
    }

    private int[] GetRandomLanes(System.Random random)
    {
        int startIndex = random.Next(0, 2);
        bool reverse = random.NextDouble() > 0.5f;

        return reverse ? new int[] { startIndex, (startIndex + 1) % 3, (startIndex + 2) % 3 }
        : new int[] { (startIndex + 2) % 3, (startIndex + 1) % 3, startIndex };
    }
}
