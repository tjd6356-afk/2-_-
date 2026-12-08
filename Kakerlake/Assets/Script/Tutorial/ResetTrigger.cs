using System.Collections;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class ResetTrigger : MonoBehaviour
{
    // =========================================================
    // References
    // =========================================================

    [Header("References")]

    [Tooltip("플레이어가 다시 등장할 위치")]
    [SerializeField]
    private Transform resetPoint;


    [Tooltip("화면 암전용 CanvasGroup")]
    [SerializeField]
    private CanvasGroup fadeCanvasGroup;


    [Tooltip("플레이어를 따라가는 Main Camera")]
    [SerializeField]
    private Camera mainCamera;


    // =========================================================
    // Fade Settings
    // =========================================================

    [Header("Fade Settings")]

    [Tooltip("화면이 검게 변하는 시간")]
    [Min(0f)]
    [SerializeField]
    private float fadeOutDuration = 0.4f;


    [Tooltip("검은 화면 유지 시간")]
    [Min(0f)]
    [SerializeField]
    private float blackScreenDuration = 1f;


    [Tooltip("화면이 다시 밝아지는 시간")]
    [Min(0f)]
    [SerializeField]
    private float fadeInDuration = 0.6f;


    // =========================================================
    // Reset Settings
    // =========================================================

    [Header("Reset Settings")]

    [Tooltip("ResetPoint의 회전값도 적용할 것인가")]
    [SerializeField]
    private bool resetRotation = false;


    [Tooltip("플레이어가 이동할 때 카메라도 함께 이동")]
    [SerializeField]
    private bool moveCameraWithPlayer = true;


    // =========================================================
    // Runtime
    // =========================================================

    private bool isResetting;

    private bool ownsControlLock;

    private bool movementWasEnabled;


    private PlayerGameplayControl currentPlayerControl;

    private PlayerMovement currentMovement;


    public bool IsResetting =>
        isResetting;


    // =========================================================
    // Awake
    // =========================================================

    private void Awake()
    {
        BoxCollider trigger =
            GetComponent<BoxCollider>();


        trigger.isTrigger = true;


        if (mainCamera == null)
        {
            mainCamera =
                Camera.main;
        }


        SetFadeAlpha(0f);
    }


    // =========================================================
    // Player Trigger
    // =========================================================

    private void OnTriggerEnter(
        Collider other
    )
    {
        if (!isActiveAndEnabled ||
            isResetting)
        {
            return;
        }


        PlayerStats player =
            other.GetComponentInParent<PlayerStats>();


        // Player가 아니거나 이미 죽었다면 무시
        if (player == null ||
            player.IsDead)
        {
            return;
        }


        if (resetPoint == null ||
            fadeCanvasGroup == null)
        {
            Debug.LogError(
                "[ResetTrigger] ResetPoint 또는 " +
                "FadeCanvasGroup이 연결되지 않았습니다."
            );

            return;
        }


        currentPlayerControl =
            player.GetComponent<PlayerGameplayControl>();


        currentMovement =
            player.GetComponent<PlayerMovement>();


        if (currentPlayerControl == null ||
            currentMovement == null)
        {
            Debug.LogError(
                "[ResetTrigger] Player 컴포넌트를 확인하세요."
            );

            return;
        }


        isResetting = true;


        StartCoroutine(
            ResetRoutine(player)
        );
    }


    // =========================================================
    // Reset Routine
    // =========================================================

    private IEnumerator ResetRoutine(
        PlayerStats player
    )
    {
        Debug.Log(
            "[ResetTrigger] 플레이어 낙하 감지"
        );


        // =====================================================
        // Player 조작 잠금
        // =====================================================

        movementWasEnabled =
            currentMovement.enabled;


        ownsControlLock =
            !PlayerGameplayControl.GameplayLocked;


        if (ownsControlLock)
        {
            currentPlayerControl.LockControls();
        }


        // 화면 암전 중 추가 낙하 방지
        currentMovement.enabled = false;


        // =====================================================
        // 화면 암전
        // =====================================================

        yield return FadeTo(
            1f,
            fadeOutDuration
        );


        // =====================================================
        // 검은 화면 유지
        // =====================================================

        yield return new WaitForSecondsRealtime(
            blackScreenDuration
        );


        // =====================================================
        // Player 위치 복구
        // =====================================================

        if (player == null ||
            player.IsDead ||
            resetPoint == null)
        {
            FinishReset();

            yield break;
        }


        TeleportPlayer(player);


        // =====================================================
        // 화면 다시 밝아지기
        // =====================================================

        yield return FadeTo(
            0f,
            fadeInDuration
        );


        // =====================================================
        // Player 조작 복구
        // =====================================================

        FinishReset();


        Debug.Log(
            "[ResetTrigger] 플레이어 복구 완료"
        );
    }


    // =========================================================
    // Teleport
    // =========================================================

    private void TeleportPlayer(
        PlayerStats player
    )
    {
        Transform playerTransform =
            player.transform;


        CharacterController controller =
            player.GetComponent<CharacterController>();


        Vector3 previousPosition =
            playerTransform.position;


        bool controllerWasEnabled =
            controller != null &&
            controller.enabled;


        // =====================================================
        // CharacterController 잠시 비활성화
        // =====================================================

        if (controller != null)
        {
            controller.enabled = false;
        }


        // =====================================================
        // 지정 위치로 이동
        // =====================================================

        playerTransform.position =
            resetPoint.position;


        if (resetRotation)
        {
            playerTransform.rotation =
                resetPoint.rotation;
        }


        // =====================================================
        // 기존 낙하 속도 초기화
        // =====================================================

        if (currentMovement != null)
        {
            currentMovement.ResetFallMotion();
        }


        // CharacterController 복구
        if (controller != null)
        {
            controller.enabled =
                controllerWasEnabled;
        }


        Physics.SyncTransforms();


        // =====================================================
        // Camera 위치 함께 복구
        // =====================================================

        if (moveCameraWithPlayer &&
            ownsControlLock &&
            mainCamera != null)
        {
            Vector3 moveDifference =
                playerTransform.position -
                previousPosition;


            mainCamera.transform.position +=
                moveDifference;
        }


        Debug.Log(
            $"[ResetTrigger] 이동 위치 : " +
            $"{resetPoint.position}"
        );
    }


    // =========================================================
    // Fade
    // =========================================================

    private IEnumerator FadeTo(
        float targetAlpha,
        float duration
    )
    {
        if (fadeCanvasGroup == null)
            yield break;


        float startAlpha =
            fadeCanvasGroup.alpha;


        if (duration <= 0f)
        {
            SetFadeAlpha(targetAlpha);

            yield break;
        }


        float timer = 0f;


        while (timer < duration)
        {
            timer +=
                Time.unscaledDeltaTime;


            float t =
                Mathf.Clamp01(
                    timer / duration
                );


            float smoothT =
                Mathf.SmoothStep(
                    0f,
                    1f,
                    t
                );


            float alpha =
                Mathf.Lerp(
                    startAlpha,
                    targetAlpha,
                    smoothT
                );


            SetFadeAlpha(alpha);


            yield return null;
        }


        SetFadeAlpha(targetAlpha);
    }


    // =========================================================
    // Canvas Alpha
    // =========================================================

    private void SetFadeAlpha(
        float alpha
    )
    {
        if (fadeCanvasGroup == null)
            return;


        fadeCanvasGroup.alpha =
            alpha;


        fadeCanvasGroup.blocksRaycasts =
            alpha > 0.001f;


        fadeCanvasGroup.interactable =
            false;
    }


    // =========================================================
    // Finish Reset
    // =========================================================

    private void FinishReset()
    {
        SetFadeAlpha(0f);


        if (ownsControlLock &&
            currentPlayerControl != null)
        {
            currentPlayerControl.UnlockControls();
        }


        if (currentMovement != null)
        {
            currentMovement.enabled =
                movementWasEnabled;
        }


        currentPlayerControl = null;

        currentMovement = null;

        ownsControlLock = false;

        isResetting = false;
    }


    // =========================================================
    // Disable
    // =========================================================

    private void OnDisable()
    {
        StopAllCoroutines();


        if (isResetting)
        {
            FinishReset();
        }
    }
}