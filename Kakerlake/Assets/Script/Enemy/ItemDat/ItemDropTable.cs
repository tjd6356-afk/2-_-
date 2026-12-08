using System;
using System.Collections.Generic;
using UnityEngine;

public class ItemDropTable : MonoBehaviour
{
    // =========================================================
    // Drop Entry
    // =========================================================

    [Serializable]
    public class DropEntry
    {
        [Tooltip("떨어뜨릴 ItemPickup Prefab")]
        public ItemPickup pickupPrefab;

        [Range(0f, 100f)]
        [Tooltip("드랍 확률 (%)")]
        public float dropChance = 25f;

        [Min(1)]
        public int minAmount = 1;

        [Min(1)]
        public int maxAmount = 1;
    }

    // =========================================================
    // Drop Table
    // =========================================================

    [Header("Drop Table")]
    [SerializeField]
    private List<DropEntry> drops = new List<DropEntry>();

    [Header("Spawn Position")]
    [Tooltip("적 위치 기준 초기 생성 높이 오프셋")]
    [SerializeField]
    private float spawnHeightOffset = 0.5f;

    [Tooltip("초기 생성 위치의 미세한 수평 분산 반경")]
    [Min(0f)]
    [SerializeField]
    private float initialSpreadRadius = 0.15f;

    [Header("Pop-Up Physics (튀어 오르는 연출)")]
    [Tooltip("위로 솟아오르는 최소 힘 (Impulse)")]
    [Min(0f)]
    [SerializeField]
    private float minUpwardForce = 4.0f;

    [Tooltip("위로 솟아오르는 최대 힘 (Impulse)")]
    [Min(0f)]
    [SerializeField]
    private float maxUpwardForce = 6.0f;

    [Tooltip("바깥쪽으로 퍼져 나가는 최소 수평 힘 (Impulse)")]
    [Min(0f)]
    [SerializeField]
    private float minHorizontalForce = 1.5f;

    [Tooltip("바깥쪽으로 퍼져 나가는 최대 수평 힘 (Impulse)")]
    [Min(0f)]
    [SerializeField]
    private float maxHorizontalForce = 3.5f;

    [Tooltip("공중에서 살짝 회전하는 랜덤 회전력 (0이면 회전 안 함)")]
    [Min(0f)]
    [SerializeField]
    private float randomTorque = 3.0f;

    // =========================================================
    // Drop
    // =========================================================

    public void TryDrop()
    {
        foreach (DropEntry entry in drops)
        {
            if (entry == null || entry.pickupPrefab == null)
            {
                continue;
            }

            float roll = UnityEngine.Random.Range(0f, 100f);
            if (roll > entry.dropChance)
            {
                continue;
            }

            int min = Mathf.Max(1, entry.minAmount);
            int max = Mathf.Max(min, entry.maxAmount);
            int amount = UnityEngine.Random.Range(min, max + 1);

            Vector2 initialOffset = UnityEngine.Random.insideUnitCircle * initialSpreadRadius;
            Vector3 spawnPosition = transform.position + new Vector3(
                initialOffset.x,
                spawnHeightOffset,
                initialOffset.y
            );

            ItemPickup pickup = Instantiate(
                entry.pickupPrefab,
                spawnPosition,
                Quaternion.identity
            );

            pickup.SetAmount(amount);
            ApplyPopUpForce(pickup);

            Debug.Log($"[ItemDrop] Drop 성공 : {pickup.name} x{amount}");
        }
    }

    private void ApplyPopUpForce(ItemPickup pickup)
    {
        if (pickup == null)
            return;

        Rigidbody rb = pickup.GetComponent<Rigidbody>();
        if (rb == null)
            return;

        rb.isKinematic = false;
        rb.useGravity = true;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // 360도 무작위 수평 방향 계산
        float randomAngle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        Vector3 horizontalDir = new Vector3(
            Mathf.Cos(randomAngle),
            0f,
            Mathf.Sin(randomAngle)
        );

        float upForce = UnityEngine.Random.Range(minUpwardForce, Mathf.Max(minUpwardForce, maxUpwardForce));
        float sideForce = UnityEngine.Random.Range(minHorizontalForce, Mathf.Max(minHorizontalForce, maxHorizontalForce));

        Vector3 popImpulse = Vector3.up * upForce + horizontalDir * sideForce;
        rb.AddForce(popImpulse, ForceMode.Impulse);

        if (randomTorque > 0f)
        {
            rb.AddTorque(UnityEngine.Random.insideUnitSphere * randomTorque, ForceMode.Impulse);
        }
    }
}