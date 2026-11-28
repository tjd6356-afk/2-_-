using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ClusterRocketProjectile : MonoBehaviour
{
    [Header("Rocket Movement")]
    [SerializeField] private float initialSpeed = 5f;
    [SerializeField] private float maxSpeed = 35f;
    [SerializeField] private float acceleration = 20f;

    [Header("Explosion Settings")]
    [Tooltip("충돌 시 폭발을 일으킬 대상 태그 목록")]
    [SerializeField] private List<string> impactTags = new List<string> { "Enemy", "Wall", "Floor" };
    [SerializeField] private float explosionRadius = 4f;
    [SerializeField] private float autoExplodeTime = 2f;

    [Header("Item Impact")]
    [Tooltip("모탄 폭발 시 범위 내 아이템을 밀어내는 힘")]
    [SerializeField] private float itemExplosionForce = 12f;

    [Tooltip("아이템이 위로 튀어 오르는 비율")]
    [SerializeField] private float itemExplosionUpwardsModifier = 0.35f;

    [Header("Effect")]
    [SerializeField] private GameObject explosionVFX;

    // =========================================================
    // 클러스터 폭탄(자탄) 세팅
    // =========================================================
    [Header("Cluster Settings")]
    [Tooltip("분수처럼 뿜어질 자탄 프리팹")]
    [SerializeField] private ClusterBomb clusterPrefab;

    [Tooltip("한 번에 흩뿌릴 자탄의 개수")]
    [SerializeField] private int clusterCount = 6;

    [Tooltip("자탄의 폭발 데미지 (메인 로켓 데미지의 몇 배? 예: 0.3 = 30%)")]
    [SerializeField] private float clusterDamageMultiplier = 0.3f;

    [Tooltip("자탄이 위로 뿜어져 나가는 최소 힘 (높이)")]
    [SerializeField] private float minClusterEjectForce = 7f;

    [Tooltip("자탄이 위로 뿜어져 나가는 최대 힘 (높이)")]
    [SerializeField] private float maxClusterEjectForce = 15f;

    [Tooltip("자탄이 옆으로 퍼지는 정도 (0 = 수직 상승, 값이 클수록 넓게 퍼짐)")]
    [SerializeField, Range(0f, 2f)] private float horizontalSpread = 0.4f;
    // =========================================================


    private float currentSpeed;
    private float damage;
    private bool hasExploded;
    private GameObject owner;

    public void Launch(Vector3 direction, float attackDamage, GameObject projectileOwner)
    {
        direction.Normalize();
        transform.forward = direction;
        damage = attackDamage;
        owner = projectileOwner;
        currentSpeed = initialSpeed;
        hasExploded = false;

        Collider rocketCollider = GetComponent<Collider>();
        if (owner != null && rocketCollider != null)
        {
            Collider[] ownerColliders = owner.GetComponentsInChildren<Collider>();
            foreach (Collider ownerCollider in ownerColliders)
            {
                if (ownerCollider == null) continue;
                Physics.IgnoreCollision(rocketCollider, ownerCollider, true);
            }
        }

        Invoke(nameof(Explode), autoExplodeTime);
    }

    private void Update()
    {
        if (hasExploded) return;
        currentSpeed += acceleration * Time.deltaTime;
        currentSpeed = Mathf.Min(currentSpeed, maxSpeed);
        transform.position += transform.forward * currentSpeed * Time.deltaTime;
    }

    private void OnTriggerEnter(
        Collider other
    )
    {
        if (other == null)
            return;

        Vector3 hitPoint =
            other.ClosestPoint(
                transform.position
            );

        CheckImpact(
            other.gameObject,
            other,
            hitPoint
        );
    }

    private void OnCollisionEnter(
        Collision collision
    )
    {
        if (collision == null)
            return;

        Vector3 hitPoint =
            collision.contactCount > 0
            ? collision.GetContact(0).point
            : transform.position;

        CheckImpact(
            collision.gameObject,
            collision.collider,
            hitPoint
        );
    }

    private void CheckImpact(
        GameObject hitObject,
        Collider hitCollider,
        Vector3 hitPoint
    )
    {
        if (hasExploded ||
            hitObject == null)
        {
            return;
        }

        // ==========================================
        // 발사자 자신 제외
        // ==========================================

        if (owner != null)
        {
            if (hitObject == owner ||
                hitObject.transform.IsChildOf(
                    owner.transform
                ))
            {
                return;
            }
        }

        // =====================================================
        // 상호작용 Trigger 제외 (문 / 아이템 줍기 영역)
        // =====================================================

        if (hitCollider != null &&
            hitCollider.isTrigger &&
            (DoorHitUtility.IsDoor(hitCollider) || ItemHitUtility.IsItem(hitCollider)))
        {
            return;
        }

        // =====================================================
        // 회전문 / 미닫이문 직접 명중
        // =====================================================

        Vector3 rocketVelocity =
            transform.forward *
            currentSpeed;

        if (DoorHitUtility.HitProjectile(
                hitCollider,
                rocketVelocity,
                hitPoint))
        {
            Explode();
            return;
        }

        // =====================================================
        // 아이템 본체 직접 명중 시 폭발
        // =====================================================

        if (hitCollider != null &&
            !hitCollider.isTrigger &&
            ItemHitUtility.IsItem(hitCollider))
        {
            Explode();
            return;
        }

        // ==========================================
        // Health / 지정 Tag
        // ==========================================

        IHealth health =
            hitObject.GetComponentInParent<IHealth>();

        if (health != null ||
            impactTags.Contains(
                hitObject.tag))
        {
            Explode();
        }
    }

    private void Explode()
    {
        if (hasExploded) return;
        hasExploded = true;
        CancelInvoke(nameof(Explode));

        // 1. 메인 Explosion VFX
        if (explosionVFX != null)
        {
            GameObject vfx = Instantiate(explosionVFX, transform.position, Quaternion.identity);
            vfx.transform.localScale = Vector3.one * (explosionRadius * 2f);
            Destroy(vfx, 1f);
        }

        // 2. 메인 폭발 범위 탐색 및 아이템 충격 적용
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, explosionRadius);

        ItemHitUtility.HitExplosion(
            hitColliders,
            transform.position,
            explosionRadius,
            itemExplosionForce,
            itemExplosionUpwardsModifier,
            owner
        );

        HashSet<IHealth> damagedTargets = new HashSet<IHealth>();
        HashSet<DoorController> affectedDoors = new HashSet<DoorController>();

        foreach (Collider hit in hitColliders)
        {
            if (hit == null)
                continue;

            // ==========================================
            // 발사자 제외
            // ==========================================

            if (owner != null &&
                (
                    hit.gameObject == owner ||
                    hit.transform.IsChildOf(
                        owner.transform
                    )
                ))
            {
                continue;
            }

            // =====================================================
            // Door 폭발 충격
            // =====================================================

            DoorController door =
                hit.GetComponentInParent<DoorController>();

            if (door != null &&
                affectedDoors.Add(door))
            {
                Vector3 doorHitPoint =
                    hit.ClosestPoint(
                        transform.position
                    );

                if (
                    (
                        doorHitPoint -
                        transform.position
                    ).sqrMagnitude <
                    0.0001f
                )
                {
                    doorHitPoint =
                        hit.bounds.center;
                }

                float distance =
                    Vector3.Distance(
                        transform.position,
                        doorHitPoint
                    );

                float strength =
                    1f -
                    Mathf.Clamp01(
                        distance /
                        Mathf.Max(
                            0.01f,
                            explosionRadius
                        )
                    );

                door.HitByExplosion(
                    transform.position,
                    doorHitPoint,
                    strength
                );
            }

            // =====================================================
            // 기존 Damage
            // =====================================================

            IHealth health =
                hit.GetComponentInParent<IHealth>();

            if (health == null ||
                health.IsDead)
            {
                continue;
            }

            if (damagedTargets.Add(
                    health))
            {
                Vector3 explosionDirection =
                    hit.bounds.center -
                    transform.position;

                if (owner != null &&
                    owner.GetComponentInParent<PlayerStats>() != null)
                {
                    CombatImpact.Apply(
                        health,
                        damage,
                        false,
                        explosionDirection
                    );
                }
                else
                {
                    health.TakeDamage(damage);
                }
            }
        }

        // =====================================================
        // 3. 자탄(Cluster Bombs) 분수처럼 흩뿌리기
        // =====================================================
        if (clusterPrefab != null)
        {
            for (int i = 0; i < clusterCount; i++)
            {
                Vector3 spawnPos = transform.position + Vector3.up * 0.5f;
                ClusterBomb bomb = Instantiate(clusterPrefab, spawnPos, Quaternion.identity);

                float subDamage = damage * clusterDamageMultiplier;
                float randomForce = Random.Range(minClusterEjectForce, maxClusterEjectForce);

                bomb.InitializeAndEject(subDamage, owner, impactTags, randomForce, horizontalSpread);
            }
        }

        Destroy(gameObject);
    }
}