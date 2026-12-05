using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class TutorialSign : MonoBehaviour
{
    // =========================================================
    // References
    // =========================================================

    [Header("References")]

    [Tooltip("활성화 및 비활성화할 World Space Canvas")]
    [SerializeField]
    private GameObject tutorialCanvas;


    // =========================================================
    // Rotation
    // =========================================================

    [Header("Rotation Settings")]

    [Tooltip("플레이어 방향으로 회전할 것인가")]
    [SerializeField]
    private bool facePlayer = true;


    [Tooltip("플레이어를 바라보는 회전 속도")]
    [SerializeField]
    private float rotationSpeed = 360f;


    [Tooltip("체크하면 Y축으로만 회전")]
    [SerializeField]
    private bool onlyYAxis = true;


    [Tooltip("이미지가 반대로 보이면 체크")]
    [SerializeField]
    private bool invertFacing = false;


    // =========================================================
    // Runtime
    // =========================================================

    private Transform currentPlayer;


    // 플레이어의 Collider가 여러 개일 경우
    // 트리거를 잘못 벗어났다고 판단하는 현상 방지

    private readonly HashSet<Collider> playerColliders =
        new HashSet<Collider>();


    // =========================================================
    // Awake
    // =========================================================

    private void Awake()
    {
        BoxCollider trigger =
            GetComponent<BoxCollider>();


        trigger.isTrigger = true;


        if (tutorialCanvas == null ||
            tutorialCanvas == gameObject ||
            !tutorialCanvas.transform.IsChildOf(transform))
        {
            Debug.LogError(
                "[TutorialSign] 자식 TutorialCanvas를 연결하세요."
            );

            enabled = false;

            return;
        }


        tutorialCanvas.SetActive(false);
    }


    // =========================================================
    // Player Enter
    // =========================================================

    private void OnTriggerEnter(Collider other)
    {
        RegisterPlayer(other);
    }


    private void OnTriggerStay(Collider other)
    {
        RegisterPlayer(other);
    }


    private void RegisterPlayer(Collider other)
    {
        if (!isActiveAndEnabled)
            return;


        PlayerStats player =
            other.GetComponentInParent<PlayerStats>();


        if (player == null || player.IsDead)
            return;


        if (!playerColliders.Add(other))
            return;


        currentPlayer =
            player.transform;


        // 이미 다른 Player Collider가 들어와 있다면 유지
        if (playerColliders.Count > 1)
            return;


        // 등장하는 순간 플레이어 방향으로 회전
        UpdateCanvasRotation(true);


        if (tutorialCanvas != null)
        {
            tutorialCanvas.SetActive(true);
        }


        Debug.Log(
            $"[TutorialSign] 표지판 활성화 : {name}"
        );
    }


    // =========================================================
    // Player Exit
    // =========================================================

    private void OnTriggerExit(Collider other)
    {
        if (!playerColliders.Remove(other))
            return;


        // 모든 Player Collider가 나갔을 때만 닫기
        if (playerColliders.Count == 0)
        {
            HideCanvas();
        }
    }


    // =========================================================
    // LateUpdate
    // =========================================================

    private void LateUpdate()
    {
        if (playerColliders.Count == 0)
            return;


        // Collider 삭제 및 비활성화 대응
        playerColliders.RemoveWhere(
            col => col == null ||
                   !col.enabled ||
                   !col.gameObject.activeInHierarchy
        );


        if (currentPlayer == null ||
            playerColliders.Count == 0)
        {
            HideCanvas();

            return;
        }


        UpdateCanvasRotation(false);
    }


    // =========================================================
    // Canvas Rotation
    // =========================================================

    private void UpdateCanvasRotation(bool instant)
    {
        if (!facePlayer ||
            tutorialCanvas == null ||
            currentPlayer == null)
        {
            return;
        }


        Transform canvasTransform =
            tutorialCanvas.transform;


        // Canvas에서 Player를 향하는 방향
        Vector3 direction =
            currentPlayer.position -
            canvasTransform.position;


        // 위아래로 기울어지지 않도록 제한
        if (onlyYAxis)
        {
            direction.y = 0f;
        }


        if (direction.sqrMagnitude < 0.0001f)
            return;


        // World Space Canvas의 앞면 방향 보정
        if (!invertFacing)
        {
            direction = -direction;
        }


        Quaternion targetRotation =
            Quaternion.LookRotation(
                direction.normalized,
                Vector3.up
            );


        // 처음 등장할 때는 즉시 회전
        if (instant)
        {
            canvasTransform.rotation =
                targetRotation;

            return;
        }


        // 이후에는 부드럽게 회전
        canvasTransform.rotation =
            Quaternion.RotateTowards(
                canvasTransform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
    }


    // =========================================================
    // Hide
    // =========================================================

    private void HideCanvas()
    {
        playerColliders.Clear();

        currentPlayer = null;


        if (tutorialCanvas != null &&
            tutorialCanvas != gameObject &&
            tutorialCanvas.transform.IsChildOf(transform))
        {
            tutorialCanvas.SetActive(false);
        }
    }


    private void OnDisable()
    {
        HideCanvas();
    }
}