using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.U2D.Animation;

public class Player : MonoBehaviour
{
    internal static SpriteLibraryAsset RunSkin { private get; set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRunSkin()
    {
        RunSkin = null;
    }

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
    private Rigidbody2D body;
    private Lane collisionLane;
    private int currentLaneIndex = 1;
    private int previousLaneIndex;

    public int CurrentHealth { get; private set; }

    private Vector2? targetPos;
    private Vector2 laneChangeOrigin;
    private float groundedLocalHeight;

    void Awake()
    {
        animator = GetComponentInChildren<Animator>(true);
        body = GetComponent<Rigidbody2D>();
        if (jumpPivot != null) groundedLocalHeight = jumpPivot.localPosition.y;
        actions = new PlayerController();
        actions.Player.Move.performed += Move;
        actions.Player.Jump.performed += Jump;
    }

    void Start()
    {
        if (RunSkin != null)
            PlayerAppearance.ApplySkin(GetComponentInChildren<SpriteLibrary>(), RunSkin);

        CurrentHealth = initial_health;
        UpdateLanePosition(0f);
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
        if (collisionLane != null && other.gameObject.layer == collisionLane.ObstacleLayer && other.CompareTag("Obstacle"))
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
        UpdateLanePosition(Time.deltaTime);
        SetJumpOffset(GetJumpOffset());
    }

    private void UpdateLanePosition(float deltaTime)
    {
        Lane lane = lanes.GetLane(currentLaneIndex);

        Vector2 position = transform.position;
        float depth = lane.Depth;

        if (targetPos.HasValue)
        {
            Vector2 destination = targetPos.Value;
            position = Vector2.MoveTowards(position, destination, swap_lane_speed * deltaTime);
            float remaining = Vector2.Distance(position, destination);
            if (remaining <= 0.005f)
            {
                position = destination;
                targetPos = null;
            }
            else
            {
                Lane previousLane = lanes.GetLane(previousLaneIndex);
                float distance = Vector2.Distance(laneChangeOrigin, destination);
                float progress = distance > 0f ? 1f - remaining / distance : 1f;
                depth = Mathf.Lerp(previousLane.Depth, depth, progress);
                if (progress < .5f) lane = previousLane;
            }
        }

        Vector3 lanePosition = new Vector3(position.x, position.y, depth);
        if (transform.position != lanePosition) transform.position = lanePosition;

        if (collisionLane != lane)
        {
            collisionLane = lane;
            body.includeLayers = lane.ObstacleLayer;
        }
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
        int fromLane = currentLaneIndex;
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

        previousLaneIndex = fromLane;
        laneChangeOrigin = transform.position;
        targetPos = lanes.GetLane(currentLaneIndex).PlayerPosition;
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
