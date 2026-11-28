using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider), typeof(Rigidbody))]
public class ClusterBomb : MonoBehaviour
{
    [Header("Explosion Settings")]
    [SerializeField] private float explosionRadius = 2.5f;
    [SerializeField] private GameObject explosionVFX;

    [Header("Item Impact")]
    [Tooltip("자탄 폭발 시 범위 내 아이템을 살짝 밀어내는 힘")]
    [SerializeField] private float itemExplosionForce = 6f;

    [Tooltip("아이템이 위로 튀어 오르는 비율")]
    [SerializeField] private float itemExplosionUpwardsModifier = 0.25f;

    private float damage;
    private GameObject owner;
    private List<string> impactTags;
    private bool hasExploded = false;

    public void InitializeAndEject(float subDamage, GameObject projectileOwner, List<string> tags, float ejectForce, float horizontalSpread)
    {
        damage = subDamage;
        owner = projectileOwner;
        impactTags = tags;

        TrailRenderer tr = GetComponent<TrailRenderer>();
        if (tr != null)
        {
            tr.emitting = true;
            tr.Clear();
        }

        Rigidbody rb = GetComponent<Rigidbody>();

        Vector2 randomCircle = Random.insideUnitCircle;
        Vector3 horizontalDir = new Vector3(randomCircle.x, 0f, randomCircle.y) * horizontalSpread;

        Vector3 ejectDirection = (Vector3.up + horizontalDir).normalized;

        rb.AddForce(ejectDirection * ejectForce, ForceMode.Impulse);

        Invoke(nameof(Explode), 3f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other == null) return;
        CheckImpact(other.gameObject, other);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision == null) return;
        CheckImpact(collision.gameObject, collision.collider);
    }

    private void CheckImpact(GameObject hitObject, Collider hitCollider)
    {
        if (hasExploded || hitObject == null) return;

        // 발사자(플레이어) 자신과는 충돌 무시
        if (owner != null && (hitObject == owner || hitObject.transform.IsChildOf(owner.transform)))
            return;

        // 아이템 줍기 Trigger 영역은 무시
        if (hitCollider != null && hitCollider.isTrigger && ItemHitUtility.IsItem(hitCollider))
            return;

        // 아이템 본체에 직접 닿으면 폭발
        if (hitCollider != null && !hitCollider.isTrigger && ItemHitUtility.IsItem(hitCollider))
        {
            Explode();
            return;
        }

        // 적(IHealth)이거나, 지정된 태그(Floor, Wall 등)에 닿으면 폭발
        IHealth health = hitObject.GetComponentInParent<IHealth>();
        if (health != null || (impactTags != null && impactTags.Contains(hitObject.tag)))
        {
            Explode();
        }
    }

    private void Explode()
    {
        if (hasExploded) return;
        hasExploded = true;
        CancelInvoke(nameof(Explode));

        // 1. 이펙트 생성 (폭발 범위 연동 포함)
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

        // 2. 광역 범위 탐색 및 아이템 충격 적용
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

        foreach (Collider hit in hitColliders)
        {
            if (owner != null && (hit.gameObject == owner || hit.transform.IsChildOf(owner.transform)))
                continue;

            IHealth health = hit.GetComponentInParent<IHealth>();
            if (health != null && !health.IsDead)
            {
                if (damagedTargets.Add(health))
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
        }

        Destroy(gameObject);
    }
}