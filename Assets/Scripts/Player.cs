using UnityEngine;

public class Player : MonoBehaviour
{

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Obstacle"))
            Debug.Log($"Player ha colisionado con el obstáculo {other.name}.", this);
    }
}
