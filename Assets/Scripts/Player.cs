using UnityEngine;
using UnityEngine.InputSystem;

public class Player : MonoBehaviour
{
    private static readonly int RunState = Animator.StringToHash("Base Layer.Run");
    private static readonly int LaneChangeState = Animator.StringToHash("Base Layer.LaneChange");
    private static readonly int JumpState = Animator.StringToHash("Base Layer.Jump");
    private static readonly int JumpTrigger = Animator.StringToHash("Jump");

    [Header("Stats")]
    [SerializeField] int initial_health = 3;
    [SerializeField] float swap_lane_speed = 30f; 
    [SerializeField] float invincibility_frame_time = 1f;
    [SerializeField, Min(0f)] private float jumpHeight = 1.75f;

    [Header("References")]
    [SerializeField] Lanes lanes;
    [SerializeField] private Transform jumpPivot;

    private PlayerController actions;
    private Animator animator;
    private int currentLaneIndex = 1;

    public int CurrentHealth { get; private set; }

    private Vector3? targetPos;
    private float groundedLocalHeight;

    void Awake()
    {
        animator = GetComponentInChildren<Animator>(true);
        if (jumpPivot != null) groundedLocalHeight = jumpPivot.localPosition.y;
        actions = new PlayerController();
        actions.Player.Move.performed += Move;
        actions.Player.Jump.performed += Jump;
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
        SetJumpOffset(0f);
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

    void LateUpdate()
    {
        if (targetPos.HasValue)
        {
            Vector3 destination = targetPos.Value;
            Vector3 lanePosition = Vector3.MoveTowards(transform.position, destination, swap_lane_speed * Time.deltaTime);
            if (Vector3.Distance(lanePosition, destination) <= 0.005f)
            {
                lanePosition = destination;
                targetPos = null;
            }
            transform.position = lanePosition;
        }

        SetJumpOffset(GetJumpOffset());
    }

    private void SetJumpOffset(float offset)
    {
        if (jumpPivot == null) return;

        Vector3 position = jumpPivot.localPosition;
        float height = groundedLocalHeight + offset;
        if (position.y == height) return;

        position.y = height;
        jumpPivot.localPosition = position;
    }

    private float GetJumpOffset()
    {
        if (animator == null || !animator.isInitialized) return 0f;

        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        if (state.fullPathHash != JumpState) return 0f;

        float progress = Mathf.Clamp01(state.normalizedTime);
        return 4f * jumpHeight * progress * (1f - progress);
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

    private void Jump(InputAction.CallbackContext context)
    {
        if (animator == null || !animator.isInitialized) return;

        int state = animator.GetCurrentAnimatorStateInfo(0).fullPathHash;
        if (state == RunState || state == LaneChangeState)
        {
            animator.SetTrigger(JumpTrigger);
        }
    }
}
