using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// NPCInteraction(-100)보다 먼저 E키 입력을 처리하도록 최우선 실행 순서 부여
[DefaultExecutionOrder(-150)]
public class ItemPickup : MonoBehaviour
{
    // =========================================================
    // Priority Registry (상호작용 우선순위 공유용)
    // =========================================================

    private static readonly HashSet<ItemPickup> availablePickups =
        new HashSet<ItemPickup>();

    private static int lastInteractFrame = -1;

    /// <summary>
    /// 현재 플레이어 범위 내에 즉시 수집 가능한 아이템이 하나라도 있는지 여부
    /// </summary>
    public static bool HasAvailablePickup
    {
        get
        {
            availablePickups.RemoveWhere(p => p == null);

            foreach (ItemPickup pickup in availablePickups)
            {
                if (pickup.CanCollectNow())
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// 이번 프레임에 이미 아이템 수집 입력이 처리되었는지 여부
    /// </summary>
    public static bool ConsumedInteractThisFrame =>
        lastInteractFrame == Time.frameCount;


    // =========================================================
    // Item
    // =========================================================

    [Header("Item")]

    [SerializeField]
    private ItemData itemData;


    [Min(1)]
    [SerializeField]
    private int amount = 1;


    // =========================================================
    // Runtime
    // =========================================================

    private bool playerInside;

    private bool collected;

    public event Action OnItemCollected;


    public ItemData Data =>
        itemData;


    public void SetAmount(
        int newAmount
    )
    {
        amount =
            Mathf.Max(
                1,
                newAmount
            );
    }

    public void Initialize(
        ItemData data,
        int newAmount = 1
    )
    {
        itemData =
            data;


        amount =
            Mathf.Max(
                1,
                newAmount
            );
    }


    private bool CanCollectNow()
    {
        if (collected || !playerInside || !gameObject.activeInHierarchy)
            return false;

        if (PlayerGameplayControl.GameplayLocked)
            return false;

        if (PlayerHeldItemController.Instance != null &&
            PlayerHeldItemController.Instance.HasHeldItems)
        {
            return false;
        }

        return true;
    }


    // =========================================================
    // Input
    // =========================================================

    private void Update()
    {
        if (!CanCollectNow())
        {
            availablePickups.Remove(this);
            return;
        }

        availablePickups.Add(this);

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            // 같은 프레임에 여러 아이템이 동시에 주워지는 현상 방지
            if (lastInteractFrame == Time.frameCount)
                return;

            lastInteractFrame = Time.frameCount;
            CollectItem();
        }
    }


    // =========================================================
    // Collect
    // =========================================================

    private void CollectItem()
    {
        if (itemData == null)
        {
            Debug.LogError(
                $"[ItemPickup] ItemData가 없습니다 : {gameObject.name}"
            );

            return;
        }


        if (InventoryManager.Instance == null)
        {
            Debug.LogError(
                "[ItemPickup] InventoryManager가 없습니다."
            );

            return;
        }


        bool success =
            InventoryManager.Instance.AddItem(
                itemData,
                amount
            );


        if (!success)
            return;


        collected =
            true;

        playerInside =
            false;

        availablePickups.Remove(this);


        Debug.Log(
            $"[ItemPickup] 수집 : " +
            $"{itemData.ItemTitle} x{amount}"
        );


        OnItemCollected?.Invoke();


        Destroy(
            gameObject
        );
    }


    // =========================================================
    // Trigger & Lifecycle
    // =========================================================

    private void OnTriggerEnter(
        Collider other
    )
    {
        PlayerStats player =
            other.GetComponentInParent<PlayerStats>();


        if (player == null)
            return;


        playerInside =
            true;

        if (CanCollectNow())
        {
            availablePickups.Add(this);
        }


        Debug.Log(
            $"[ItemPickup] E키로 획득 가능 : " +
            $"{itemData?.ItemTitle}"
        );
    }


    private void OnTriggerExit(
        Collider other
    )
    {
        PlayerStats player =
            other.GetComponentInParent<PlayerStats>();


        if (player == null)
            return;


        playerInside =
            false;

        availablePickups.Remove(this);
    }


    private void OnDisable()
    {
        playerInside = false;
        availablePickups.Remove(this);
    }


    private void OnDestroy()
    {
        playerInside = false;
        availablePickups.Remove(this);
    }
}