using UnityEngine;

public sealed class CoinWithHeartChance : MonoBehaviour
{
    [SerializeField] private GameObject heartPrefab;
    [Tooltip("X: current lives / maximum lives. Y: probability of spawning a heart (0 to 1).")]
    [SerializeField] private AnimationCurve heartChanceByHealth = AnimationCurve.Linear(0f, 0.3f, 1f, 0f);

    internal GameObject Resolve(float healthFraction, System.Random random)
    {
        float chance = Mathf.Clamp01(heartChanceByHealth.Evaluate(Mathf.Clamp01(healthFraction)));
        if (heartPrefab == null || chance <= 0f || random.NextDouble() >= chance)
            return gameObject;

        GameObject heart = Instantiate(heartPrefab, transform.parent, false);
        heart.transform.SetLocalPositionAndRotation(transform.localPosition, transform.localRotation);
        heart.transform.localScale = transform.localScale;
        gameObject.SetActive(false);
        Destroy(gameObject);
        return heart;
    }
}
