using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(100)]
public class TutorialIntroController : MonoBehaviour
{
    // =========================================================
    // References
    // =========================================================

    [Header("References")]

    [SerializeField]
    private PlayerGameplayControl playerControl;

    [SerializeField]
    private TutorialNPCMovement npcMovement;


    // =========================================================
    // Dialogue Data
    // =========================================================

    [Header("Dialogue Data")]

    [SerializeField]
    private TutorialDialogueData dialogueData;


    // =========================================================
    // Dialogue UI
    // =========================================================

    [Header("Dialogue UI")]

    [SerializeField]
    private GameObject dialoguePanel;

    [SerializeField]
    private TMP_Text npcNameText;

    [SerializeField]
    private TMP_Text dialogueText;

    [SerializeField]
    private TMP_Text nextText;


    // =========================================================
    // Settings
    // =========================================================

    [Header("Settings")]

    [Tooltip("NPC가 도착하지 못했을 때 무한 잠금을 방지할 시간")]
    [SerializeField]
    private float maxApproachWaitTime = 30f;


    // =========================================================
    // Events
    // =========================================================

    [Header("Tutorial Events")]

    [SerializeField]
    private UnityEvent onIntroFinished;


    // =========================================================
    // State
    // =========================================================

    private enum IntroState
    {
        Idle,
        Approaching,
        Dialogue,
        Finishing,
        Finished
    }

    private IntroState currentState =
        IntroState.Idle;


    private int currentDialogueIndex;

    private float approachTimer;

    private bool controlsLocked;

    private int dialogueOpenedFrame;

    private int dialogueFinishedFrame;


    public bool IsDialogueOpen =>
        currentState == IntroState.Dialogue;


    public bool IsIntroFinished =>
        currentState == IntroState.Finished;


    // =========================================================
    // Start
    // =========================================================

    private void Start()
    {
        // PlayerGameplayControl 자동 탐색
        if (playerControl == null)
        {
            playerControl =
                FindFirstObjectByType
                <PlayerGameplayControl>();
        }


        // NPC Movement 자동 탐색
        if (npcMovement == null)
        {
            npcMovement =
                FindFirstObjectByType
                <TutorialNPCMovement>();
        }


        // 필수 참조 확인
        if (playerControl == null ||
            npcMovement == null ||
            dialogueData == null ||
            dialoguePanel == null ||
            npcNameText == null ||
            dialogueText == null)
        {
            Debug.LogError(
                "[Tutorial] 필수 Inspector 연결을 확인하세요."
            );

            return;
        }


        // Controller가 Panel과 함께 꺼지는 구조 방지
        if (transform == dialoguePanel.transform ||
            transform.IsChildOf(dialoguePanel.transform))
        {
            Debug.LogError(
                "[Tutorial] TutorialIntroController를 " +
                "DialoguePanel 외부에 장착하세요."
            );

            return;
        }


        dialoguePanel.SetActive(false);


        if (dialogueData.DialogueCount == 0)
        {
            Debug.LogError(
                "[Tutorial] 등록된 대사가 없습니다."
            );

            return;
        }


        // 튜토리얼 시작
        StartIntro();
    }


    // =========================================================
    // Tutorial Start
    // =========================================================

    private void StartIntro()
    {
        if (currentState != IntroState.Idle)
            return;


        // ==========================================
        // 플레이어 조작 잠금
        // ==========================================

        playerControl.LockControls();

        controlsLocked = true;


        // ==========================================
        // NPC Waypoint 이동 시작
        // ==========================================

        currentState =
            IntroState.Approaching;

        approachTimer = 0f;


        npcMovement.BeginApproach();


        Debug.Log(
            "[Tutorial] 시작 / 플레이어 조작 잠금"
        );
    }


    // =========================================================
    // Update
    // =========================================================

    private void Update()
    {
        switch (currentState)
        {
            case IntroState.Approaching:

                CheckNPCArrival();

                break;


            case IntroState.Dialogue:

                UpdateDialogueInput();

                break;
        }
    }


    // =========================================================
    // NPC 도착 확인
    // =========================================================

    private void CheckNPCArrival()
    {
        if (npcMovement == null)
        {
            AbortIntro("TutorialNPC가 없습니다.");

            return;
        }


        // 마지막 Waypoint 이동 및 플레이어 바라보기 완료
        if (npcMovement.HasArrived)
        {
            BeginDialogue();

            return;
        }


        // 이동 도중 오류 발생
        if (!npcMovement.isActiveAndEnabled ||
            !npcMovement.IsMoving)
        {
            AbortIntro(
                "NPC의 Waypoint 이동이 중단되었습니다."
            );

            return;
        }


        // 무한 대기 방지
        approachTimer += Time.deltaTime;

        if (maxApproachWaitTime > 0f &&
            approachTimer >= maxApproachWaitTime)
        {
            npcMovement.enabled = false;

            AbortIntro(
                "NPC 이동 제한 시간을 초과했습니다."
            );
        }
    }


    // =========================================================
    // 자동 대화 시작
    // =========================================================

    private void BeginDialogue()
    {
        if (currentState != IntroState.Approaching)
            return;


        currentState =
            IntroState.Dialogue;


        currentDialogueIndex = 0;


        dialoguePanel.SetActive(true);

        dialoguePanel.transform.SetAsLastSibling();


        // 대화 중 마우스 사용 가능
        Cursor.lockState =
            CursorLockMode.None;

        Cursor.visible = true;


        dialogueOpenedFrame =
            Time.frameCount;


        ShowCurrentDialogue();


        Debug.Log(
            "[Tutorial] NPC 도착 / 자동 대화 시작"
        );
    }


    // =========================================================
    // 현재 대사 출력
    // =========================================================

    private void ShowCurrentDialogue()
    {
        TutorialDialogueData.DialogueLine line =
            dialogueData.DialogueLines[
                currentDialogueIndex
            ];


        // 개별 대사에 이름이 없으면 기본 NPC 이름
        npcNameText.text =
            line != null &&
            !string.IsNullOrWhiteSpace(line.speakerName)
            ? line.speakerName
            : dialogueData.NPCName;


        dialogueText.text =
            line != null
            ? line.dialogue
            : string.Empty;


        if (nextText != null)
        {
            bool isLastDialogue =
                currentDialogueIndex >=
                dialogueData.DialogueCount - 1;


            nextText.text =
                isLastDialogue
                ? "Space / Enter / Click : 대화 종료"
                : "Space / Enter / Click : 다음 대사";
        }
    }


    // =========================================================
    // Dialogue Input
    // =========================================================

    private void UpdateDialogueInput()
    {
        // 대화창이 열린 프레임의 입력은 무시
        if (Time.frameCount == dialogueOpenedFrame)
            return;


        bool nextPressed = false;


        // ==========================================
        // Space / Enter
        // ==========================================

        if (Keyboard.current != null)
        {
            nextPressed =
                Keyboard.current.spaceKey.wasPressedThisFrame ||
                Keyboard.current.enterKey.wasPressedThisFrame ||
                Keyboard.current.numpadEnterKey.wasPressedThisFrame;
        }


        // ==========================================
        // Mouse Left Click
        // ==========================================

        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame)
        {
            nextPressed = true;
        }


        if (nextPressed)
        {
            NextDialogue();
        }
    }


    // =========================================================
    // 다음 대사
    // =========================================================

    public void NextDialogue()
    {
        if (currentState != IntroState.Dialogue)
            return;


        currentDialogueIndex++;


        // 모든 대화 종료
        if (currentDialogueIndex >=
            dialogueData.DialogueCount)
        {
            FinishDialogue();

            return;
        }


        ShowCurrentDialogue();
    }


    // =========================================================
    // 대화 종료
    // =========================================================

    private void FinishDialogue()
    {
        currentState =
            IntroState.Finishing;


        dialoguePanel.SetActive(false);


        dialogueFinishedFrame =
            Time.frameCount;
    }


    // =========================================================
    // 입력이 끝난 후 플레이어 조작 복구
    // =========================================================

    private void LateUpdate()
    {
        if (currentState != IntroState.Finishing)
            return;


        // 대화를 종료한 프레임에는 조작 복구 X
        if (Time.frameCount == dialogueFinishedFrame)
            return;


        // Space로 대화를 끝냈을 때
        // 곧바로 점프하는 현상 방지

        if (Keyboard.current != null &&
            (
                Keyboard.current.spaceKey.isPressed ||
                Keyboard.current.enterKey.isPressed ||
                Keyboard.current.numpadEnterKey.isPressed
            ))
        {
            return;
        }


        // 마우스로 대화를 끝냈을 때
        // 곧바로 무기를 공격하는 현상 방지

        if (Mouse.current != null &&
            Mouse.current.leftButton.isPressed)
        {
            return;
        }


        currentState =
            IntroState.Finished;


        UnlockPlayer();


        Debug.Log(
            "[Tutorial] 자동 대화 종료 / 플레이어 조작 복구"
        );


        // 다음 튜토리얼 기능 연결용
        onIntroFinished?.Invoke();
    }


    // =========================================================
    // Player Unlock
    // =========================================================

    private void UnlockPlayer()
    {
        if (!controlsLocked)
            return;


        controlsLocked = false;


        if (playerControl != null)
        {
            playerControl.UnlockControls();
        }
    }


    // =========================================================
    // Error
    // =========================================================

    private void AbortIntro(string reason)
    {
        Debug.LogError(
            $"[Tutorial] {reason}"
        );


        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }


        currentState =
            IntroState.Finished;


        UnlockPlayer();
    }


    // =========================================================
    // Disable
    // =========================================================

    private void OnDisable()
    {
        if (dialoguePanel != null &&
            dialoguePanel.transform != transform &&
            !transform.IsChildOf(dialoguePanel.transform))
        {
            dialoguePanel.SetActive(false);
        }


        UnlockPlayer();

        currentState =
            IntroState.Finished;
    }
}