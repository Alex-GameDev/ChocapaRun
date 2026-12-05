using UnityEngine;
using UnityEngine.InputSystem;

public class Player : MonoBehaviour
{
    [Header("Stats")]
    [SerializeField] int initial_health = 3;
    [SerializeField] float swap_lane_speed = 30f; 
    [SerializeField] float invincibility_frame_time = 1f;

    [Header("References")]
    [SerializeField] Lanes lanes;

    private PlayerController actions;
    private int currentLaneIndex = 1;

    public int CurrentHealth { get; private set; }

    private Vector3? targetPos;

    void Awake()
    {
        actions = new PlayerController();
        actions.Player.Move.performed += Move;
    }

    void Start()
    {
        CurrentHealth = initial_health;
    }

    void OnEnable()
    {
        actions.Player.Enable();
    }

    void OnDisable()
    {
        actions.Player.Disable();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Obstacle"))
        {
            Debug.Log($"Player ha colisionado con el obstáculo {other.name}.", this);
            CurrentHealth--;

            if (CurrentHealth <= 0)
            {
                Debug.Log("Muelto");
            }
        }
    }

    void Update()
    {
        if (targetPos == null) return;

        transform.position = Vector3.MoveTowards(transform.position, targetPos.Value, swap_lane_speed * Time.deltaTime);
        if (Vector3.Distance(transform.position, targetPos.Value) <= 0.005f)
        {
            transform.position = targetPos.Value;
            targetPos = null;
        }
    }

    private void Move(InputAction.CallbackContext context)
    {
        if (targetPos != null) return;

        float dir = context.ReadValue<float>();
        if (dir > 0)
        {
            if (currentLaneIndex >= 2) return;
            currentLaneIndex++;
        }
        else
        {
            if (currentLaneIndex <= 0) return;
            currentLaneIndex--;
        }

        this.targetPos = lanes.GetLane(currentLaneIndex).PlayerPosition;
    }
}
