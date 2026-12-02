using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(100)]
public class TutorialIntroController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerGameplayControl playerControl;
    [SerializeField] private TutorialNPCMovement npcMovement;
    [SerializeField] private TutorialCameraDirector cameraDirector;

    [Header("Dialogue Data")]
    [SerializeField] private TutorialDialogueData dialogueData;

    [Header("Dialogue UI")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text npcNameText;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private TMP_Text nextText;

    [Header("Settings")]
    [SerializeField] private float maxApproachWaitTime = 30f;
    [Min(0f)][SerializeField] private float weaponViewHoldTime = 0.35f;

    [Header("Tutorial Events")]
    [SerializeField] private UnityEvent onIntroFinished;

    private enum IntroState { Idle, Approaching, CameraMoving, Dialogue, Finishing, Finished }
    private IntroState currentState = IntroState.Idle;
    private int currentDialogueIndex;
    private int inputReadyFrame;
    private float approachTimer;
    private bool controlsLocked;
    private bool completedSuccessfully;

    public bool IsDialogueOpen => dialoguePanel != null && dialoguePanel.activeInHierarchy;
    public bool IsIntroFinished => completedSuccessfully;

    private void Start()
    {
        if (playerControl == null) playerControl = FindFirstObjectByType<PlayerGameplayControl>();
        if (npcMovement == null) npcMovement = FindFirstObjectByType<TutorialNPCMovement>();
        if (cameraDirector == null) cameraDirector = GetComponent<TutorialCameraDirector>();

        if (dialoguePanel != null && (transform == dialoguePanel.transform ||
            transform.IsChildOf(dialoguePanel.transform)))
        {
            Debug.LogError("[Tutorial] Controller는 DialoguePanel 외부에 두세요.", this);
            return;
        }
        if (dialoguePanel != null) dialoguePanel.SetActive(false);

        if (playerControl == null || npcMovement == null || cameraDirector == null ||
            dialogueData == null || dialoguePanel == null || npcNameText == null ||
            dialogueText == null || dialogueData.DialogueLines == null || dialogueData.DialogueCount == 0)
        {
            Debug.LogError("[Tutorial] 필수 연결과 대사 데이터를 확인하세요.", this);
            return;
        }

        // 일반 카메라 활성화 상태를 잠금 전에 기억
        if (!cameraDirector.Prepare()) return;

        playerControl.LockControls();
        controlsLocked = true;
        cameraDirector.BeginNPCFollow();

        currentState = IntroState.Approaching;
        approachTimer = 0f;
        npcMovement.BeginApproach();
        Debug.Log("[Tutorial] NPC 추적 연출 시작 / 플레이어 조작 잠금");
    }

    private void Update()
    {
        if (currentState == IntroState.Approaching)
        {
            CheckNPCArrival();
        }
        else if (currentState == IntroState.Dialogue)
        {
            if (Time.frameCount <= inputReadyFrame) return;
            if (NextPressed()) NextDialogue();
        }
    }

    private void CheckNPCArrival()
    {
        if (npcMovement == null || !npcMovement.isActiveAndEnabled)
        {
            AbortIntro("NPC 이동 컴포넌트가 없습니다.");
            return;
        }
        if (npcMovement.HasArrived)
        {
            currentState = IntroState.CameraMoving;
            StartCoroutine(BeginDialogueRoutine());
            return;
        }
        if (!npcMovement.IsMoving)
        {
            AbortIntro("NPC 웨이포인트 이동이 중단되었습니다.");
            return;
        }
        approachTimer += Time.unscaledDeltaTime;
        if (maxApproachWaitTime > 0f && approachTimer >= maxApproachWaitTime)
        {
            npcMovement.enabled = false;
            AbortIntro("NPC 이동 제한 시간을 초과했습니다.");
        }
    }

    private IEnumerator BeginDialogueRoutine()
    {
        yield return cameraDirector.MoveToDialogue();
        currentDialogueIndex = 0;
        dialoguePanel.SetActive(true);
        dialoguePanel.transform.SetAsLastSibling();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        ShowCurrentDialogue();
        if (IsLastLine())
        {
            yield return ShowWeaponRoutine();
        }
        else
        {
            EnableDialogueInput();
        }
    }

    private bool IsLastLine() => currentDialogueIndex >= dialogueData.DialogueCount - 1;

    private void ShowCurrentDialogue()
    {
        TutorialDialogueData.DialogueLine line = dialogueData.DialogueLines[currentDialogueIndex];
        npcNameText.text = line != null && !string.IsNullOrWhiteSpace(line.speakerName)
            ? line.speakerName : dialogueData.NPCName;
        dialogueText.text = line != null ? line.dialogue : string.Empty;
        if (nextText != null)
            nextText.text = IsLastLine() ? "Space / Enter / Click : 대화 종료" : "Space / Enter / Click : 다음 대사";
    }

    private IEnumerator ShowWeaponRoutine()
    {
        currentState = IntroState.CameraMoving;
        if (nextText != null) nextText.text = "무기 위치 확인 중...";
        // 마지막 대사는 화면에 유지한 채 카메라 이동
        yield return cameraDirector.MoveToWeapon();
        if (weaponViewHoldTime > 0f) yield return new WaitForSecondsRealtime(weaponViewHoldTime);
        if (nextText != null) nextText.text = "Space / Enter / Click : 대화 종료";
        EnableDialogueInput();
    }

    private void EnableDialogueInput()
    {
        currentState = IntroState.Dialogue;
        inputReadyFrame = Time.frameCount;
    }

    public void NextDialogue()
    {
        if (currentState != IntroState.Dialogue || Time.frameCount <= inputReadyFrame) return;
        inputReadyFrame = Time.frameCount;
        if (IsLastLine())
        {
            currentState = IntroState.Finishing;
            StartCoroutine(FinishIntroRoutine());
            return;
        }
        currentDialogueIndex++;
        ShowCurrentDialogue();
        if (IsLastLine())
        {
            currentState = IntroState.CameraMoving;
            StartCoroutine(ShowWeaponRoutine());
        }
    }

    private IEnumerator FinishIntroRoutine()
    {
        dialoguePanel.SetActive(false);
        yield return cameraDirector.MoveToGameplay();
        // 대화 종료 입력이 점프나 공격으로 이어지는 것을 방지
        yield return null;
        while (NextHeld()) yield return null;

        RestoreControlsAndCamera();
        currentState = IntroState.Finished;
        completedSuccessfully = true;
        Debug.Log("[Tutorial] 카메라 복귀 완료 / 플레이어 조작 복구");
        onIntroFinished?.Invoke();
    }

    private static bool NextPressed()
    {
        Keyboard k = Keyboard.current;
        Mouse m = Mouse.current;
        return (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame ||
            k.numpadEnterKey.wasPressedThisFrame)) || (m != null && m.leftButton.wasPressedThisFrame);
    }

    private static bool NextHeld()
    {
        Keyboard k = Keyboard.current;
        Mouse m = Mouse.current;
        return (k != null && (k.spaceKey.isPressed || k.enterKey.isPressed ||
            k.numpadEnterKey.isPressed)) || (m != null && m.leftButton.isPressed);
    }

    private void RestoreControlsAndCamera()
    {
        if (!controlsLocked) return;
        controlsLocked = false;
        if (playerControl != null) playerControl.UnlockControls();
        if (cameraDirector != null) cameraDirector.ReleaseCamera();
    }

    private void AbortIntro(string reason)
    {
        Debug.LogError("[Tutorial] " + reason, this);
        StopAllCoroutines();
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (cameraDirector != null) cameraDirector.RestoreGameplayImmediately();
        RestoreControlsAndCamera();
        currentState = IntroState.Finished;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (!controlsLocked) return;
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (cameraDirector != null) cameraDirector.RestoreGameplayImmediately();
        RestoreControlsAndCamera();
        currentState = IntroState.Finished;
    }
}
