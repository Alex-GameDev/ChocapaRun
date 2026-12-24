using System;
using System.Collections.Generic;
using UnityEngine;
using Assets.Scripts;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.SceneManagement;
#endif

public class ObstacleSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Game game;
    [SerializeField] private Lanes lanes;
    [SerializeField] private List<RoadScroller> roadScrollers;
    [SerializeField, HideInInspector] private ObstacleTrial[] trials = Array.Empty<ObstacleTrial>();

    [Header("Pickups")]
    [SerializeField] private RunElement heart;
    [SerializeField, Range(0f, 1f)] private float heartChance = .04f;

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
    private System.Random random;
    private ObstacleTrial nextTrial;
    private float distanceUntilNextTrial;
    private float previousMinDistanceAfter;
    private float remainingPowerupTime;
    private double normalTrialWeight;
    private double powerupTrialWeight;

    private void Start()
    {
#if UNITY_EDITOR
        trials = FindTrialPrefabs();
#endif
        RunSeed = Guid.NewGuid().GetHashCode();
        random = new System.Random(RunSeed);
        foreach (ObstacleTrial trial in trials)
        {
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

        foreach (var roadScroller in roadScrollers)
            roadScroller.Scroll(distance);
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
            trial.Place(lanes, random, heart, heartChance);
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

#if UNITY_EDITOR
    internal static ObstacleTrial[] FindTrialPrefabs()
    {
        var prefabs = new List<ObstacleTrial>();
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Obstacles" });
        Array.Sort(guids, StringComparer.Ordinal);
        foreach (string guid in guids)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            if (prefab != null && prefab.activeSelf &&
                prefab.TryGetComponent(out ObstacleTrial trial) && trial.enabled && trial.HasContent && trial.SpawnWeight > 0f)
                prefabs.Add(trial);
        }

        return prefabs.ToArray();
    }

    internal void SetBuildTrials(ObstacleTrial[] buildTrials) => trials = buildTrials;
#endif
}

#if UNITY_EDITOR
public sealed class ObstacleTrialBuildProcessor : IProcessSceneWithReport
{
    public int callbackOrder => 0;

    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (report == null) return;

        ObstacleTrial[] trials = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (var spawner in root.GetComponentsInChildren<ObstacleSpawner>(true))
            {
                trials ??= ObstacleSpawner.FindTrialPrefabs();
                spawner.SetBuildTrials(trials);
            }
        }
    }
}
#endif
