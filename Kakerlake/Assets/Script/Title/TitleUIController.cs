using UnityEngine;
using UnityEngine.SceneManagement;

public class TitleUIController : MonoBehaviour
{
    // =========================================================
    // Scene
    // =========================================================

    [Header("Scene")]

    [SerializeField]
    private string lobbySceneName =
        "LobbyScene";

    [SerializeField]
    private string tutorialSceneName =
    "Tutorial";

    [Header("Title Transition")]

    [SerializeField]
    private TitleDoorTransition
    doorTransition;

    // =========================================================
    // Panels
    // =========================================================

    [Header("Panels")]

    [SerializeField]
    private GameObject newPlayPanel;


    [SerializeField]
    private GameObject exitPanel;


    [SerializeField]
    private GameObject settingPanel;


    // =========================================================
    // Player Model
    // =========================================================

    [Header("Player Model")]

    [SerializeField]
    private TitlePlayerModelAnimation
        playerModelAnimation;


    // =========================================================
    // Start
    // =========================================================

    private void Start()
    {
        // ==========================================
        // New Play
        // ==========================================

        if (newPlayPanel != null)
        {
            newPlayPanel.SetActive(
                false
            );
        }


        // ==========================================
        // Exit
        // ==========================================

        if (exitPanel != null)
        {
            exitPanel.SetActive(
                false
            );
        }


        // ==========================================
        // Setting
        // ==========================================

        if (settingPanel != null)
        {
            settingPanel.SetActive(
                false
            );
        }


        // ==========================================
        // Player Model
        // ==========================================

        if (playerModelAnimation != null)
        {
            playerModelAnimation
                .MoveToOriginal();
        }


        // ==========================================
        // Cursor
        // ==========================================

        Cursor.lockState =
            CursorLockMode.None;


        Cursor.visible =
            true;
    }


    // =========================================================
    // NEW PLAY
    // =========================================================

    public void OnNewPlayButton()
    {
        if (newPlayPanel == null)
            return;


        // ==========================================
        // 다른 Panel 닫기
        // ==========================================

        if (exitPanel != null)
        {
            exitPanel.SetActive(
                false
            );
        }


        if (settingPanel != null)
        {
            settingPanel.SetActive(
                false
            );
        }


        // ==========================================
        // New Play Panel
        // ==========================================

        newPlayPanel.SetActive(
            true
        );


        newPlayPanel.transform
            .SetAsLastSibling();


        // ==========================================
        // Player Model 살짝 앞으로
        // ==========================================

        if (playerModelAnimation != null)
        {
            playerModelAnimation
                .MoveToPanelOpenPosition();
        }
    }


    // =========================================================
    // NEW PLAY - YES
    // =========================================================

    public void OnNewPlayYesButton()
    {
        if (doorTransition == null)
        {
            Debug.LogError(
                "[Title] TitleDoorTransition이 없습니다."
            );

            return;
        }


        // New Play Panel 숨김
        if (newPlayPanel != null)
        {
            newPlayPanel.SetActive(
                false
            );
        }


        doorTransition.PlayTransition(
            lobbySceneName
        );
    }


    // =========================================================
    // NEW PLAY - NO
    // =========================================================

    public void OnNewPlayNoButton()
    {
        if (newPlayPanel != null)
        {
            newPlayPanel.SetActive(
                false
            );
        }


        // Player Model 원래 위치 복귀
        if (playerModelAnimation != null)
        {
            playerModelAnimation
                .MoveToOriginal();
        }
    }


    // =========================================================
    // 기존 PLAY 호환
    // =========================================================

    public void OnPlayButton()
    {
        OnNewPlayButton();
    }


    // =========================================================
    // SETTING
    // =========================================================

    public void OnSettingButton()
    {
        if (settingPanel == null)
            return;


        if (exitPanel != null)
        {
            exitPanel.SetActive(
                false
            );
        }


        if (newPlayPanel != null)
        {
            newPlayPanel.SetActive(
                false
            );
        }


        if (playerModelAnimation != null)
        {
            playerModelAnimation
                .MoveToOriginal();
        }


        settingPanel.SetActive(
            true
        );
    }


    public void OnSettingCloseButton()
    {
        if (settingPanel == null)
            return;


        settingPanel.SetActive(
            false
        );
    }


    // =========================================================
    // EXIT
    // =========================================================

    public void OnExitButton()
    {
        if (exitPanel == null)
            return;


        if (settingPanel != null)
        {
            settingPanel.SetActive(
                false
            );
        }


        if (newPlayPanel != null)
        {
            newPlayPanel.SetActive(
                false
            );
        }


        if (playerModelAnimation != null)
        {
            playerModelAnimation
                .MoveToOriginal();
        }


        exitPanel.SetActive(
            true
        );
    }


    // =========================================================
    // EXIT YES
    // =========================================================

    public void OnExitYesButton()
    {
        Debug.Log(
            "Game Exit"
        );


#if UNITY_EDITOR

        UnityEditor.EditorApplication.isPlaying =
            false;

#else

        Application.Quit();

#endif
    }


    // =========================================================
    // EXIT NO
    // =========================================================

    public void OnExitNoButton()
    {
        if (exitPanel == null)
            return;


        exitPanel.SetActive(
            false
        );
    }

    // =========================================================
    // REPLAY
    // =========================================================

    public void OnReplayButton()
    {
        if (doorTransition == null)
        {
            Debug.LogError(
                "[Title] TitleDoorTransition이 없습니다."
            );

            return;
        }


        doorTransition.PlayTransition(
            lobbySceneName
        );
    }

    // =========================================================
    // TUTORIAL
    // =========================================================

    public void OnTutorialButton()
    {
        if (doorTransition == null)
        {
            Debug.LogError(
                "[Title] TitleDoorTransition이 없습니다."
            );

            return;
        }


        // 이미 씬 이동 연출 중이라면 무시
        if (doorTransition.IsTransitioning)
            return;


        // =====================================================
        // Tutorial Scene 등록 확인
        // =====================================================

        if (!Application.CanStreamedLevelBeLoaded(
                tutorialSceneName))
        {
            Debug.LogError(
                $"[Title] {tutorialSceneName} 씬이 등록되지 않았습니다."
            );

            return;
        }


        // =====================================================
        // 기존 Panel 닫기
        // =====================================================

        if (newPlayPanel != null)
        {
            newPlayPanel.SetActive(false);
        }


        if (exitPanel != null)
        {
            exitPanel.SetActive(false);
        }


        if (settingPanel != null)
        {
            settingPanel.SetActive(false);
        }


        // =====================================================
        // Player Model 원래 위치 복귀
        // =====================================================

        if (playerModelAnimation != null)
        {
            playerModelAnimation.MoveToOriginal();
        }


        // =====================================================
        // 기존 문 이동 연출 실행
        // =====================================================

        doorTransition.PlayTransition(
            tutorialSceneName
        );


        Debug.Log(
            $"[Title] Tutorial Transition : {tutorialSceneName}"
        );
    }
}