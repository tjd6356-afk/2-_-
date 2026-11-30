using UnityEngine;

public class MinigunStickyRound : MonoBehaviour
{
    [Header("Expiration VFX (소멸 파티클 설정)")]
    [Tooltip("부착 시간이 끝나고 사라질 때 생성할 파티클 프리팹")]
    [SerializeField] private GameObject expireParticlePrefab;

    [Tooltip("생성된 소멸 파티클 오브젝트가 자동으로 삭제되기까지의 시간 (초)")]
    [Min(0.1f)]
    [SerializeField] private float particleCleanupDelay = 2f;

    [Header("Behavior Settings")]
    [Tooltip("ON: 부착된 적이 부착 시간 전에 먼저 사망하면 즉시 파티클을 터뜨리며 소멸 / OFF: 남은 시간까지 유지")]
    [SerializeField] private bool popImmediatelyOnTargetDeath = true;

    [Tooltip("ON: 지속 데미지에도 CombatImpact(피격 숫자/연출) 적용 / OFF: 조용히 체력만 감소")]
    [SerializeField] private bool useCombatImpactForDoT = true;

    private IHealth targetHealth;
    private float damagePerTick;
    private float duration;
    private float tickInterval;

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
        targetHealth = target;
        damagePerTick = Mathf.Max(0f, tickDamage);
        duration = Mathf.Max(0.05f, stickDuration);
        tickInterval = Mathf.Max(0.05f, interval);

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
            ApplyTickDamage();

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

    private void ApplyTickDamage()
    {
        if (targetHealth == null || targetHealth.IsDead || damagePerTick <= 0f)
            return;

        if (useCombatImpactForDoT)
        {
            CombatImpact.Apply(
                targetHealth,
                damagePerTick,
                false,
                Vector3.zero
            );
        }
        else
        {
            targetHealth.TakeDamage(damagePerTick);
        }
    }

    private void ExpireAndDestroy()
    {
        if (isFinished)
            return;

        isFinished = true;

        if (expireParticlePrefab != null)
        {
            GameObject vfx = Instantiate(
                expireParticlePrefab,
                transform.position,
                Quaternion.identity
            );

            if (particleCleanupDelay > 0f)
            {
                Destroy(vfx, particleCleanupDelay);
            }
        }

        Destroy(gameObject);
    }
}