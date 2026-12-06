using UnityEngine;

public class Basketball : MonoBehaviour
{
    [SerializeField] float rotation_speed = 30f;

    void Update()
    {
        transform.Rotate(Vector3.forward, rotation_speed * Time.deltaTime);
    }
}
