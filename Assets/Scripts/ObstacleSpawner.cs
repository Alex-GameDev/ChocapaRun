
using UnityEngine;

public class ObstacleSpawner : MonoBehaviour
{
    [SerializeField] float spawnInterval = 1.0f;

    [SerializeField] Transform[] obstaclePrefabs;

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
        int rand = Random.Range(0, 3);
        var lane = lanes.GetLane(rand);

        int prefabId = Random.Range(0, obstaclePrefabs.Length);
        var prefab = obstaclePrefabs[prefabId];
        var obj = Instantiate(prefab, lane.SpawnPosition, Quaternion.identity);
        lane.AddElement(obj);
    }
}
