using Assets.Scripts;
using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ObstacleSlot
{
    public RunElement top;
    public RunElement mid;
    public RunElement bot;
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


    internal void Generate(Lanes lanes, ItemPoolManager pool, System.Random random,
        List<RunElement> elements, RunElement coin, RunElement heart, float heartChance)
    {
        var laneIndexMap = switchable ? this.GetRandomLanes(random) : new int[] { 0, 1, 2 };
        for (int row = 0; row < RowCount; row++)
        {
            var slot = slots[row];
            RunElement[] prefabs = { slot.bot, slot.mid, slot.top };
            int pickupLane = Array.FindIndex(prefabs, prefab => prefab == null);
            if (pickupLane >= 0)
                prefabs[pickupLane] = heart != null && random.NextDouble() < heartChance ? heart : coin;

            for (int lane = 0; lane < prefabs.Length; lane++)
            {
                if (prefabs[lane] == null) continue;

                var item = pool.GetItem(prefabs[lane]);
                lanes.GetLane(laneIndexMap[lane]).AddElement(item, row);
                elements.Add(item);
            }
        }
    }

    private int[] GetRandomLanes(System.Random random)
    {
        int startIndex = random.Next(0, 2);
        bool reverse = random.NextDouble() > 0.5f;

        return reverse ? new int[] { startIndex, (startIndex + 1) % 3, (startIndex + 2) % 3 }
        : new int[] { (startIndex + 2) % 3, (startIndex + 1) % 3, startIndex };
    }
}
