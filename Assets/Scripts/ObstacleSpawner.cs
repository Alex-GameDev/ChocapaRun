using System;
using System.Collections.Generic;
using UnityEngine;

public class ObstacleSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Game game;
    [SerializeField] private Lanes lanes;
    [SerializeField] private List<ParallaxLayer> parallaxLayers;

    [Header("Powerups")]
    [SerializeField, Min(0.1f)] private float minPowerupInterval = 30f;
    [SerializeField, Min(0.1f)] private float maxPowerupInterval = 120f;

    [Header("Gameplay")]
    [SerializeField] private float x_despawn_position = -20f;
    [SerializeField] private float min_speed = 15f;
    [SerializeField] private float max_speed = 40f;
    [SerializeField, Min(1f)] private float distanceAtMaxSpeed = 2500f;

    public int RunSeed { get; private set; }

    private readonly List<ObstacleTrial> activeTrials = new();
    private readonly List<ObstacleTrial> trials = new();
    private System.Random random;
    private ObstacleTrial nextTrial;
    private float distanceUntilNextTrial;
    private float previousMinDistanceAfter;
    private float remainingPowerupTime;
    private double normalTrialWeight;
    private double powerupTrialWeight;

    private void Start()
    {
        RunSeed = Guid.NewGuid().GetHashCode();
        random = new System.Random(RunSeed);
        foreach (ObstacleTrial trial in game.ObstacleTrials)
        {
            if (trial == null || !trial.gameObject.activeSelf || !trial.enabled ||
                !trial.HasContent || trial.SpawnWeight <= 0f || trials.Contains(trial))
                continue;

            trials.Add(trial);
            if (trial.IsPowerup)
                powerupTrialWeight += trial.SpawnWeight;
            else
                normalTrialWeight += trial.SpawnWeight;
        }

        ScheduleNormalTrial(0f, 0f);
        if (powerupTrialWeight > 0d) StartPowerupInterval();
    }

    private void Update()
    {
        if (game.IsRunSuspended) return;

        float rate = (float)(game.DistanceTraveled / distanceAtMaxSpeed);
        float distance = Mathf.Lerp(min_speed, max_speed, rate) * Time.deltaTime;
        game.RecordDistance(distance);
        distanceUntilNextTrial -= distance;
        if (powerupTrialWeight > 0d) remainingPowerupTime -= Time.unscaledDeltaTime;
        foreach (ObstacleTrial trial in activeTrials)
            trial.transform.position += distance * Vector3.left;

        foreach (ParallaxLayer layer in parallaxLayers)
            layer.SetRunDistance(game.DistanceTraveled);
    }

    private void LateUpdate()
    {
        if (game.IsRunSuspended) return;

        for (int i = activeTrials.Count - 1; i >= 0; i--)
        {
            ObstacleTrial trial = activeTrials[i];
            if (trial.GetHorizontalBounds().Right > x_despawn_position) continue;

            activeTrials.RemoveAt(i);
            Destroy(trial.gameObject);
        }

        ScheduleDuePowerup();
        while (nextTrial != null && distanceUntilNextTrial <= 0f)
        {
            ObstacleTrial trial = Instantiate(nextTrial, transform);
            trial.Place(lanes, random, game.PlayerHealthFraction);
            Physics2D.SyncTransforms();
            var (left, right) = trial.GetHorizontalBounds();

            float spawnX = lanes.GetLane(0).SpawnPosition.x;
            trial.transform.position += (spawnX - left + distanceUntilNextTrial) * Vector3.right;
            activeTrials.Add(trial);

            if (trial.IsPowerup) StartPowerupInterval();
            ScheduleNormalTrial(Mathf.Max(.01f, right - left), trial.MinDistanceAfter);
        }
    }

    private void ScheduleNormalTrial(float width, float minDistanceAfter)
    {
        previousMinDistanceAfter = minDistanceAfter;
        nextTrial = PickTrial(false, normalTrialWeight);
        distanceUntilNextTrial += width + GapBefore(nextTrial);
    }

    private void ScheduleDuePowerup()
    {
        if (powerupTrialWeight <= 0d || remainingPowerupTime > 0f ||
            (nextTrial != null && nextTrial.IsPowerup))
            return;

        ObstacleTrial powerup = PickTrial(true, powerupTrialWeight);
        // Replace the upcoming pattern while keeping the previous pattern's spacing.
        distanceUntilNextTrial = Mathf.Max(0f, distanceUntilNextTrial + GapBefore(powerup) - GapBefore(nextTrial));
        nextTrial = powerup;
    }

    private float GapBefore(ObstacleTrial trial) =>
        trial != null ? Mathf.Max(previousMinDistanceAfter, trial.MinDistanceBefore) : 0f;

    private void StartPowerupInterval()
    {
        float min = Mathf.Max(0.1f, minPowerupInterval);
        float max = Mathf.Max(min, maxPowerupInterval);
        remainingPowerupTime = Mathf.Lerp(min, max, (float)random.NextDouble());
    }

    private ObstacleTrial PickTrial(bool isPowerup, double totalWeight)
    {
        if (totalWeight <= 0d) return null;

        double roll = random.NextDouble() * totalWeight;
        foreach (ObstacleTrial trial in trials)
        {
            if (trial.IsPowerup != isPowerup) continue;

            roll -= trial.SpawnWeight;
            if (roll < 0d) return trial;
        }

        return null;
    }

}
