using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public class GrenadeProjectile : MonoBehaviour
{
    [Header("Explosion Settings")]
    [Tooltip("충돌 후 폭발까지 걸리는 시간 (초)")]
    [SerializeField] private float explodeDelay = 2f;
    [SerializeField] private float explosionRadius = 4f;
    [SerializeField] private GameObject explosionVFX;

    [Header("Item Impact")]
    [Tooltip("수류탄 폭발 시 범위 내 아이템을 날려 보내는 힘")]
    [SerializeField] private float itemExplosionForce = 15f;

    [Tooltip("아이템이 위로 솟구치는 비율 (0 = 수평, 0.4 = 대각선 위로 튕김)")]
    [SerializeField] private float itemExplosionUpwardsModifier = 0.4f;


    private float damage;
    private GameObject owner;

    private Rigidbody rb;
    private bool hasImpacted = false;
    private bool hasExploded = false;

    private void Awake()
    {
        rb =
            GetComponent<Rigidbody>();
    }

    // 무기 스크립트에서 수류탄을 던질 때 호출하는 함수
    public void Launch(Vector3 direction, float throwForce, float throwDamage, GameObject thrower)
    {
        damage = throwDamage;
        owner = thrower;


        rb.interpolation =
            RigidbodyInterpolation.Interpolate;

        rb.collisionDetectionMode =
            CollisionDetectionMode.Continuous;

        rb.linearDamping =
            0.5f;

        rb.angularDamping =
            3.5f;

        // 플레이어(발사자)와 수류탄의 충돌 무시 (던지자마자 플레이어 몸에 부딪혀 튕기는 것 방지)
        Collider grenadeCollider = GetComponent<Collider>();
        if (owner != null && grenadeCollider != null)
        {
            Collider[] ownerColliders = owner.GetComponentsInChildren<Collider>();
            foreach (Collider c in ownerColliders)
            {
                Physics.IgnoreCollision(grenadeCollider, c, true);
            }
        }

        // 수류탄 투척 힘 적용
        rb.AddForce(direction * throwForce, ForceMode.Impulse);

        // 자연스럽게 굴러가도록 회전력(토크) 추가
        rb.AddTorque(Random.insideUnitSphere * (throwForce * 0.5f), ForceMode.Impulse);
    }

    private void OnCollisionEnter(
        Collision collision
    )
    {
        if (hasImpacted ||
            hasExploded)
        {
            return;
        }


        // =====================================================
        // 발사자 자신 무시
        // =====================================================

        if (owner != null &&
            (
                collision.gameObject == owner ||
                collision.transform.IsChildOf(
                    owner.transform
                )
            ))
        {
            return;
        }


        // =====================================================
        // 회전문 / 미닫이문 및 아이템 직접 충돌
        // =====================================================

        Vector3 grenadeVelocity =
            rb != null
            ? rb.linearVelocity
            : Vector3.zero;


        Vector3 hitPoint =
            collision.contactCount > 0
            ? collision.GetContact(0).point
            : transform.position;


        DoorHitUtility.HitProjectile(
            collision.collider,
            grenadeVelocity,
            hitPoint
        );

        ItemHitUtility.HitProjectile(
            collision.collider,
            grenadeVelocity,
            hitPoint
        );


        // =====================================================
        // 어딘가에 처음 부딪힌 순간 폭발 Timer 시작
        // =====================================================

        hasImpacted =
            true;


        Invoke(
            nameof(Explode),
            explodeDelay
        );
    }

    private void Explode()
    {
        if (hasExploded) return;
        hasExploded = true;
        CancelInvoke(nameof(Explode));

        // 1. 폭발 이펙트 생성 (기존 ExplosionVFX 연동)
        if (explosionVFX != null)
        {
            GameObject vfx = Instantiate(explosionVFX, transform.position, Quaternion.identity);

            ExplosionVFX effectScript = vfx.GetComponent<ExplosionVFX>();
            if (effectScript != null)
            {
                effectScript.SetRadius(explosionRadius);
            }
            else
            {
                vfx.transform.localScale = Vector3.one * (explosionRadius * 2f);
                Destroy(vfx, 1f);
            }
        }

        // 2. 광역 범위 탐색 및 아이템 폭발 충격 적용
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


            // =====================================================
            // 발사자 자신 제외
            // =====================================================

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
            // Door 폭발 반응
            // =====================================================

            DoorController door =
                hit.GetComponentInParent<DoorController>();


            if (door != null &&
                affectedDoors.Add(door))
            {
                // ==========================================
                // 폭발 중심에서 가장 가까운 Collider 지점
                // ==========================================

                Vector3 hitPoint =
                    hit.ClosestPoint(
                        transform.position
                    );


                // 폭발 중심이 Collider 안쪽에 있는 경우 등에 대비
                if (
                    (
                        hitPoint -
                        transform.position
                    ).sqrMagnitude <
                    0.0001f
                )
                {
                    hitPoint =
                        hit.bounds.center;
                }


                // ==========================================
                // 거리 계산
                // ==========================================

                float distance =
                    Vector3.Distance(
                        transform.position,
                        hitPoint
                    );


                // ==========================================
                // 0 = 폭발 끝부분
                // 1 = 폭발 중심
                // ==========================================

                float strength =
                    1f -
                    Mathf.Clamp01(
                        distance /
                        explosionRadius
                    );


                door.HitByExplosion(
                    transform.position,
                    hitPoint,
                    strength
                );
            }


            // =====================================================
            // 기존 Damage
            // =====================================================

            IHealth health =
                hit.GetComponentInParent<IHealth>();


            if (health != null &&
                !health.IsDead)
            {
                if (damagedTargets.Add(
                        health))
                {
                    // =====================================================
                    // 폭발 방향 기반 피격 연출
                    // =====================================================

                    Vector3 explosionDirection =
                        hit.bounds.center -
                        transform.position;


                    // 플레이어가 사용한 폭발 무기인지 확인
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
        }

        // 수류탄 오브젝트 삭제
        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }
}