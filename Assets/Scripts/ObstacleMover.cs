using UnityEngine;

/// <summary>
/// Places this obstacle just outside the right edge of the camera, moves it
/// left, and destroys it after it has left the screen.
/// </summary>
public sealed class ObstacleMover : MonoBehaviour
{
    [SerializeField, Min(0f)] private float speed = 5f;
    [SerializeField, Min(0f)] private float spawnOffset = 0.5f;
    [SerializeField, Min(0f)] private float despawnOffset = 1f;

    private Camera targetCamera;

    private void Start()
    {
        targetCamera = Camera.main;
        if (targetCamera == null)
        {
            Debug.LogError("ObstacleMover requires a MainCamera-tagged camera.", this);
            enabled = false;
            return;
        }

        Vector3 position = transform.position;
        Vector3 rightEdge = targetCamera.ViewportToWorldPoint(
            new Vector3(1f, 0f, Mathf.Abs(targetCamera.transform.position.z - position.z)));
        position.x = rightEdge.x + spawnOffset;
        transform.position = position;
    }

    private void Update()
    {
        transform.Translate(Vector3.left * (speed * Time.deltaTime), Space.World);

        Vector3 leftEdge = targetCamera.ViewportToWorldPoint(
            new Vector3(0f, 0f, Mathf.Abs(targetCamera.transform.position.z - transform.position.z)));
        if (transform.position.x < leftEdge.x - despawnOffset)
            Destroy(gameObject);
    }
}
