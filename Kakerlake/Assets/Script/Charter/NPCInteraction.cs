using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;


// 무기 공격보다 NPC 클릭 판정을 먼저 처리
[DefaultExecutionOrder(-100)]
public class NPCInteraction : MonoBehaviour
{
    [Header("NPC")]
    [SerializeField]
    private NPCData npcData;


    [Header("Dialogue")]
    [SerializeField]
    private DialogueManager dialogueManager;


    [Header("Mouse Interaction")]
    [Tooltip("NPC를 클릭할 때 사용할 카메라")]
    [SerializeField]
    private Camera interactionCamera;

    [Tooltip("NPC 클릭 Raycast 최대 거리")]
    [SerializeField]
    private float clickRayDistance = 100f;

    [Tooltip("NPC 클릭 판정에 사용할 Layer")]
    [SerializeField]
    private LayerMask clickLayerMask = ~0;


    // =========================================================
    // Gimmick Post-Conversation Settings (기믹 후 대화 반응 ON/OFF)
    // =========================================================

    [Header("Gimmick Reaction Master (기믹 후 대화 반응 전체 ON/OFF)")]
    [Tooltip("ON: 기믹 활성화 후 NPC에게 말을 걸면 반응 대사가 달라짐 / OFF: 기존 일반 대화만 출력")]
    [SerializeField]
    private bool enableGimmickConversationReaction = true;

    [Tooltip("ON: 여러 기믹 발생 시 가장 마지막에 발생시킨 기믹으로 갱신 / OFF: 최초 발생 기믹 유지")]
    [SerializeField]
    private bool overwriteWithLatestGimmick = true;


    [Header("Gimmick Type Filters (기믹 유형별 반영 ON/OFF)")]
    [Tooltip("일반 훔치기(Steal) 기믹 발생 시 대화 변화 반영 ON/OFF")]
    [SerializeField]
    private bool reactToStealGimmick = true;

    [Tooltip("오브젝트 훼손(Damage) 기믹 발생 시 대화 변화 반영 ON/OFF")]
    [SerializeField]
    private bool reactToDamageGimmick = true;

    [Tooltip("훼손 후 훔치기(StealAfterDamage) 기믹 발생 시 대화 변화 반영 ON/OFF")]
    [SerializeField]
    private bool reactToStealAfterDamageGimmick = true;

    [Tooltip("ON: StealAfterDamage 반응이 꺼져 있거나 대사가 비어 있으면 일반 Steal 반응으로 대체 / OFF: 대체 안 함")]
    [SerializeField]
    private bool fallbackStealAfterDamageToSteal = true;


    [Header("First Encounter Gimmick Settings (첫 조우 시 ON/OFF)")]
    [Tooltip("ON: 첫 조우 직전 발생시킨 기믹에 따라 첫 조우 반응 및 태도 변화 적용 / OFF: 첫 조우 시 기믹 무시")]
    [SerializeField]
    private bool enableFirstEncounterGimmickReaction = true;

    [Tooltip("ON: 마지막 기믹에 따라 첫 조우 첫 마디(오프닝 대사) 변경 / OFF: 기본 FirstDialogue 출력")]
    [SerializeField]
    private bool changeFirstEncounterDialogueByGimmick = true;

    [Tooltip("ON: 기믹 첫 마디 출력 후 기존 FirstDialogue를 이어서 출력 / OFF: 기믹 첫 마디로 기존 FirstDialogue를 완전히 대체")]
    [SerializeField]
    private bool prependGimmickLinesToFirstDialogue = false;

    [Tooltip("ON: 첫 조우 기믹 대화 종료 후 NPC의 이후 기본 반복 대사(태도)가 변경됨 / OFF: 기존 RepeatDialogue 유지")]
    [SerializeField]
    private bool changeAttitudeAfterFirstEncounterGimmick = true;


    [Header("Repeat Encounter Gimmick Settings (기조우 / 반복 대사 시 ON/OFF)")]
    [Tooltip("ON: 이미 만난 적 있는 NPC의 경우 마지막으로 수행한 기믹에 따라 대사 변경 / OFF: 기존 반복 대사 유지")]
    [SerializeField]
    private bool enableRepeatEncounterGimmickReaction = true;

    [Tooltip("ON: 기믹 반응 대사를 최초 1회만 출력한 뒤 일반(또는 변경된 태도) 반복 대사로 복귀 / OFF: 새로운 기믹 전까지 계속 유지")]
    [SerializeField]
    private bool repeatGimmickDialogueOnlyOnce = true;


    // =========================================================
    // Runtime State
    // =========================================================

    private bool playerInside;

    private bool firstDialogueCompleted;

    private bool isPlayingReactionDialogue;

    private NPCGimmickType lastTriggeredGimmick = NPCGimmickType.None;

    private bool hasPendingGimmickReaction;

    private bool isPlayingFirstEncounterGimmickDialogue;

    private NPCGimmickType activeFirstEncounterGimmick = NPCGimmickType.None;

    private bool isPlayingRepeatGimmickDialogue;

    private IReadOnlyList<string> overriddenAttitudeRepeatDialogue;

    private PlayerGameplayControl playerControl;

    private IHealth npcHealth;


    public NPCGimmickType LastTriggeredGimmick => lastTriggeredGimmick;

    public bool HasPendingGimmickReaction => hasPendingGimmickReaction;

    public bool HasChangedAttitude => overriddenAttitudeRepeatDialogue != null;


    private void Awake()
    {
        if (dialogueManager == null)
        {
            dialogueManager =
                FindFirstObjectByType<DialogueManager>();
        }


        if (interactionCamera == null)
        {
            interactionCamera =
                Camera.main;
        }


        npcHealth =
            GetComponent<IHealth>();
    }


    private void Update()
    {
        if (IsNPCDead())
            return;


        // ==========================================
        // Player가 NPC 범위 안에 있어야 함
        // ==========================================

        if (!playerInside)
            return;


        if (dialogueManager == null)
            return;


        // 이미 대화 중이라면
        // 새로운 대화를 시작하지 않는다.
        if (dialogueManager.IsDialogueOpen)
            return;


        // ==========================================
        // E키 (물건 줍기가 최우선 순위이므로 아이템이 범위 안에 있으면 대화 양보)
        // ==========================================

        if (Keyboard.current != null &&
            Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (ItemPickup.HasAvailablePickup ||
                ItemPickup.ConsumedInteractThisFrame)
            {
                return;
            }

            StartConversation();

            return;
        }


        // ==========================================
        // NPC 좌클릭
        // ==========================================

        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame)
        {
            TryStartDialogueByMouse();
        }
    }


    // =========================================================
    // 외부(NPCGimmickTarget 등)에서 기믹 발동 알림
    // =========================================================

    public void NotifyGimmickTriggered(
        NPCGimmickType gimmickType
    )
    {
        if (gimmickType == NPCGimmickType.None)
            return;


        if (!IsGimmickTypeAllowed(gimmickType))
            return;


        if (!overwriteWithLatestGimmick &&
            hasPendingGimmickReaction &&
            lastTriggeredGimmick != NPCGimmickType.None)
        {
            return;
        }


        lastTriggeredGimmick =
            gimmickType;

        hasPendingGimmickReaction =
            true;


        Debug.Log(
            $"{npcData?.NPCName ?? gameObject.name} 기믹 상태 기록 : {gimmickType}"
        );
    }


    public void ClearGimmickReactionState()
    {
        lastTriggeredGimmick = NPCGimmickType.None;
        hasPendingGimmickReaction = false;
        isPlayingFirstEncounterGimmickDialogue = false;
        activeFirstEncounterGimmick = NPCGimmickType.None;
        isPlayingRepeatGimmickDialogue = false;
    }


    public void ResetAttitude()
    {
        overriddenAttitudeRepeatDialogue = null;
    }


    private bool IsGimmickTypeAllowed(NPCGimmickType gimmickType)
    {
        switch (gimmickType)
        {
            case NPCGimmickType.Steal:
                return reactToStealGimmick;

            case NPCGimmickType.Damage:
                return reactToDamageGimmick;

            case NPCGimmickType.StealAfterDamage:
                return reactToStealAfterDamageGimmick ||
                       (fallbackStealAfterDamageToSteal && reactToStealGimmick);

            default:
                return false;
        }
    }


    private NPCGimmickReactionData ResolveReactionData(
        NPCGimmickType gimmickType,
        out NPCGimmickType resolvedType
    )
    {
        resolvedType = NPCGimmickType.None;

        if (npcData == null || gimmickType == NPCGimmickType.None)
            return null;


        if (gimmickType == NPCGimmickType.StealAfterDamage)
        {
            if (reactToStealAfterDamageGimmick)
            {
                NPCGimmickReactionData data =
                    npcData.GetGimmickReaction(NPCGimmickType.StealAfterDamage);

                if (data != null)
                {
                    resolvedType = NPCGimmickType.StealAfterDamage;
                    return data;
                }
            }

            if (fallbackStealAfterDamageToSteal && reactToStealGimmick)
            {
                NPCGimmickReactionData fallbackData =
                    npcData.GetGimmickReaction(NPCGimmickType.Steal);

                if (fallbackData != null)
                {
                    resolvedType = NPCGimmickType.Steal;
                    return fallbackData;
                }
            }

            return null;
        }


        if (!IsGimmickTypeAllowed(gimmickType))
            return null;


        NPCGimmickReactionData reactionData =
            npcData.GetGimmickReaction(gimmickType);

        if (reactionData != null)
        {
            resolvedType = gimmickType;
        }

        return reactionData;
    }


    // =========================================================
    // 마우스로 NPC 클릭 확인
    // =========================================================

    private void TryStartDialogueByMouse()
    {
        if (interactionCamera == null)
            return;


        Ray ray;


        if (Cursor.lockState ==
            CursorLockMode.Locked)
        {
            ray =
                interactionCamera
                    .ViewportPointToRay(
                        new Vector3(
                            0.5f,
                            0.5f,
                            0f
                        )
                    );
        }
        else
        {
            Vector2 mousePosition =
                Mouse.current
                    .position
                    .ReadValue();


            ray =
                interactionCamera
                    .ScreenPointToRay(
                        mousePosition
                    );
        }


        if (!Physics.Raycast(
                ray,
                out RaycastHit hit,
                clickRayDistance,
                clickLayerMask,
                QueryTriggerInteraction.Ignore))
        {
            return;
        }


        // NPC 프리팹 내부의 아이템(ItemPickup)을 클릭한 경우는 대화로 처리하지 않음
        if (hit.collider.GetComponentInParent<ItemPickup>() != null)
            return;


        Transform hitTransform =
            hit.collider.transform;


        bool clickedThisNPC =
            hitTransform == transform ||
            hitTransform.IsChildOf(transform);


        if (!clickedThisNPC)
            return;


        Debug.Log(
            $"{npcData?.NPCName ?? gameObject.name} 좌클릭 대화 시작"
        );


        StartConversation();
    }


    // =========================================================
    // 일반 대화 시작 (첫 조우 / 기조우 기믹 분기 포함)
    // =========================================================

    private void StartConversation()
    {
        if (IsNPCDead())
            return;


        if (npcData == null)
        {
            Debug.LogError(
                $"{gameObject.name}에 NPC Data가 없습니다."
            );

            return;
        }


        if (dialogueManager == null)
        {
            Debug.LogError(
                "DialogueManager가 없습니다."
            );

            return;
        }


        isPlayingReactionDialogue = false;
        isPlayingFirstEncounterGimmickDialogue = false;
        activeFirstEncounterGimmick = NPCGimmickType.None;
        isPlayingRepeatGimmickDialogue = false;


        // =====================================================
        // 1. 첫 조우 (!firstDialogueCompleted)
        // =====================================================

        if (!firstDialogueCompleted)
        {
            IReadOnlyList<string> dialogueToPlay =
                npcData.FirstDialogue;


            if (enableGimmickConversationReaction &&
                enableFirstEncounterGimmickReaction &&
                hasPendingGimmickReaction &&
                lastTriggeredGimmick != NPCGimmickType.None)
            {
                NPCGimmickReactionData reactionData =
                    ResolveReactionData(
                        lastTriggeredGimmick,
                        out NPCGimmickType resolvedType
                    );

                if (reactionData != null)
                {
                    isPlayingFirstEncounterGimmickDialogue = true;
                    activeFirstEncounterGimmick = resolvedType;

                    if (changeFirstEncounterDialogueByGimmick &&
                        reactionData.FirstEncounterDialogue != null &&
                        reactionData.FirstEncounterDialogue.Count > 0)
                    {
                        if (prependGimmickLinesToFirstDialogue &&
                            npcData.FirstDialogue != null &&
                            npcData.FirstDialogue.Count > 0)
                        {
                            List<string> combined =
                                new List<string>(
                                    reactionData.FirstEncounterDialogue.Count +
                                    npcData.FirstDialogue.Count
                                );

                            combined.AddRange(reactionData.FirstEncounterDialogue);
                            combined.AddRange(npcData.FirstDialogue);
                            dialogueToPlay = combined;
                        }
                        else
                        {
                            dialogueToPlay = reactionData.FirstEncounterDialogue;
                        }
                    }
                }
            }


            dialogueManager.StartDialogue(
                this,
                npcData,
                dialogueToPlay,
                playerControl
            );

            return;
        }


        // =====================================================
        // 2. 기조우 (이미 만난 적 있는 NPC)
        // =====================================================

        if (enableGimmickConversationReaction &&
            enableRepeatEncounterGimmickReaction &&
            lastTriggeredGimmick != NPCGimmickType.None)
        {
            bool shouldUseGimmickRepeat =
                hasPendingGimmickReaction || !repeatGimmickDialogueOnlyOnce;

            if (shouldUseGimmickRepeat)
            {
                NPCGimmickReactionData reactionData =
                    ResolveReactionData(
                        lastTriggeredGimmick,
                        out _
                    );

                if (reactionData != null &&
                    reactionData.RepeatEncounterDialogue != null &&
                    reactionData.RepeatEncounterDialogue.Count > 0)
                {
                    isPlayingRepeatGimmickDialogue = true;

                    dialogueManager.StartDialogue(
                        this,
                        npcData,
                        reactionData.RepeatEncounterDialogue,
                        playerControl
                    );

                    return;
                }
            }
        }


        // =====================================================
        // 3. 기본 반복 대사 (또는 첫 조우 기믹으로 변경된 태도 대사)
        // =====================================================

        IReadOnlyList<string> repeatLines =
            (overriddenAttitudeRepeatDialogue != null &&
             overriddenAttitudeRepeatDialogue.Count > 0)
            ? overriddenAttitudeRepeatDialogue
            : npcData.RepeatDialogue;


        if (repeatLines != null && repeatLines.Count > 0)
        {
            dialogueManager.StartDialogue(
                this,
                npcData,
                repeatLines,
                playerControl
            );
        }
        else
        {
            dialogueManager.StartDialogue(
                this,
                npcData,
                npcData.FirstDialogue,
                playerControl
            );
        }
    }


    // =========================================================
    // 아이템 훔치기 / 오브젝트 훼손 즉시 반응 다이얼로그 출력
    // =========================================================

    public void TriggerReactionDialogue(
        IReadOnlyList<string> reactionDialogue
    )
    {
        if (IsNPCDead())
            return;


        if (npcData == null || dialogueManager == null)
            return;


        if (reactionDialogue == null || reactionDialogue.Count == 0)
            return;


        if (dialogueManager.IsDialogueOpen)
            return;


        PlayerGameplayControl targetControl =
            playerControl != null
            ? playerControl
            : FindFirstObjectByType<PlayerGameplayControl>();


        isPlayingReactionDialogue = true;


        dialogueManager.StartDialogue(
            this,
            npcData,
            reactionDialogue,
            targetControl
        );
    }


    // =========================================================
    // 대화 완료
    // =========================================================

    public void OnDialogueFinished()
    {
        // 기믹 발동 순간 즉시 팝업 반응 다이얼로그 종료 시에는
        // 첫 조우 완료 상태 및 말 걸기용 기믹 대기 상태를 건드리지 않음
        if (isPlayingReactionDialogue)
        {
            isPlayingReactionDialogue = false;
            return;
        }


        // 첫 조우 완료 처리
        if (!firstDialogueCompleted)
        {
            firstDialogueCompleted =
                true;


            if (isPlayingFirstEncounterGimmickDialogue)
            {
                if (changeAttitudeAfterFirstEncounterGimmick &&
                    activeFirstEncounterGimmick != NPCGimmickType.None &&
                    npcData != null)
                {
                    NPCGimmickReactionData reactionData =
                        npcData.GetGimmickReaction(activeFirstEncounterGimmick);

                    if (reactionData != null &&
                        reactionData.PostFirstEncounterAttitudeDialogue != null &&
                        reactionData.PostFirstEncounterAttitudeDialogue.Count > 0)
                    {
                        overriddenAttitudeRepeatDialogue =
                            reactionData.PostFirstEncounterAttitudeDialogue;
                    }
                }

                // 첫 조우에서 소비된 기믹 대기 상태 정리
                hasPendingGimmickReaction = false;
            }


            isPlayingFirstEncounterGimmickDialogue = false;
            activeFirstEncounterGimmick = NPCGimmickType.None;
            return;
        }


        // 기조우 기믹 반응 대화 종료 처리
        if (isPlayingRepeatGimmickDialogue)
        {
            isPlayingRepeatGimmickDialogue = false;

            if (repeatGimmickDialogueOnlyOnce)
            {
                hasPendingGimmickReaction = false;
            }
        }
    }


    private bool IsNPCDead()
    {
        return npcHealth != null && npcHealth.IsDead;
    }


    // =========================================================
    // Player가 NPC 범위 안으로 들어옴
    // =========================================================

    private void OnTriggerEnter(
        Collider other
    )
    {
        PlayerStats playerStats =
            other.GetComponentInParent<PlayerStats>();


        if (playerStats == null)
            return;


        playerInside =
            true;


        playerControl =
            playerStats
                .GetComponent<PlayerGameplayControl>();


        Debug.Log(
            $"{npcData?.NPCName ?? gameObject.name} 대화 범위 진입"
        );
    }


    // =========================================================
    // Player가 NPC 범위 밖으로 나감
    // =========================================================

    private void OnTriggerExit(
        Collider other
    )
    {
        PlayerStats playerStats =
            other.GetComponentInParent<PlayerStats>();


        if (playerStats == null)
            return;


        playerInside =
            false;


        playerControl =
            null;


        Debug.Log(
            $"{npcData?.NPCName ?? gameObject.name} 대화 범위 이탈"
        );
    }
}