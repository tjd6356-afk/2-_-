using System;
using UnityEngine;

[CreateAssetMenu(
    fileName = "NewTutorialDialogue",
    menuName = "Game/Tutorial/Dialogue Data"
)]
public class TutorialDialogueData : ScriptableObject
{
    // =========================================================
    // Dialogue Table
    // =========================================================

    [Serializable]
    public class DialogueLine
    {
        [Tooltip("비워두면 기본 NPC 이름 사용")]
        public string speakerName;

        [TextArea(3, 10)]
        public string dialogue;
    }


    // =========================================================
    // NPC
    // =========================================================

    [Header("NPC Information")]

    [SerializeField]
    private string npcName = "튜토리얼 NPC";


    // =========================================================
    // Dialogue
    // =========================================================

    [Header("Dialogue Table")]

    [SerializeField]
    private DialogueLine[] dialogueLines =
        new DialogueLine[0];


    // =========================================================
    // Properties
    // =========================================================

    public string NPCName =>
        npcName;


    public DialogueLine[] DialogueLines =>
        dialogueLines;


    public int DialogueCount =>
        dialogueLines.Length;
}