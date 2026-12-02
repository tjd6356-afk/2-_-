using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

[RequireComponent(typeof(NavMeshAgent))]
public class TutorialNPCMovement : MonoBehaviour
{
    // =========================================================
    // References
    // =========================================================

    [Header("References")]

    [SerializeField]
    private NavMeshAgent agent;

    [SerializeField]
    private Transform player;


    // =========================================================
    // Waypoints
    // =========================================================

    [Header("Waypoints")]

    [Tooltip("NPC가 순서대로 이동할 위치")]
    [SerializeField]
    private Transform[] waypoints;

    [Tooltip("웨이포인트 도착 판정 거리")]
    [SerializeField]
    private float waypointReachDistance = 0.2f;

    [Tooltip("웨이포인트 주변 NavMesh 탐색 범위")]
    [SerializeField]
    private float navMeshSampleRadius = 1f;


    // =========================================================
    // Movement
    // =========================================================

    [Header("Movement")]

    [Tooltip("씬 시작 시 자동으로 이동할 것인가")]
    [SerializeField]
    private bool startAutomatically = true;

    [Tooltip("씬 진입 후 이동 시작까지 대기 시간")]
    [SerializeField]
    private float startDelay = 0.5f;

    [SerializeField]
    private float moveSpeed = 5f;

    [SerializeField]
    private float acceleration = 20f;

    [SerializeField]
    private float rotationSpeed = 360f;


    // =========================================================
    // Arrival
    // =========================================================

    [Header("Arrival")]

    [Tooltip("도착 후 플레이어를 바라볼 것인가")]
    [SerializeField]
    private bool facePlayerOnArrival = true;

    [Tooltip("도착 후 플레이어를 바라보는 회전 속도")]
    [SerializeField]
    private float arrivalRotationSpeed = 360f;

    [Tooltip("모든 웨이포인트에 도착한 후 실행할 이벤트")]
    [SerializeField]
    private UnityEvent onArrived;


    // =========================================================
    // Runtime
    // =========================================================

    private bool isMoving;

    private bool hasArrived;

    private int currentWaypointIndex;


    public bool IsMoving => isMoving;

    public bool HasArrived => hasArrived;


    // =========================================================
    // Awake
    // =========================================================

    private void Awake()
    {
        if (agent == null)
        {
            agent =
                GetComponent<NavMeshAgent>();
        }

        agent.speed = moveSpeed;

        agent.acceleration = acceleration;

        agent.angularSpeed = rotationSpeed;

        agent.stoppingDistance = 0f;

        agent.updateRotation = true;
    }


    // =========================================================
    // Start
    // =========================================================

    private void Start()
    {
        FindPlayer();

        if (startAutomatically)
        {
            BeginApproach();
        }
    }


    private void FindPlayer()
    {
        if (player != null)
            return;

        PlayerStats playerStats =
            FindFirstObjectByType<PlayerStats>();

        if (playerStats != null)
        {
            player =
                playerStats.transform;
        }
    }


    // =========================================================
    // 이동 시작
    // =========================================================

    public void BeginApproach()
    {
        if (isMoving || hasArrived)
            return;

        if (agent == null ||
            !agent.isActiveAndEnabled ||
            !agent.isOnNavMesh)
        {
            Debug.LogError(
                "[TutorialNPC] NavMeshAgent 설정을 확인하세요."
            );

            return;
        }

        if (waypoints == null ||
            waypoints.Length == 0)
        {
            Debug.LogError(
                "[TutorialNPC] Waypoint가 없습니다."
            );

            return;
        }

        isMoving = true;

        currentWaypointIndex = 0;

        StartCoroutine(
            MoveWaypointRoutine()
        );
    }


    // =========================================================
    // Waypoint 이동
    // =========================================================

    private IEnumerator MoveWaypointRoutine()
    {
        agent.isStopped = true;

        agent.ResetPath();

        // 씬 진입 후 잠시 대기
        yield return new WaitForSeconds(
            Mathf.Max(0f, startDelay)
        );

        // ==========================================
        // 모든 Waypoint 순서대로 이동
        // ==========================================

        for (int i = 0; i < waypoints.Length; i++)
        {
            currentWaypointIndex = i;

            Transform target = waypoints[i];

            if (target == null)
            {
                StopWithError(
                    $"Waypoint {i + 1}이 비어 있습니다."
                );

                yield break;
            }

            if (!agent.isActiveAndEnabled ||
                !agent.isOnNavMesh)
            {
                StopWithError(
                    "NPC가 NavMesh 위에 없습니다."
                );

                yield break;
            }

            // ======================================
            // Waypoint 근처의 NavMesh 위치 탐색
            // ======================================

            NavMeshQueryFilter filter =
                new NavMeshQueryFilter
                {
                    agentTypeID = agent.agentTypeID,
                    areaMask = agent.areaMask
                };

            if (!NavMesh.SamplePosition(
                    target.position,
                    out NavMeshHit navHit,
                    navMeshSampleRadius,
                    filter))
            {
                StopWithError(
                    $"{target.name} 주변에 NavMesh가 없습니다."
                );

                yield break;
            }

            // 중간 지점에서는 달리기 유지
            // 마지막 지점에서는 자연스럽게 감속

            agent.autoBraking =
                i == waypoints.Length - 1;

            agent.isStopped = false;

            if (!agent.SetDestination(navHit.position))
            {
                StopWithError(
                    $"{target.name} 이동 실패"
                );

                yield break;
            }

            Debug.Log(
                $"[TutorialNPC] {target.name} 이동 시작"
            );

            yield return null;

            // ======================================
            // 목적지 도착까지 기다림
            // ======================================

            while (true)
            {
                if (!agent.isActiveAndEnabled ||
                    !agent.isOnNavMesh)
                {
                    StopWithError(
                        "이동 중 NavMesh 연결이 끊겼습니다."
                    );

                    yield break;
                }

                if (!agent.pathPending)
                {
                    if (agent.pathStatus !=
                        NavMeshPathStatus.PathComplete)
                    {
                        StopWithError(
                            $"{target.name}까지 이동할 경로가 없습니다."
                        );

                        yield break;
                    }

                    if (agent.remainingDistance <=
                        waypointReachDistance)
                    {
                        break;
                    }
                }

                yield return null;
            }

            Debug.Log(
                $"[TutorialNPC] {target.name} 도착"
            );
        }

        // ==========================================
        // 모든 Waypoint 이동 완료
        // ==========================================

        agent.isStopped = true;

        agent.ResetPath();

        agent.velocity = Vector3.zero;


        // ==========================================
        // 플레이어 바라보기
        // ==========================================

        FindPlayer();

        if (facePlayerOnArrival && player != null)
        {
            yield return StartCoroutine(
                FacePlayerRoutine()
            );
        }

        isMoving = false;

        hasArrived = true;

        Debug.Log(
            "[TutorialNPC] 플레이어 앞에 도착"
        );

        // 이후 대화 및 튜토리얼 연결
        onArrived?.Invoke();
    }


    // =========================================================
    // 플레이어 바라보기
    // =========================================================

    private IEnumerator FacePlayerRoutine()
    {
        Vector3 direction =
            player.position -
            transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.001f)
            yield break;

        Quaternion targetRotation =
            Quaternion.LookRotation(
                direction.normalized,
                Vector3.up
            );

        agent.updateRotation = false;

        while (
            Quaternion.Angle(
                transform.rotation,
                targetRotation
            ) > 0.5f
        )
        {
            transform.rotation =
                Quaternion.RotateTowards(
                    transform.rotation,
                    targetRotation,
                    Mathf.Max(
                        1f,
                        arrivalRotationSpeed
                    ) * Time.deltaTime
                );

            yield return null;
        }

        transform.rotation =
            targetRotation;

        agent.updateRotation = true;
    }


    // =========================================================
    // 이동 오류 처리
    // =========================================================

    private void StopWithError(string message)
    {
        isMoving = false;

        if (agent != null &&
            agent.isActiveAndEnabled &&
            agent.isOnNavMesh)
        {
            agent.isStopped = true;

            agent.ResetPath();
        }

        Debug.LogError(
            $"[TutorialNPC] {message}"
        );
    }


    private void OnDisable()
    {
        StopAllCoroutines();

        isMoving = false;

        if (agent != null &&
            agent.isActiveAndEnabled &&
            agent.isOnNavMesh)
        {
            agent.isStopped = true;

            agent.ResetPath();

            agent.updateRotation = true;
        }
    }


    // =========================================================
    // Waypoint Gizmos
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        if (waypoints == null)
            return;

        Vector3 previousPosition =
            transform.position;

        foreach (Transform point in waypoints)
        {
            if (point == null)
                continue;

            Gizmos.color = Color.cyan;

            Gizmos.DrawSphere(
                point.position,
                0.15f
            );

            Gizmos.color = Color.yellow;

            Gizmos.DrawLine(
                previousPosition,
                point.position
            );

            previousPosition =
                point.position;
        }
    }
}