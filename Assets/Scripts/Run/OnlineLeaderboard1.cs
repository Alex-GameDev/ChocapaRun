using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using Unity.Services.Leaderboards;
using Unity.Services.Leaderboards.Models;
using UnityEngine;

public class OnlineLeaderboard
{
    internal const int NameLimit = 24;
    internal const int PageSize = 8;
    internal const string DefaultName = "Jugador";
    private const string EnabledKey = "Leaderboard.PublishScores";
    private const string NameKey = "Leaderboard.PlayerName";
    private const string NameMetadataKey = "playerName";
    private static readonly SemaphoreSlim SubmissionLock = new(1, 1);
    private static Task signIn;

    private readonly string leaderboardId;
    private readonly string environment;

    internal OnlineLeaderboard(string leaderboardId, string environment)
    {
        this.leaderboardId = leaderboardId;
        this.environment = environment;
    }

    internal static bool PublishScores
    {
        get => PlayerPrefs.GetInt(EnabledKey, 0) == 1;
        set => PlayerPrefs.SetInt(EnabledKey, value ? 1 : 0);
    }

    internal static string PlayerName
    {
        get
        {
            string name = PlayerPrefs.GetString(NameKey, "");
            return string.IsNullOrWhiteSpace(name) ? DefaultName : name;
        }
        set => PlayerPrefs.SetString(NameKey, value.Trim());
    }

    internal bool IsConfigured => !string.IsNullOrWhiteSpace(leaderboardId);

    internal async Task SubmitAsync(int score, string playerName)
    {
        await SubmissionLock.WaitAsync();
        try
        {
            await EnsureSignedInAsync();
            await LeaderboardsService.Instance.AddPlayerScoreAsync(leaderboardId, score, new AddPlayerScoreOptions
            {
                Metadata = new Dictionary<string, string> { [NameMetadataKey] = playerName }
            });
        }
        finally
        {
            SubmissionLock.Release();
        }
    }

    internal async Task<LeaderboardScoresPage> GetPageAsync(int offset)
    {
        await EnsureSignedInAsync();
        return await LeaderboardsService.Instance.GetScoresAsync(leaderboardId, new GetScoresOptions
        {
            Offset = offset,
            Limit = PageSize,
            IncludeMetadata = true
        });
    }

    internal static string GetDisplayName(LeaderboardEntry entry)
    {
        if (!string.IsNullOrEmpty(entry.Metadata))
        {
            try
            {
                var name = JObject.Parse(entry.Metadata)[NameMetadataKey];
                if (name?.Type == JTokenType.String && !string.IsNullOrWhiteSpace((string)name))
                    return (string)name;
            }
            catch (JsonException)
            {
                // Older entries may have a different metadata format.
            }
        }

        return string.IsNullOrWhiteSpace(entry.PlayerName) ? DefaultName : entry.PlayerName;
    }

    private Task EnsureSignedInAsync()
    {
        if (signIn == null || signIn.IsCompleted)
            signIn = InitializeAndSignInAsync();

        return signIn;
    }

    private async Task InitializeAndSignInAsync()
    {
        if (!IsConfigured) throw new InvalidOperationException("Falta el ID de la clasificación de UGS.");

        if (UnityServices.State != ServicesInitializationState.Initialized)
            await UnityServices.InitializeAsync(new InitializationOptions().SetEnvironmentName(environment));

        if (!AuthenticationService.Instance.IsAuthorized)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }
}
