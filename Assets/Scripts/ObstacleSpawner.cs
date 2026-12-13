
using Assets.Scripts;
using UnityEngine;
using System.Collections.Generic;

public class ObstacleSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Game game;
    [SerializeField] private Lanes lanes;
    [SerializeField] private ObstaclePattern[] patterns;
    [SerializeField] private ItemPoolManager pool;
    [SerializeField] private List<RoadScroller> roadScrollers;

    [Header("Pickups")]
    [SerializeField] private RunElement coin;
    [SerializeField] private RunElement heart;
    [SerializeField, Range(0f, 1f)] private float heartChance = .04f;

    [Header("Gameplay")]
    [SerializeField] private float x_despawn_position = -20f;
    [SerializeField] private float min_speed = 15f;
    [SerializeField] private float max_speed = 40f;
    [SerializeField, Min(1f)] private float distanceAtMaxSpeed = 2500f;


    public int RunSeed { get; private set; }

    private System.Random random;
    private float distanceUntilNextPattern;

    private readonly List<RunElement> elements = new List<RunElement>();

    private void OnEnable()
    {
        RunSeed = System.Guid.NewGuid().GetHashCode();
        random = new System.Random(RunSeed);
    }

    private void Update()
    {
        if (game.IsRunSuspended) return;

        float rate = (float)(game.DistanceTraveled / distanceAtMaxSpeed);
        float distance = Mathf.Lerp(min_speed, max_speed, rate) * Time.deltaTime;
        game.RecordDistance(distance);
        distanceUntilNextPattern -= distance;
        foreach (var element in elements)
            element.transform.position += distance * Vector3.left;

        foreach (var roadScroller in roadScrollers)
            roadScroller.Scroll(distance);
    }

    private void LateUpdate()
    {
        if (game.IsRunSuspended) return;

        RecycleRunElements();
        if (distanceUntilNextPattern <= 0f)
        {
            var pattern = SelectPattern(game.Score);
            pattern.Generate(lanes, pool, random, elements, coin, heart, heartChance);
            distanceUntilNextPattern = pattern.RowCount * Lane.RowSpacing;
        }
    }

    private void RecycleRunElements()
    {
        for(int i = elements.Count - 1; i >= 0; i--)
        {
            if (!elements[i].gameObject.activeSelf || elements[i].transform.position.x < x_despawn_position)
            {
                pool.ReleaseItem(elements[i]);
                elements.RemoveAt(i);
            }
        }
    }

    private ObstaclePattern SelectPattern(double score)
    {
        double totalWeight = 0;
        foreach (ObstaclePattern pattern in patterns)
        {
            if (pattern != null)
                totalWeight += pattern.GetWeight(score);
        }

        double roll = random.NextDouble() * totalWeight;
        foreach (ObstaclePattern pattern in patterns)
        {
            if (pattern == null)
                continue;

            roll -= pattern.GetWeight(score);
            if (roll < 0)
                return pattern;
        }

        return patterns[0];
    }
}
