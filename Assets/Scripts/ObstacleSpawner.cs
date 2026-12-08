
using Assets.Scripts;
using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;

public class ObstacleSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Game game;
    [SerializeField] private Lanes lanes;
    [SerializeField] private ObstaclePattern[] patterns;
    [SerializeField] private ItemPoolManager pool;

    [Header("Gameplay")]
    [SerializeField] private float x_despawn_position = -20f;
    [SerializeField] private float min_speed = 15f;
    [SerializeField] private float max_speed = 40f;


    public int RunSeed { get; private set; }

    private System.Random random;
    private ObstaclePattern currentPattern;

    private List<RunElement> elements = new List<RunElement>();

    private void OnEnable()
    {
        RunSeed = System.Guid.NewGuid().GetHashCode();
        random = new System.Random(RunSeed);
    }

    private float time = 0f;

    private void Update()
    {
        if (game.IsRunSuspended) return;

        for (int i = 0; i < elements.Count; i++)
        {
            var rate = Mathf.Clamp01((float)game.Score / 2000f);
            var speed = Mathf.Lerp(min_speed, max_speed, rate);
            elements[i].transform.position += speed * Time.deltaTime * Vector3.left;
        }
    }

    private void LateUpdate()
    {
        if (game.IsRunSuspended) return;

        // Generate pattern
        double score = game.Score;
        if (currentPattern == null) {
            currentPattern = SelectPattern(score);
            var newPatternItems = currentPattern.Generate(lanes, pool, random);
            elements.AddRange(newPatternItems);
        }

        time += Time.deltaTime;
        if (time > 1f)
        {
            time = 0f;
            currentPattern = null;
        }

        // Recycle items
        RecycleRunElements();
    }

    private void RecycleRunElements()
    {
        for(int i = elements.Count - 1; i >= 0; i--)
        {
            if (elements[i].transform.position.x < x_despawn_position)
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
