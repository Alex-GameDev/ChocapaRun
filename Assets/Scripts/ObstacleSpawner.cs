using System;
using UnityEngine;

public class ObstacleSpawner : MonoBehaviour
{
    [SerializeField] float spawnInterval = 1.0f;

    [SerializeField] Transform obstaclePrefab;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void InstantiateObstacle()
    {
        var obj = Instantiate(obstaclePrefab);
    }
}
