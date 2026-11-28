using System.Collections.Generic;
using UnityEngine;

public static class ItemHitUtility
{
    // =========================================================
    // Item 탐색
    // =========================================================

    private static ItemPickup FindItem(Collider hitCollider)
    {
        if (hitCollider == null)
            return null;

        ItemPickup item =
            hitCollider.GetComponentInParent<ItemPickup>();

        if (item == null || !item.enabled)
            return null;

        return item;
    }

    public static bool IsItem(Collider hitCollider)
    {
        return FindItem(hitCollider) != null;
    }

    private static Rigidbody FindItemRigidbody(ItemPickup item, Collider hitCollider)
    {
        if (hitCollider != null && hitCollider.attachedRigidbody != null)
            return hitCollider.attachedRigidbody;

        if (item != null)
            return item.GetComponentInParent<Rigidbody>();

        return null;
    }


    // =========================================================
    // 일반 총알 / 투사체 충돌
    // =========================================================

    public static bool HitProjectile(
        Collider hitCollider,
        Vector3 projectileVelocity,
        Vector3 hitPoint
    )
    {
        // 줍기 범위용 Trigger Collider는 밀치기 대상에서 제외
        if (hitCollider == null ||
            hitCollider.isTrigger)
        {
            return false;
        }

        ItemPickup item =
            FindItem(hitCollider);

        if (item == null)
            return false;

        Rigidbody rb =
            FindItemRigidbody(item, hitCollider);

        if (rb == null || rb.isKinematic)
            return false;

        rb.WakeUp();
        rb.AddForceAtPosition(
            projectileVelocity,
            hitPoint,
            ForceMode.Impulse
        );

        return true;
    }


    // =========================================================
    // Raycast 공격
    //
    // Minigun / Shotgun 등 히트스캔 무기 전용
    // =========================================================

    public static bool HitRaycast(
        RaycastHit hit,
        Vector3 direction,
        float impactSpeed
    )
    {
        if (direction.sqrMagnitude <= 0.0001f)
            return false;

        Vector3 projectileVelocity =
            direction.normalized *
            Mathf.Max(0f, impactSpeed);

        return HitProjectile(
            hit.collider,
            projectileVelocity,
            hit.point
        );
    }


    // =========================================================
    // 폭발 충격
    //
    // Explosive Minigun / Rocket / Grenade 등 공용
    // =========================================================

    public static void HitExplosion(
        Collider[] hitColliders,
        Vector3 explosionCenter,
        float explosionRadius,
        float explosionForce = 12f,
        float upwardsModifier = 0.35f,
        GameObject owner = null
    )
    {
        if (hitColliders == null ||
            explosionRadius <= 0f ||
            explosionForce <= 0f)
        {
            return;
        }

        // 아이템 하나에 Collider가 여러 개 있어도 폭발 충격은 한 번만 적용
        Dictionary<ItemPickup, Collider> affectedItems =
            new Dictionary<ItemPickup, Collider>();

        foreach (Collider hit in hitColliders)
        {
            if (hit == null ||
                hit.isTrigger)
            {
                continue;
            }

            if (owner != null &&
                (hit.gameObject == owner ||
                 hit.transform.IsChildOf(owner.transform)))
            {
                continue;
            }

            ItemPickup item =
                FindItem(hit);

            if (item == null)
                continue;

            if (affectedItems.TryGetValue(
                    item,
                    out Collider previousCollider))
            {
                float previousDistance =
                    (previousCollider.ClosestPoint(explosionCenter) - explosionCenter).sqrMagnitude;

                float newDistance =
                    (hit.ClosestPoint(explosionCenter) - explosionCenter).sqrMagnitude;

                if (newDistance < previousDistance)
                {
                    affectedItems[item] = hit;
                }
            }
            else
            {
                affectedItems.Add(item, hit);
            }
        }

        // =====================================================
        // 실제 폭발 충격 적용
        // =====================================================

        foreach (var entry in affectedItems)
        {
            Rigidbody rb =
                FindItemRigidbody(entry.Key, entry.Value);

            if (rb == null || rb.isKinematic)
                continue;

            rb.WakeUp();
            rb.AddExplosionForce(
                explosionForce,
                explosionCenter,
                explosionRadius,
                upwardsModifier,
                ForceMode.Impulse
            );
        }
    }
}