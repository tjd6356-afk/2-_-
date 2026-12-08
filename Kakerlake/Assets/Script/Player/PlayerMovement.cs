using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float rotationSpeed = 10f;

    [Header("Stats")]
    [SerializeField] private PlayerStats playerStats;

    [Header("Jump")]
    [SerializeField] private float jumpHeight = 1.5f;
    [SerializeField] private float gravity = -20f;

    [Header("Glide (Warlock Strafe Glide)")]
    [SerializeField] private float glideGravity = -4f;        // 활공 중일 때의 가벼운 중력
    [SerializeField] private float maxGlideDuration = 3f;     // 활공 최대 유지 시간
    [SerializeField] private float maxGlideFallSpeed = -2.5f; // 활공 중 최대 낙하 속도 (천천히 떨어지게)

    [Header("Melee Attack Motion")]
    [SerializeField]
    private MeleeAttackMotion meleeAttackMotion; // 테스트 무기 내려치기 모드에서 이동에 사용하는 함수

    private bool meleeMotionActive;

    private bool isGliding = false;
    private float currentGlideTime = 0f;

    [Header("Ground Check")]
    [SerializeField] private float groundCheckDistance = 0.08f;
    [SerializeField] private float groundCheckRadiusMultiplier = 0.9f;

    [Header("Camera")]
    [SerializeField] private Transform cameraTransform;

    [SerializeField] private ThirdPersonCamera thirdPersonCamera;

    [SerializeField] private float aimRotationSpeed = 20f;

    [Header("Dash")]
    [SerializeField] private float dashSpeed = 18f;
    [SerializeField] private float dashDuration = 0.18f;
    [SerializeField] private float dashCooldown = 0.5f;

    [Header("Wire")]
    [SerializeField] private WireController wireController;

    [Header("Wire Release Momentum")]
    [SerializeField] private float wireAirDeceleration = 1.5f;
    [SerializeField] private float wireGroundDeceleration = 12f;

    [Header("Weapon Facing Lock")]
    [SerializeField] private PlayerWeaponManager weaponManager;
    [Tooltip("여기에 등록된 무기 타입을 들고 있으면 조준(우클릭)하지 않아도 항상 카메라 정면을 바라봅니다.")]
    [SerializeField] private List<WeaponType> lockFacingWeaponTypes = new List<WeaponType>();

    [Header("Animation")]
    [SerializeField] private Animator animator;
    private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
    private bool hasMoveInput;

    [Header("Dialogue")]
    [SerializeField] private DialogueManager dialogueManager;

    private Vector3 wireHorizontalVelocity;

    private bool isDashing;
    private float nextDashTime;

    private Vector3 dashDirection;

    private CharacterController controller;

    private float verticalVelocity;

    // 현재 Ground 태그 오브젝트에 닿아있는가?
    private bool isGrounded;

    public bool isSwingingByWeapon;


    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (meleeAttackMotion == null)
        {
            meleeAttackMotion = GetComponent<MeleeAttackMotion>();
        }

        if (playerStats == null)
        {
            playerStats = GetComponent<PlayerStats>();
        }

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        if (thirdPersonCamera == null && cameraTransform != null)
        {
            thirdPersonCamera = cameraTransform.GetComponent<ThirdPersonCamera>();
        }

        if (wireController == null)
        {
            wireController = GetComponent<WireController>();
        }

        if (weaponManager == null)
        {
            weaponManager = GetComponent<PlayerWeaponManager>();
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (dialogueManager == null)
        {
            dialogueManager = FindFirstObjectByType<DialogueManager>();
        }
    }

    private void OnDisable()
    {
        hasMoveInput = false;
        meleeMotionActive = false;
        isGliding = false;

        if (isDashing)
        {
            CancelInvoke(nameof(EndDash));
            isDashing = false;
        }

        SetMovingAnimation(false);
    }

    private void LateUpdate()
    {
        // 내려치기 및 회전 베기 중
        // 기존 카메라 방향 회전 방지
        if (meleeMotionActive)
            return;

        if (dialogueManager != null && dialogueManager.IsDialogueOpen)
            return;

        RotateWhileAiming();
    }

    private void Update()
    {
        meleeMotionActive = false;

        // 다이얼로그가 열린 상태면 걷기 입력과 모션을 즉시 해제
        if (dialogueManager != null && dialogueManager.IsDialogueOpen)
        {
            hasMoveInput = false;

            if (isDashing)
            {
                CancelInvoke(nameof(EndDash));
                isDashing = false;
            }

            CheckGround();
            JumpAndGravity();
            ApplyWireMomentum();
            SetMovingAnimation(false);
            return;
        }

        // Wire 이동 중
        if (wireController != null &&
            wireController.IsControllingMovement)
        {
            SetMovingAnimation(false);
            return;
        }

        // TestWeapon 근접 공격 이동
        if (meleeAttackMotion != null &&
            meleeAttackMotion.TryGetAttackVelocity(
                Time.deltaTime,
                out Vector3 attackVelocity
            ))
        {
            meleeMotionActive = true;

            if (isDashing)
            {
                CancelInvoke(nameof(EndDash));
                EndDash();
            }

            CheckGround();
            controller.Move(attackVelocity * Time.deltaTime);
            JumpAndGravity();
            ApplyWireMomentum();
            SetMovingAnimation(false);
            return;
        }

        // 기존 무기 이동 제한
        if (isSwingingByWeapon)
        {
            SetMovingAnimation(false);
            return;
        }

        // 기존 Player Movement
        CheckGround();
        CheckDashInput();

        if (isDashing)
        {
            DashMove();
            SetMovingAnimation(false);
            return;
        }

        Move();
        JumpAndGravity();
        ApplyWireMomentum();

        // 땅에 닿아 있고 이동 키를 누르고 있을 때만 Move 모션 재생
        SetMovingAnimation(isGrounded && hasMoveInput);
    }

    private void SetMovingAnimation(bool isMoving)
    {
        if (animator != null)
        {
            animator.SetBool(IsMovingHash, isMoving);
        }
    }

    // =========================================================
    // Ground 태그 검사
    // =========================================================

    private void CheckGround()
    {
        isGrounded = false;

        // 점프해서 위로 올라가는 중이라면
        // 발이 아직 바닥 근처더라도 Ground로 인정하지 않는다.
        if (verticalVelocity > 0.1f)
        {
            return;
        }

        Vector3 controllerCenter =
            transform.TransformPoint(controller.center);

        float checkRadius =
            controller.radius * groundCheckRadiusMultiplier;

        // CharacterController의 가장 아래쪽 계산
        Vector3 groundCheckPosition =
            controllerCenter +
            Vector3.down *
            (
                controller.height / 2f
                - checkRadius
                + groundCheckDistance
            );

        Collider[] colliders =
            Physics.OverlapSphere(
                groundCheckPosition,
                checkRadius,
                ~0,
                QueryTriggerInteraction.Ignore
            );

        foreach (Collider hit in colliders)
        {
            // 자기 자신의 Collider는 무시
            if (hit.transform == transform ||
                hit.transform.IsChildOf(transform))
            {
                continue;
            }

            // Ground 태그만 땅으로 인정
            if (hit.CompareTag("Ground"))
            {
                isGrounded = true;
                break;
            }
        }
    }

    // =========================================================
    // 이동
    // =========================================================

    private void Move()
    {
        if (cameraTransform == null)
            return;

        Vector2 input = GetMovementInput();
        input = Vector2.ClampMagnitude(input, 1f);

        hasMoveInput = input.sqrMagnitude > 0.01f;

        Vector3 cameraForward = cameraTransform.forward;
        Vector3 cameraRight = cameraTransform.right;

        cameraForward.y = 0f;
        cameraRight.y = 0f;

        cameraForward.Normalize();
        cameraRight.Normalize();

        Vector3 moveDirection =
            cameraForward * input.y +
            cameraRight * input.x;

        controller.Move(
            moveDirection *
            playerStats.MoveSpeed *
            Time.deltaTime
        );

        // 일반 상태일 때만 이동 방향으로 회전
        if (!IsFacingLockedToCamera() &&
            moveDirection.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(moveDirection);

            transform.rotation =
                Quaternion.Slerp(
                    transform.rotation,
                    targetRotation,
                    rotationSpeed * Time.deltaTime
                );
        }
    }

    // =========================================================
    // 점프 + 중력
    // =========================================================

    private void JumpAndGravity()
    {
        // Ground에 있을 때 아래로 계속 떨어지는 현상 방지 및 활공 쿨타임 초기화
        if (isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
            isGliding = false;
            currentGlideTime = maxGlideDuration; // 땅에 닿으면 활공 게이지 100% 회복
        }

        // 스페이스바 입력 처리 (다이얼로그가 열려 있을 때는 점프/활공 입력 무시)
        bool canJumpInput = dialogueManager == null || !dialogueManager.IsDialogueOpen;

        if (canJumpInput && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            if (isGrounded)
            {
                // 1. 땅에 있을 때 : 기본 점프
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                isGrounded = false;
            }
            else
            {
                // 2. 공중에 있을 때 : 활공 ON/OFF 토글 (제어 활공)
                // 남은 시간이 있을 때만 켤 수 있음
                if (currentGlideTime > 0f)
                {
                    isGliding = !isGliding;
                }
            }
        }

        // 활공 지속 시간 깎기
        if (isGliding)
        {
            currentGlideTime -= Time.deltaTime;

            // 시간이 다 되면 강제로 활공 종료
            if (currentGlideTime <= 0f)
            {
                isGliding = false;
            }
        }

        // 중력 계산 (활공 켜짐 vs 꺼짐)
        if (isGliding)
        {
            // 활공 중: 매우 약한 중력 적용 (체공 시간 증가)
            verticalVelocity += glideGravity * Time.deltaTime;

            // 떨어지는 도중 활공을 켰을 때(위로 못 올라감) 천천히 낙하하도록 속도 제한
            if (verticalVelocity < maxGlideFallSpeed)
            {
                verticalVelocity = maxGlideFallSpeed;
            }
        }
        else
        {
            // 평상시: 기본 묵직한 중력 적용
            verticalVelocity += gravity * Time.deltaTime;
        }

        // 최종 수직 이동 적용
        controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);
    }

    // =========================================================
    // Scene에서 Ground 검사 영역 확인
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        CharacterController characterController =
            GetComponent<CharacterController>();

        if (characterController == null)
            return;

        Vector3 controllerCenter =
            transform.TransformPoint(
                characterController.center
            );

        float checkRadius =
            characterController.radius *
            groundCheckRadiusMultiplier;

        Vector3 groundCheckPosition =
            controllerCenter +
            Vector3.down *
            (
                characterController.height / 2f
                - checkRadius
                + groundCheckDistance
            );

        Gizmos.DrawWireSphere(
            groundCheckPosition,
            checkRadius
        );
    }

    private bool IsFacingLockedToCamera()
    {
        if (thirdPersonCamera != null && thirdPersonCamera.IsAiming)
            return true;

        if (weaponManager != null && lockFacingWeaponTypes != null &&
            lockFacingWeaponTypes.Contains(weaponManager.ActiveWeaponType))
            return true;

        return false;
    }

    private void RotateWhileAiming()
    {
        if (thirdPersonCamera == null)
            return;

        if (!IsFacingLockedToCamera())
            return;

        Quaternion targetRotation =
            Quaternion.Euler(
                0f,
                thirdPersonCamera.CurrentYaw,
                0f
            );

        transform.rotation =
            Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                aimRotationSpeed * Time.deltaTime
            );
    }

    private void CheckDashInput()
    {
        if (Keyboard.current == null)
            return;

        if (isDashing)
            return;

        if (Time.time < nextDashTime)
            return;

        Vector2 input = GetMovementInput();

        // 방향키를 아무것도 안 누르고 있다면 대쉬 불가능
        if (input.sqrMagnitude <= 0.01f)
            return;

        bool shiftPressed =
            Keyboard.current.leftShiftKey.wasPressedThisFrame ||
            Keyboard.current.rightShiftKey.wasPressedThisFrame;

        bool directionPressed =
            Keyboard.current.wKey.wasPressedThisFrame ||
            Keyboard.current.aKey.wasPressedThisFrame ||
            Keyboard.current.sKey.wasPressedThisFrame ||
            Keyboard.current.dKey.wasPressedThisFrame;

        bool shiftHeld =
            Keyboard.current.leftShiftKey.isPressed ||
            Keyboard.current.rightShiftKey.isPressed;

        if (!shiftPressed &&
            !(shiftHeld && directionPressed))
        {
            return;
        }

        StartDash(input);
    }

    private Vector2 GetMovementInput()
    {
        Vector2 input = Vector2.zero;

        if (Keyboard.current == null)
            return input;

        if (Keyboard.current.wKey.isPressed)
            input.y += 1f;

        if (Keyboard.current.sKey.isPressed)
            input.y -= 1f;

        if (Keyboard.current.dKey.isPressed)
            input.x += 1f;

        if (Keyboard.current.aKey.isPressed)
            input.x -= 1f;

        return Vector2.ClampMagnitude(
            input,
            1f
        );
    }

    private void StartDash(Vector2 input)
    {
        wireHorizontalVelocity = Vector3.zero;

        if (cameraTransform == null)
            return;

        Vector3 cameraForward = cameraTransform.forward;
        Vector3 cameraRight = cameraTransform.right;

        cameraForward.y = 0f;
        cameraRight.y = 0f;

        cameraForward.Normalize();
        cameraRight.Normalize();

        dashDirection =
            cameraForward * input.y +
            cameraRight * input.x;

        dashDirection.Normalize();

        isDashing = true;

        nextDashTime =
            Time.time +
            dashCooldown;

        Invoke(
            nameof(EndDash),
            dashDuration
        );
    }

    private void DashMove()
    {
        controller.Move(
            dashDirection *
            dashSpeed *
            Time.deltaTime
        );
    }

    private void EndDash()
    {
        isDashing = false;
    }

    public void ReceiveWireReleaseVelocity(Vector3 releaseVelocity)
    {
        wireHorizontalVelocity =
            new Vector3(
                releaseVelocity.x,
                0f,
                releaseVelocity.z
            );

        verticalVelocity = releaseVelocity.y;
    }

    public void ClearWireMomentum()
    {
        wireHorizontalVelocity = Vector3.zero;
    }

    private void ApplyWireMomentum()
    {
        if (wireHorizontalVelocity.sqrMagnitude < 0.001f)
        {
            wireHorizontalVelocity = Vector3.zero;
            return;
        }

        controller.Move(wireHorizontalVelocity * Time.deltaTime);

        if (isGrounded)
        {
            wireHorizontalVelocity = Vector3.Lerp(
                wireHorizontalVelocity,
                Vector3.zero,
                wireGroundDeceleration * Time.deltaTime
            );
        }
        else
        {
            wireHorizontalVelocity = Vector3.MoveTowards(
                wireHorizontalVelocity,
                Vector3.zero,
                wireAirDeceleration * Time.deltaTime
            );
        }
    }

    // =========================================================
    // 외부 충격(넉백, 로켓 점프 등) 적용
    // =========================================================
    public void AddKnockback(Vector3 force, bool resetMomentum = false)
    {
        if (resetMomentum)
        {
            verticalVelocity = 0f;
            wireHorizontalVelocity = Vector3.zero;
        }

        verticalVelocity += force.y;
        wireHorizontalVelocity += new Vector3(force.x, 0f, force.z);

        if (force.y > 0.1f)
        {
            isGrounded = false;
        }
    }

    // =========================================================
    // 낙하 복구 시 이동 상태 초기화
    // =========================================================

    public void ResetFallMotion()
    {
        // 중력 및 낙하 속도 초기화
        verticalVelocity = 0f;


        // 활공 초기화
        isGliding = false;

        currentGlideTime = maxGlideDuration;


        // 대시 초기화
        isDashing = false;

        dashDirection = Vector3.zero;


        // 와이어 이동 관성 초기화
        wireHorizontalVelocity = Vector3.zero;


        // 지면 판정 다시 시작
        isGrounded = false;
    }
}