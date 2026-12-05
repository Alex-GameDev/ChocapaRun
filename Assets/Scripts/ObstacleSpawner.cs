
using UnityEngine;

public class ObstacleSpawner : MonoBehaviour
{
    [SerializeField] float spawnInterval = 1.0f;

    [SerializeField] Transform obstaclePrefab;

    [SerializeField] Lanes lanes;

    float time = 0f;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        time += Time.deltaTime;
        if (time > 1f) {
            InstantiateObstacle();
            time = 0f;
        }
    }

    private void InstantiateObstacle()
    {
        int rand = Random.Range(0, 2);
        var lane = lanes.GetLane(rand);
        var obj = Instantiate(obstaclePrefab, lane.SpawnPosition, Quaternion.identity);
        lane.AddElement(obj);
    }
}
