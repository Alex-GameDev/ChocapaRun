using Assets.Scripts;
using System;
using UnityEngine;

[Serializable]
public class ObstacleSlot
{
    public RunElement top;
    public RunElement mid;
    public RunElement bot;

    public ObstacleSlot()
    {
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
}
