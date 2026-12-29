using UnityEngine;

public sealed class LeaderboardSettings : ScriptableObject
{
    [SerializeField] private string leaderboardId;
    [SerializeField] private string environment = "production";

    internal OnlineLeaderboard CreateClient() => new(leaderboardId, environment);
}
