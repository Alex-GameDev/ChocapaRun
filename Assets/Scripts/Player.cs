using System;
using System.Collections.Generic;
using Assets.Scripts;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;
using UnityEngine.U2D.Animation;

public class Player : MonoBehaviour
{
    internal const int MaxHealth = 3;

    internal static Character RunCharacter { get; set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRunCharacter()
    {
        RunCharacter = null;
    }

    private static readonly int RunState = Animator.StringToHash("Base Layer.Run");
    private static readonly int LaneChangeState = Animator.StringToHash("Base Layer.LaneChange");
    private static readonly int JumpState = Animator.StringToHash("Base Layer.Jump");
    private static readonly int SlideState = Animator.StringToHash("Base Layer.Slide");
    private static readonly int JumpTrigger = Animator.StringToHash("Jump");
    private static readonly int SlideTrigger = Animator.StringToHash("Slide");

    [Header("Stats")]
    [SerializeField, Range(1, MaxHealth)] int initial_health = MaxHealth;
    [SerializeField] float swap_lane_speed = 30f; 
    [SerializeField, Min(0f)] float invincibility_frame_time = 1f;
    [SerializeField, Min(0f)] private float jumpHeight = 1.75f;
    [SerializeField, Min(0f)] private float jumpBufferDuration = 0.12f;
    [SerializeField, Min(0.1f)] private float slideLandingSpeed = 24f;

    [Header("References")]
    [SerializeField] Lanes lanes;
    [SerializeField] private Transform jumpPivot;
    [SerializeField] private SpriteRenderer mustangVisual;
    [SerializeField] private BoxCollider2D mustangHitbox;

    private PlayerController actions;
    private Animator animator;
    private Rigidbody2D body;
    private CapsuleCollider2D hitbox;
    private Vector2 standingHitboxSize;
    private Vector2 standingHitboxOffset;
    private bool crouching;
    private bool jumpRequested;
    private SpriteLibrary spriteLibrary;
    private SpriteRenderer[] characterRenderers;
    private float[] originalAlphas;
    private double invulnerabilityStartedAt;
    private double invulnerabilityEndsAt;
    private readonly List<Collider2D> wallOverlapResults = new();
    private bool gameplayPaused;
    private bool drivingMustang;
    private Lane collisionLane;
    private int obstacleLayers;
    private int currentLaneIndex = 1;
    private int previousLaneIndex;

    public int CurrentHealth { get; private set; }
    internal Sprite HeadIcon => spriteLibrary.GetSprite("Head", SkinLabel)
        ?? spriteLibrary.GetSprite("Head", PlayerAppearance.DefaultSkinLabel);
    internal Vector3 MojitoIndicatorPosition
    {
        get
        {
            Vector3 position = (jumpPivot != null ? jumpPivot : transform).position;
            if (drivingMustang && mustangVisual != null)
                return new Vector3(position.x, mustangVisual.bounds.max.y + 0.75f, position.z);

            foreach (var renderer in characterRenderers)
            {
                if (renderer.enabled && renderer.gameObject.activeInHierarchy && renderer.sprite != null)
                    position.y = Mathf.Max(position.y, renderer.bounds.max.y);
            }

            return position + Vector3.up * 0.75f;
        }
    }
    internal event Action<int> HealthChanged;
    internal event Action<int> Damaged;
    internal event Action<int> ScorePenaltyIncurred;
    internal event Action CoinCollected;
    internal event Action MojitoCollected;
    internal event Action<MustangPowerup> SteeringWheelCollected;

    private Vector2? targetPos;
    private Vector2 laneChangeOrigin;
    private float groundedLocalHeight;
    private double? bufferedJumpExpiresAt;
    private float? slideLandingOffset;

    private static string SkinLabel => RunCharacter != null ? RunCharacter.SkinLabel : PlayerAppearance.DefaultSkinLabel;

    void Awake()
    {
        animator = GetComponentInChildren<Animator>(true);
        body = GetComponent<Rigidbody2D>();
        spriteLibrary = GetComponentInChildren<SpriteLibrary>();
        characterRenderers = spriteLibrary.GetComponentsInChildren<SpriteRenderer>(true);
        originalAlphas = new float[characterRenderers.Length];
        CurrentHealth = Mathf.Clamp(initial_health, 1, MaxHealth);
        if (jumpPivot != null)
        {
            groundedLocalHeight = jumpPivot.localPosition.y;
            if (jumpPivot.TryGetComponent(out hitbox))
            {
                standingHitboxSize = hitbox.size;
                standingHitboxOffset = hitbox.offset;
            }
        }
        actions = new PlayerController();
        actions.Player.Move.performed += Move;
        actions.Player.Jump.performed += Jump;
        actions.Player.Slide.performed += Slide;
    }

    void Start()
    {
        PlayerAppearance.ApplySkin(spriteLibrary, SkinLabel);

        for (int i = 0; i < lanes.Count; i++)
            obstacleLayers |= 1 << lanes.GetLane(i).ObstacleLayer;

        UpdateLanePosition(0f);
    }

    void OnEnable()
    {
        if (CurrentHealth > 0 && !gameplayPaused) actions.Player.Enable();
    }

    void OnDisable()
    {
        actions.Player.Disable();
        bufferedJumpExpiresAt = null;
        slideLandingOffset = null;
        CancelSlideRequest();
        SetCrouching(false);
        EndInvulnerability();
        SetJumpOffset(0f);
    }

    void OnDestroy() => actions.Dispose();

    internal void SetGameplayPaused(bool paused)
    {
        gameplayPaused = paused;
        if (paused)
        {
            bufferedJumpExpiresAt = null;
            CancelSlideRequest();
            actions.Player.Disable();
        }
        else if (isActiveAndEnabled && CurrentHealth > 0)
            actions.Player.Enable();
    }

    internal void SetMustangActive(bool active)
    {
        if (drivingMustang == active) return;

        drivingMustang = active;
        if (active) EndInvulnerability();
        foreach (var renderer in characterRenderers)
            renderer.forceRenderingOff = active;

        if (mustangVisual != null) mustangVisual.gameObject.SetActive(active);
        if (mustangHitbox != null)
        {
            mustangHitbox.enabled = active;
            if (hitbox != null) hitbox.enabled = !active;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!isActiveAndEnabled || gameplayPaused || CurrentHealth == 0 ||
            collisionLane == null || other.gameObject.layer != collisionLane.ObstacleLayer)
            return;

        if (!other.gameObject.activeInHierarchy) return;

        var item = other.GetComponentInParent<RunElement>();
        if (item != null && item.Kind != RunElementKind.Obstacle)
        {
            item.gameObject.SetActive(false);
            Collect(item);
            return;
        }

        if (item == null && !other.CompareTag("Obstacle")) return;
        if (drivingMustang)
        {
            GameObject obstacle = item != null ? item.gameObject : other.gameObject;
            obstacle.SetActive(false);
            Destroy(obstacle);
            return;
        }

        if (item != null && item.ScorePenalty > 0)
        {
            item.gameObject.SetActive(false);
            ScorePenaltyIncurred?.Invoke(item.ScorePenalty);
            return;
        }

        double now = Time.timeAsDouble;
        if (now < invulnerabilityEndsAt) return;

        TakeDamage(now);
    }

    private void TakeDamage(double now)
    {
        CurrentHealth--;

        if (CurrentHealth == 0)
        {
            bufferedJumpExpiresAt = null;
            slideLandingOffset = null;
            CancelSlideRequest();
            SetCrouching(false);
            EndInvulnerability();
            actions.Player.Disable();
        }
        else if (invincibility_frame_time > 0f)
        {
            EndInvulnerability();
            for (int i = 0; i < characterRenderers.Length; i++)
                originalAlphas[i] = characterRenderers[i].color.a;

            invulnerabilityStartedAt = now;
            invulnerabilityEndsAt = now + invincibility_frame_time;
        }

        HealthChanged?.Invoke(CurrentHealth);
        Damaged?.Invoke(CurrentHealth);
    }

    private void Collect(RunElement item)
    {
        RunElementKind kind = item.Kind;
        if (kind == RunElementKind.Coin)
        {
            CoinCollected?.Invoke();
        }
        else if (kind == RunElementKind.Heart && CurrentHealth < MaxHealth)
        {
            CurrentHealth++;
            HealthChanged?.Invoke(CurrentHealth);
        }
        else if (kind == RunElementKind.Mojito)
        {
            MojitoCollected?.Invoke();
        }
        else if (kind == RunElementKind.SteeringWheel && item.TryGetComponent(out MustangPowerup powerup))
        {
            SteeringWheelCollected?.Invoke(powerup);
        }
    }

    void LateUpdate()
    {
        if (gameplayPaused || CurrentHealth == 0) return;

        jumpRequested = false;
        UpdateLanePosition(Time.deltaTime);
        AnimatorStateInfo state = GetAnimatorState();
        UpdateJumpHeight(state);
        SetCrouching(state.fullPathHash == SlideState);
        if (bufferedJumpExpiresAt is double jumpExpiresAt && (Time.timeAsDouble >= jumpExpiresAt || TryJump()))
            bufferedJumpExpiresAt = null;

        UpdateInvulnerability();
    }

    private void UpdateInvulnerability()
    {
        if (invulnerabilityEndsAt == 0) return;
        double now = Time.timeAsDouble;
        if (now >= invulnerabilityEndsAt)
        {
            EndInvulnerability();
            if (IsOverlappingWall()) TakeDamage(now);
            return;
        }

        float elapsed = (float)(now - invulnerabilityStartedAt);
        float opacity = Mathf.Lerp(.35f, .85f, .5f - .5f * Mathf.Cos(elapsed * 6f * Mathf.PI));
        SetCharacterOpacity(opacity);
    }

    private bool IsOverlappingWall()
    {
        if (drivingMustang || collisionLane == null || hitbox == null || !hitbox.isActiveAndEnabled)
            return false;

        var filter = new ContactFilter2D { useTriggers = true };
        filter.SetLayerMask(1 << collisionLane.ObstacleLayer);

        // The lane position and jump hitbox can move before the next physics step.
        Physics2D.SyncTransforms();
        hitbox.Overlap(filter, wallOverlapResults);
        bool overlapsWall = wallOverlapResults.Exists(static other =>
            other is TilemapCollider2D &&
            other.GetComponentInParent<RunElement>() is { Kind: RunElementKind.Obstacle, ScorePenalty: 0 });
        wallOverlapResults.Clear();
        return overlapsWall;
    }

    private void EndInvulnerability()
    {
        if (invulnerabilityEndsAt == 0) return;

        invulnerabilityEndsAt = 0;
        SetCharacterOpacity(1f);
    }

    private void SetCharacterOpacity(float opacity)
    {
        for (int i = 0; i < characterRenderers.Length; i++)
        {
            Color color = characterRenderers[i].color;
            color.a = originalAlphas[i] * opacity;
            characterRenderers[i].color = color;
        }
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
            int laneMask = 1 << lane.ObstacleLayer;
            body.includeLayers = laneMask;
            body.excludeLayers = obstacleLayers & ~laneMask;
        }
    }

    private void UpdateJumpHeight(AnimatorStateInfo state)
    {
        if (state.fullPathHash == SlideState)
            slideLandingOffset = null;

        float offset = GetJumpOffset(state);
        if (slideLandingOffset is float remainingHeight)
        {
            float nextHeight = Mathf.MoveTowards(remainingHeight, 0f, slideLandingSpeed * Time.deltaTime);
            offset = Mathf.Min(offset, nextHeight);
            slideLandingOffset = offset;
        }

        SetJumpOffset(offset);
        if (slideLandingOffset == 0f && animator != null && animator.isInitialized)
            animator.SetTrigger(SlideTrigger);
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

    private void SetCrouching(bool active)
    {
        if (hitbox == null || crouching == active) return;

        crouching = active;
        float standingHeight = standingHitboxSize.y;
        float height = active ? standingHeight * 0.5f : standingHeight;
        hitbox.size = new Vector2(standingHitboxSize.x, height);
        hitbox.offset = standingHitboxOffset - Vector2.up * ((standingHeight - height) * 0.5f);
    }

    private AnimatorStateInfo GetAnimatorState() => animator != null && animator.isInitialized
        ? animator.GetCurrentAnimatorStateInfo(0)
        : default;

    private float GetJumpOffset(AnimatorStateInfo state)
    {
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
        bufferedJumpExpiresAt = TryJump() ? null : Time.timeAsDouble + jumpBufferDuration;
    }

    private bool TryJump()
    {
        if (slideLandingOffset.HasValue) return false;

        int state = GetAnimatorState().fullPathHash;
        if (state != RunState && state != LaneChangeState && state != SlideState) return false;

        CancelSlideRequest();
        animator.SetTrigger(JumpTrigger);
        jumpRequested = true;
        return true;
    }

    private void Slide(InputAction.CallbackContext context)
    {
        if (jumpRequested || slideLandingOffset.HasValue) return;

        AnimatorStateInfo state = GetAnimatorState();
        if (state.fullPathHash == JumpState)
            slideLandingOffset = GetJumpOffset(state);
        else if (state.fullPathHash == RunState || state.fullPathHash == LaneChangeState)
            animator.SetTrigger(SlideTrigger);
    }

    private void CancelSlideRequest()
    {
        if (animator != null && animator.isInitialized)
            animator.ResetTrigger(SlideTrigger);
    }
}
