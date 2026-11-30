using System.Collections.Generic;
using UnityEngine;

public class MinigunStickyRound : MonoBehaviour
{
    [Header("Expiration VFX (소멸 파티클 설정)")]
    [Tooltip("부착 시간이 끝나고 사라질 때 생성할 파티클 프리팹")]
    [SerializeField] private GameObject expireParticlePrefab;

    [Tooltip("생성된 소멸 파티클 오브젝트가 자동으로 삭제되기까지의 시간 (초)")]
    [Min(0.1f)]
    [SerializeField] private float particleCleanupDelay = 2f;

    [Header("Expire Explosion Settings (소멸 시 범위 공격 설정)")]
    [Tooltip("Initialize에서 별도 반경을 넘기지 않을 때 사용할 기본 폭발 반경 (m)")]
    [Min(0f)]
    [SerializeField] private float defaultExplosionRadius = 2.5f;

    [Tooltip("적의 Is Trigger 콜라이더도 소멸 폭발 범위에 포함할지 여부")]
    [SerializeField] private bool hitTriggerColliders = false;

    [Header("Behavior Settings")]
    [Tooltip("ON: 부착된 적이 부착 시간 전에 먼저 사망하면 즉시 파티클과 범위 공격을 터뜨리며 소멸 / OFF: 남은 시간까지 유지")]
    [SerializeField] private bool popImmediatelyOnTargetDeath = true;

    [Tooltip("ON: 지속/소멸 데미지에도 CombatImpact(피격 숫자/연출) 적용 / OFF: 조용히 체력만 감소")]
    [SerializeField] private bool useCombatImpactForDoT = true;

    private IHealth targetHealth;
    private PlayerStats ownerStats;
    private float damagePerTick;
    private float expireDamage;
    private float duration;
    private float tickInterval;
    private float explosionRadius;
    private LayerMask explosionLayerMask = ~0;

    private float elapsedTime;
    private float tickTimer;
    private bool isInitialized;
    private bool isFinished;

    private void Awake()
    {
        // 부착탄 모델에 콜라이더가 붙어있으면 후속 사격 레이캐스트를 막으므로 자동 비활성화
        Collider[] colliders = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null)
            {
                colliders[i].enabled = false;
            }
        }
    }

    public void Initialize(
        IHealth target,
        Transform attachTransform,
        float tickDamage,
        float stickDuration,
        float interval)
    {
        Initialize(
            target,
            attachTransform,
            tickDamage,
            0f,
            stickDuration,
            interval,
            defaultExplosionRadius,
            ~0,
            null
        );
    }

    public void Initialize(
        IHealth target,
        Transform attachTransform,
        float tickDamage,
        float onExpireDamage,
        float stickDuration,
        float interval)
    {
        Initialize(
            target,
            attachTransform,
            tickDamage,
            onExpireDamage,
            stickDuration,
            interval,
            defaultExplosionRadius,
            ~0,
            null
        );
    }

    public void Initialize(
        IHealth target,
        Transform attachTransform,
        float tickDamage,
        float onExpireDamage,
        float stickDuration,
        float interval,
        float aoeRadius,
        LayerMask aoeMask,
        PlayerStats owner)
    {
        targetHealth = target;
        ownerStats = owner;
        damagePerTick = Mathf.Max(0f, tickDamage);
        expireDamage = Mathf.Max(0f, onExpireDamage);
        duration = Mathf.Max(0.05f, stickDuration);
        tickInterval = Mathf.Max(0.05f, interval);
        explosionRadius = Mathf.Max(0f, aoeRadius);
        explosionLayerMask = aoeMask;

        elapsedTime = 0f;
        tickTimer = 0f;
        isInitialized = true;
        isFinished = false;

        if (attachTransform != null)
        {
            transform.SetParent(attachTransform, true);
        }
    }

    private void Update()
    {
        if (!isInitialized || isFinished)
            return;

        // 부착 대상이 도중에 사망한 경우 처리
        if (popImmediatelyOnTargetDeath &&
            targetHealth != null &&
            targetHealth.IsDead)
        {
            ExpireAndDestroy();
            return;
        }

        elapsedTime += Time.deltaTime;
        tickTimer += Time.deltaTime;

        while (tickTimer >= tickInterval)
        {
            tickTimer -= tickInterval;
            ApplyDamageToTarget(targetHealth, damagePerTick, Vector3.zero);

            if (popImmediatelyOnTargetDeath &&
                targetHealth != null &&
                targetHealth.IsDead)
            {
                ExpireAndDestroy();
                return;
            }
        }

        if (elapsedTime >= duration)
        {
            ExpireAndDestroy();
        }
    }

    private void ApplyDamageToTarget(IHealth target, float amount, Vector3 hitDirection)
    {
        if (target == null || target.IsDead || amount <= 0f)
            return;

        if (useCombatImpactForDoT)
        {
            CombatImpact.Apply(
                target,
                amount,
                false,
                hitDirection
            );
        }
        else
        {
            target.TakeDamage(amount);
        }
    }

    private void ApplyExpireAreaDamage(Vector3 center)
    {
        if (expireDamage <= 0f)
            return;

        // 반경이 0 이하면 부착된 대상만 단일 타격
        if (explosionRadius <= 0f)
        {
            ApplyDamageToTarget(targetHealth, expireDamage, Vector3.zero);
            return;
        }

        HashSet<IHealth> damagedTargets = new HashSet<IHealth>();

        // 부착되어 있던 원본 대상은 범위 경계에 걸치더라도 확정 타격
        if (targetHealth != null && !targetHealth.IsDead)
        {
            damagedTargets.Add(targetHealth);
            ApplyDamageToTarget(targetHealth, expireDamage, Vector3.zero);
        }

        QueryTriggerInteraction triggerMode = hitTriggerColliders
            ? QueryTriggerInteraction.Collide
            : QueryTriggerInteraction.Ignore;

        Collider[] hits = Physics.OverlapSphere(
            center,
            explosionRadius,
            explosionLayerMask,
            triggerMode
        );

        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i];
            if (col == null)
                continue;

            // 발사자(플레이어) 본인 제외
            PlayerStats hitPlayer = col.GetComponentInParent<PlayerStats>();
            if (hitPlayer != null && (ownerStats == null || hitPlayer == ownerStats))
                continue;

            IHealth health = col.GetComponentInParent<IHealth>();
            if (health == null || health.IsDead)
                continue;

            if (!damagedTargets.Add(health))
                continue;

            Vector3 dir = col.bounds.center - center;
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.up;

            ApplyDamageToTarget(health, expireDamage, dir);
        }
    }

    private void ExpireAndDestroy()
    {
        if (isFinished)
            return;

        isFinished = true;

        Vector3 popPosition = transform.position;
        transform.SetParent(null);

        if (expireParticlePrefab != null)
        {
            GameObject vfx = Instantiate(
                expireParticlePrefab,
                popPosition,
                Quaternion.identity
            );

            if (particleCleanupDelay > 0f)
            {
                Destroy(vfx, particleCleanupDelay);
            }
        }

        ApplyExpireAreaDamage(popPosition);

        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        float radiusToDraw = Application.isPlaying ? explosionRadius : defaultExplosionRadius;
        if (radiusToDraw <= 0f)
            return;

        Gizmos.color = new Color(1f, 0.45f, 0.1f, 0.85f);
        Gizmos.DrawWireSphere(transform.position, radiusToDraw);
    }
}