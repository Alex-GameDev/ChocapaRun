using UnityEngine;

public class Game : MonoBehaviour
{
    [Header("Points")]
    [SerializeField] int iron_points = 100;
    [SerializeField] int bronze_points = 220;
    [SerializeField] int silver_points = 370;
    [SerializeField] int gold_points = 500;
    [SerializeField] int platinum_points = 780;
    [SerializeField] int emmerald_points = 1180;
    [SerializeField] int diamond_points = 1730;
    [SerializeField] int master_points = 2480;
    [SerializeField] int grandmaster_points = 3480;

    [SerializeField] double passive_score_speed = 5f;

    private double score = 0f;

    public double Score => score;

    // Update is called once per frame
    void Update()
    {
        score += Time.deltaTime * passive_score_speed;
    }
}
