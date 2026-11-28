using System;
using System.Collections.Generic;
using UnityEngine;

public enum NPCGimmickType
{
    None = 0,
    Steal = 1,
    Damage = 2,
    StealAfterDamage = 3
}

[CreateAssetMenu(
    fileName = "New NPC Data",
    menuName = "NPC/NPC Data"
)]
public class NPCData : ScriptableObject
{
    // =========================================================
    // 기본 정보
    // =========================================================

    [Header("NPC Information")]

    [SerializeField]
    private string npcName = "NPC";

    [SerializeField]
    private Sprite npcPortrait;


    // =========================================================
    // NPC Stats
    // =========================================================

    [Header("NPC Stats")]

    [SerializeField]
    private List<NPCStat> stats =
        new List<NPCStat>();


    // =========================================================
    // Dialogue
    // =========================================================

    [Header("First Dialogue")]

    [TextArea(2, 5)]
    [SerializeField]
    private List<string> firstDialogue =
        new List<string>();


    [Header("Repeat Dialogue")]

    [TextArea(2, 5)]
    [SerializeField]
    private List<string> repeatDialogue =
        new List<string>();


    // =========================================================
    // Gimmick Reaction Dialogues (기믹 활성화 이후 대화 반응)
    // =========================================================

    [Header("Gimmick Reaction Dialogues (기믹 후 대화 변화)")]

    [SerializeField]
    private List<NPCGimmickReactionData> gimmickReactions =
        new List<NPCGimmickReactionData>();


    // =========================================================
    // 외부 접근
    // =========================================================

    public string NPCName =>
        npcName;

    public Sprite NPCPortrait =>
        npcPortrait;

    public IReadOnlyList<NPCStat> Stats =>
        stats;

    public IReadOnlyList<string> FirstDialogue =>
        firstDialogue;

    public IReadOnlyList<string> RepeatDialogue =>
        repeatDialogue;

    public IReadOnlyList<NPCGimmickReactionData> GimmickReactions =>
        gimmickReactions;


    public NPCGimmickReactionData GetGimmickReaction(NPCGimmickType gimmickType)
    {
        if (gimmickType == NPCGimmickType.None || gimmickReactions == null)
            return null;

        for (int i = 0; i < gimmickReactions.Count; i++)
        {
            NPCGimmickReactionData entry = gimmickReactions[i];
            if (entry != null && entry.Enabled && entry.GimmickType == gimmickType)
            {
                return entry;
            }
        }

        return null;
    }
}


// =============================================================
// NPC가 원하는 만큼 직접 만들 수 있는 스탯
// =============================================================

[Serializable]
public class NPCStat
{
    [SerializeField]
    private string statName;

    [SerializeField]
    private float value;


    public string StatName =>
        statName;

    public float Value =>
        value;
}


// =============================================================
// 기믹 유형별 대화 반응 데이터 (첫 조우 / 태도 변화 / 기조우)
// =============================================================

[Serializable]
public class NPCGimmickReactionData
{
    [Tooltip("반응을 설정할 기믹 유형")]
    [SerializeField]
    private NPCGimmickType gimmickType = NPCGimmickType.Steal;

    [Tooltip("이 기믹 유형에 대한 대화 반응 세트 활성화 ON/OFF")]
    [SerializeField]
    private bool enabled = true;

    [Header("1. 첫 조우 시 반응 (아직 만난 적 없을 때)")]
    [Tooltip("첫 조우 직전에 이 기믹이 마지막 이벤트였을 때 출력할 첫 마디 대사")]
    [TextArea(2, 5)]
    [SerializeField]
    private List<string> firstEncounterDialogue =
        new List<string>();

    [Tooltip("첫 조우 기믹 대화 이후, NPC의 기본 반복 태도가 변경되어 계속 출력될 대사")]
    [TextArea(2, 5)]
    [SerializeField]
    private List<string> postFirstEncounterAttitudeDialogue =
        new List<string>();

    [Header("2. 기조우 시 반응 (이미 만난 적 있을 때)")]
    [Tooltip("이미 만난 적 있는 NPC에게 이 기믹을 수행한 뒤 말 걸었을 때 출력할 대사")]
    [TextArea(2, 5)]
    [SerializeField]
    private List<string> repeatEncounterDialogue =
        new List<string>();


    public NPCGimmickType GimmickType =>
        gimmickType;

    public bool Enabled =>
        enabled;

    public IReadOnlyList<string> FirstEncounterDialogue =>
        firstEncounterDialogue;

    public IReadOnlyList<string> PostFirstEncounterAttitudeDialogue =>
        postFirstEncounterAttitudeDialogue;

    public IReadOnlyList<string> RepeatEncounterDialogue =>
        repeatEncounterDialogue;
}