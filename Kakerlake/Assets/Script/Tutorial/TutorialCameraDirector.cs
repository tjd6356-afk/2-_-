using System.Collections;
using UnityEngine;

public class TutorialCameraDirector : MonoBehaviour
{
    [Header("Camera")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private ThirdPersonCamera thirdPersonCamera;

    [Header("NPC Follow")]
    [SerializeField] private Transform npcFollowPoint;
    [SerializeField] private Transform npcLookTarget;
    [Min(0.01f)] [SerializeField] private float followPositionSpeed = 8f;
    [Min(0.01f)] [SerializeField] private float followRotationSpeed = 10f;

    [Header("Dialogue View")]
    [SerializeField] private Transform dialogueCameraPoint;
    [Min(0f)] [SerializeField] private float dialogueMoveDuration = 0.9f;

    [Header("Weapon View")]
    [SerializeField] private Transform weaponCameraPoint;
    [SerializeField] private Transform weaponLookTarget;
    [Min(0f)] [SerializeField] private float weaponMoveDuration = 1.2f;

    [Header("Gameplay Return")]
    [SerializeField] private Transform gameplayReturnPoint;
    [Min(0f)] [SerializeField] private float returnDuration = 1f;

    private bool prepared;
    private bool ownsCamera;
    private bool following;
    private bool originalCameraScriptEnabled;

    // 반드시 PlayerGameplayControl.LockControls() 전에 호출
    public bool Prepare()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera != null && thirdPersonCamera == null)
            thirdPersonCamera = mainCamera.GetComponent<ThirdPersonCamera>();

        if (mainCamera == null || thirdPersonCamera == null ||
            npcFollowPoint == null || npcLookTarget == null ||
            dialogueCameraPoint == null || weaponCameraPoint == null ||
            weaponLookTarget == null || gameplayReturnPoint == null)
        {
            Debug.LogError("[TutorialCamera] Camera / Camera Points / Look Targets 연결을 확인하세요.", this);
            return false;
        }

        originalCameraScriptEnabled = thirdPersonCamera.enabled;
        prepared = true;
        return true;
    }

    // LockControls 이후 호출: 일반 카메라 대신 이 스크립트가 제어
    public void BeginNPCFollow()
    {
        if (!prepared) return;
        thirdPersonCamera.enabled = false;
        ownsCamera = true;
        following = true;

        Vector3 position = npcFollowPoint.position;
        mainCamera.transform.SetPositionAndRotation(
            position, LookAt(position, npcLookTarget, npcFollowPoint.rotation));
    }

    private void LateUpdate()
    {
        if (!ownsCamera || !following || mainCamera == null ||
            npcFollowPoint == null || npcLookTarget == null) return;

        Transform cam = mainCamera.transform;
        float dt = Time.unscaledDeltaTime;
        Vector3 position = Vector3.Lerp(cam.position, npcFollowPoint.position,
            1f - Mathf.Exp(-followPositionSpeed * dt));
        Quaternion rotation = Quaternion.Slerp(cam.rotation,
            LookAt(position, npcLookTarget, npcFollowPoint.rotation),
            1f - Mathf.Exp(-followRotationSpeed * dt));
        cam.SetPositionAndRotation(position, rotation);
    }

    public IEnumerator MoveToDialogue()
    {
        yield return BlendTo(dialogueCameraPoint, npcLookTarget, dialogueMoveDuration);
    }

    public IEnumerator MoveToWeapon()
    {
        yield return BlendTo(weaponCameraPoint, weaponLookTarget, weaponMoveDuration);
    }

    public IEnumerator MoveToGameplay()
    {
        // 복귀 시 LookAt을 사용하지 않고 기존 플레이용 카메라 각도 사용
        yield return BlendTo(gameplayReturnPoint, null, returnDuration);
    }

    private IEnumerator BlendTo(Transform point, Transform lookTarget, float duration)
    {
        following = false;
        if (!ownsCamera || mainCamera == null || point == null) yield break;

        Transform cam = mainCamera.transform;
        Vector3 startPosition = cam.position;
        Quaternion startRotation = cam.rotation;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (point == null || cam == null) yield break;
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = Mathf.SmoothStep(0f, 1f, t);
            Vector3 position = Vector3.Lerp(startPosition, point.position, eased);
            Quaternion rotation = Quaternion.Slerp(startRotation,
                LookAt(point.position, lookTarget, point.rotation), eased);
            cam.SetPositionAndRotation(position, rotation);
            yield return null;
        }

        if (point != null && cam != null)
            cam.SetPositionAndRotation(point.position,
                LookAt(point.position, lookTarget, point.rotation));
    }

    private Quaternion LookAt(Vector3 position, Transform target, Quaternion fallback)
    {
        if (target == null) return fallback;
        Vector3 direction = target.position - position;
        return direction.sqrMagnitude > 0.0001f
            ? Quaternion.LookRotation(direction, Vector3.up) : fallback;
    }

    public void RestoreGameplayImmediately()
    {
        following = false;
        if (ownsCamera && mainCamera != null && gameplayReturnPoint != null)
            mainCamera.transform.SetPositionAndRotation(
                gameplayReturnPoint.position, gameplayReturnPoint.rotation);
    }

    // UnlockControls() 이후 호출
    public void ReleaseCamera()
    {
        following = false;
        ownsCamera = false;
        if (prepared && thirdPersonCamera != null)
            thirdPersonCamera.enabled = originalCameraScriptEnabled;
        prepared = false;
    }
}
