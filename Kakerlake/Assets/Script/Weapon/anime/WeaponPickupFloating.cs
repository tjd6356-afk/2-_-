using UnityEngine;

public class WeaponPickupFloating : MonoBehaviour
{
    // =========================================================
    // References
    // =========================================================

    [Header("References")]

    [Tooltip("실제로 움직이고 회전할 무기 모델")]
    [SerializeField]
    private Transform weaponModel;


    // =========================================================
    // Floating
    // =========================================================

    [Header("Floating Settings")]

    [Tooltip("위아래로 움직이는 높이")]
    [Min(0f)]
    [SerializeField]
    private float floatHeight = 0.3f;


    [Tooltip("위아래로 움직이는 속도")]
    [Min(0f)]
    [SerializeField]
    private float floatSpeed = 2f;


    // =========================================================
    // Rotation
    // =========================================================

    [Header("Rotation Settings")]

    [Tooltip("Y축 회전 속도")]
    [SerializeField]
    private float rotationSpeed = 60f;


    // =========================================================
    // Runtime
    // =========================================================

    private Vector3 originalPosition;

    private Quaternion originalRotation;

    private float elapsedTime;


    // =========================================================
    // Awake
    // =========================================================

    private void Awake()
    {
        if (weaponModel == null)
        {
            Debug.LogError(
                "[WeaponPickupFloating] Weapon Model을 연결하세요."
            );

            enabled = false;

            return;
        }


        originalPosition =
            weaponModel.localPosition;


        originalRotation =
            weaponModel.localRotation;
    }


    // =========================================================
    // Update
    // =========================================================

    private void Update()
    {
        if (weaponModel == null)
            return;


        elapsedTime +=
            Time.deltaTime;


        UpdateFloating();

        UpdateRotation();
    }


    // =========================================================
    // 위아래 이동
    // =========================================================

    private void UpdateFloating()
    {
        float height =
            Mathf.Sin(
                elapsedTime * floatSpeed
            ) * floatHeight;


        weaponModel.localPosition =
            originalPosition +
            Vector3.up * height;
    }


    // =========================================================
    // Y축 회전
    // =========================================================

    private void UpdateRotation()
    {
        float angle =
            elapsedTime *
            rotationSpeed;


        weaponModel.localRotation =
            Quaternion.AngleAxis(
                angle,
                Vector3.up
            ) *
            originalRotation;
    }
}