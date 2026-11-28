using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Animator))]
public sealed class PlayerLaneMovement : MonoBehaviour
{
    private const int MiddleLane = 1;
    private const int TopLane = 2;
    private const float ViewportX = 0.25f;
    private const float BottomLaneY = 0.15f;
    private const float TopLaneY = 0.70f;

    private static readonly int WalkState = Animator.StringToHash("Base Layer.Walk");
    private static readonly int JumpState = Animator.StringToHash("Base Layer.Jump");

    [SerializeField] private Camera gameplayCamera;

    private InputAction moveUp;
    private InputAction moveDown;
    private Animator animator;
    private float cameraDepth;
    private int currentLane = MiddleLane;
    private int targetLane = MiddleLane;

    private void Awake()
    {
        moveUp = new InputAction("Move Up", InputActionType.Button, "<Keyboard>/w");
        moveDown = new InputAction("Move Down", InputActionType.Button, "<Keyboard>/s");
    }

    private void OnEnable()
    {
        moveUp.Enable();
        moveDown.Enable();
    }

    private void OnDisable()
    {
        moveUp.Disable();
        moveDown.Disable();
    }

    private void OnDestroy()
    {
        moveUp.Dispose();
        moveDown.Dispose();
    }

    private void Start()
    {
        animator = GetComponent<Animator>();
        cameraDepth = gameplayCamera.WorldToViewportPoint(transform.position).z;
        SetViewportPosition(LaneY(currentLane));
    }

    private void Update()
    {
        if (currentLane != targetLane)
            return;

        bool up = moveUp.WasPressedThisFrame();
        bool down = moveDown.WasPressedThisFrame();
        if (up == down)
            return;

        targetLane = Mathf.Clamp(currentLane + (up ? 1 : -1), 0, TopLane);
        if (targetLane == currentLane)
            return;

        animator.Play(JumpState, 0, 0f);
    }

    private void LateUpdate()
    {
        if (currentLane == targetLane)
        {
            SetViewportPosition(LaneY(currentLane));
            return;
        }

        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        if (state.fullPathHash != JumpState)
            return;

        SetViewportPosition(Mathf.SmoothStep(LaneY(currentLane), LaneY(targetLane), state.normalizedTime));
        if (state.normalizedTime >= 1f)
        {
            currentLane = targetLane;
            animator.Play(WalkState, 0, 0f);
        }
    }

    private static float LaneY(int lane)
    {
        return Mathf.Lerp(BottomLaneY, TopLaneY, lane / (float)TopLane);
    }

    private void SetViewportPosition(float viewportY)
    {
        transform.position = gameplayCamera.ViewportToWorldPoint(new Vector3(ViewportX, viewportY, cameraDepth));
    }
}
