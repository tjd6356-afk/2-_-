using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class StickyMinigunWeapon : WeaponBase, IAmmoWeapon
{
    [Header("Minigun References")]
    [Tooltip("총알 및 히트스캔 궤적이 시작될 총구 위치 Transform")]
    [SerializeField] private Transform firePoint;

    [Tooltip("일반 탄환 히트스캔 궤적을 그려줄 LineRenderer 프리팹")]
    [SerializeField] private MinigunTrailVFX trailPrefab;

    [Header("Sticky Round Upgrade (부착탄 업그레이드 설정)")]
    [Tooltip("적중 시 탄착 지점에 생성될 동그란 부착탄 프리팹 (MinigunStickyRound 컴포넌트 포함)")]
    [SerializeField] private MinigunStickyRound stickyRoundPrefab;

    [Tooltip("(선택) 특수탄 발사 시 Fire Point에서 발생할 총구 파티클 프리팹")]
    [SerializeField] private GameObject stickyMuzzleVFXPrefab;

    [Tooltip("총구 파티클이 자동으로 삭제되기까지의 시간 (초)")]
    [Min(0.1f)]
    [SerializeField] private float stickyMuzzleVFXCleanupDelay = 1.5f;

    [Tooltip("ON: 총구 파티클이 Fire Point를 따라 움직임 / OFF: 발사 위치에 고정 생성")]
    [SerializeField] private bool attachMuzzleVFXToFirePoint = true;

    [Tooltip("(선택) 특수탄 발사 시 사용할 전용 궤적 프리팹. 비워두면 기본 Trail Prefab을 사용합니다.")]
    [SerializeField] private MinigunTrailVFX specialTrailPrefab;

    [Tooltip("한 발당 부착탄이 발사될 확률 (0.1 = 10%)")]
    [SerializeField, Range(0f, 1f)] private float stickyProcChance = 0.1f;

    [Tooltip("부착탄이 적에게 달라붙어 유지되는 시간 (초)")]
    [Min(0.1f)]
    [SerializeField] private float stickyDuration = 3.0f;

    [Tooltip("부착탄이 지속 데미지를 입히는 간격 (초)")]
    [Min(0.05f)]
    [SerializeField] private float stickyTickInterval = 0.5f;

    [Tooltip("틱당 지속 데미지 배율 (PlayerStats.AttackPower × 배율)")]
    [Min(0f)]
    [SerializeField] private float stickyTickDamageMultiplier = 0.4f;

    [Tooltip("부착탄 소멸 시 입히는 추가 범위 데미지 배율 (PlayerStats.AttackPower × 배율)")]
    [Min(0f)]
    [SerializeField] private float stickyExpireDamageMultiplier = 1.5f;

    [Tooltip("부착탄 소멸 시 폭발 범위 반경 (m) (0 이하면 부착된 대상만 단일 타격)")]
    [Min(0f)]
    [SerializeField] private float stickyExpireRadius = 2.5f;

    [Tooltip("소멸 범위 데미지 판정에 포함할 레이어")]
    [SerializeField] private LayerMask stickyExplosionMask = ~0;

    [Tooltip("동그란 부착탄이 표면 안쪽으로 너무 파묻히지 않도록 법선 방향으로 띄울 거리")]
    [SerializeField] private float surfaceNormalOffset = 0.04f;

    [Tooltip("ON: 살아있는 적(IHealth)에게 적중했을 때만 부착탄 생성 / OFF: 벽이나 문 등 어디든 맞으면 부착")]
    [SerializeField] private bool onlyStickToLivingTargets = true;

    [Header("Sticky Round Recoil (부착탄 전용 반동)")]
    [Tooltip("ON: 부착탄 발사 시 일반 탄환과 다른 전용 카메라 반동 적용 / OFF: 일반 탄환과 동일한 반동 사용")]
    [SerializeField] private bool useCustomStickyRecoil = true;

    [Tooltip("부착탄 발사 시 기본 반동에 곱해질 배율 (0으로 두면 아래 Bonus Pitch Kick 고정 반동만 적용)")]
    [Min(0f)]
    [SerializeField] private float stickyRecoilMultiplier = 2.5f;

    [Tooltip("부착탄 발사 시 추가로 더해지는 묵직한 수직(Pitch) 반동 각도")]
    [SerializeField] private float stickyBonusPitchKick = 0.8f;

    [Tooltip("부착탄 발사 시 카메라가 좌우(Yaw)로 흔들리는 비율")]
    [Min(0f)]
    [SerializeField] private float stickyHorizontalKickRatio = 0.8f;

    [Header("Stat Multipliers (스탯 비례 배율)")]
    [Tooltip("플레이어 기본 공격력(AttackPower)에 곱해질 직격 데미지 배율")]
    [SerializeField, Range(0.1f, 3f)] private float damageMultiplier = 0.5f;

    [Tooltip("플레이어 기본 연사속도(FireRate)에 곱해질 최대 연사 배율")]
    [SerializeField, Range(1f, 10f)] private float fireRateMultiplier = 4f;

    [Header("Spooling (예열 시스템)")]
    [Tooltip("최대 연사속도에 도달하기까지 걸리는 조준 시간 (초)")]
    [SerializeField] private float windUpTime = 1.5f;

    [Tooltip("조준 해제 시 총열 회전이 완전히 멈추기까지 걸리는 시간 (초)")]
    [SerializeField] private float windDownTime = 2.0f;

    [Tooltip("최소 이 정도 비율(0.0~1.0) 이상 예열되어야 발사가 시작됨")]
    [SerializeField, Range(0f, 1f)] private float minSpoolToFire = 0.2f;

    [Header("Barrel Rotation (총열 회전)")]
    [Tooltip("회전시킬 총열 모델의 Transform (몸통 말고 총열 부품)")]
    [SerializeField] private Transform barrelTransform;

    [Tooltip("최대 예열 상태(100%)일 때의 1초당 회전 속도")]
    [SerializeField] private float maxBarrelRotationSpeed = 1000f;

    [Tooltip("총열이 회전할 로컬 축 (모델에 따라 X, Y, Z 중 하나를 1로 설정)")]
    [SerializeField] private Vector3 barrelRotationAxis = Vector3.forward;

    [Tooltip("예열 진행도(0~1)에 따른 실제 연사속도 가속 곡선")]
    [SerializeField] private AnimationCurve windUpCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f, 1f));

    [Header("Camera Recoil (일반 탄환 카메라 반동/흔들림)")]
    [Tooltip("공속이 가장 느릴 때(예열 직후)의 '1초당' 총 반동 강도")]
    [SerializeField] private float minCameraKickPerSec = 2.0f;

    [Tooltip("공속이 가장 빠를 때(예열 100%)의 '1초당' 총 반동 강도")]
    [SerializeField] private float maxCameraKickPerSec = 12.0f;

    [Tooltip("카메라가 좌우로 덜덜 흔들리는 비율")]
    [SerializeField] private float horizontalKickRatio = 0.5f;

    [Header("Ammo & Aim")]
    [SerializeField] private int magazineSize = 200;
    [SerializeField] private int maxReserveMagazines = 3;
    [SerializeField] private float baseFullReloadTime = 4.5f;
    [SerializeField] private float maxAimDistance = 150f;
    [SerializeField] private LayerMask aimMask = ~0;

    [Header("Door Impact")]
    [Tooltip("미니건 한 발이 문에 전달하는 가상의 탄속")]
    [SerializeField] private float doorImpactSpeed = 45f;

    [Header("Item Impact")]
    [Tooltip("미니건 한 발이 아이템에 전달하는 가상의 탄속")]
    [SerializeField] private float itemImpactSpeed = 8f;

    // Runtime Variables
    private int currentAmmo;
    private int reserveMagazines;
    private bool isReloading;
    private bool ammoInitialized;

    private float currentSpool = 0f;
    private float fireCooldownTimer = 100f;

    private ThirdPersonCamera thirdPersonCam;

    public int CurrentAmmo => currentAmmo;
    public int MagazineSize => magazineSize;
    public int ReserveMagazines => reserveMagazines;
    public bool IsReloading => isReloading;
    public event Action OnAmmoStateChanged;

    public override void Equip()
    {
        base.Equip();

        if (!ammoInitialized)
        {
            currentAmmo = magazineSize;
            reserveMagazines = maxReserveMagazines;
            ammoInitialized = true;
        }

        currentSpool = 0f;

        if (PlayerCamera != null)
        {
            thirdPersonCam = PlayerCamera.GetComponent<ThirdPersonCamera>();
        }

        NotifyAmmo();
    }

    private void Update()
    {
        if (PlayerCamera == null || PlayerStats == null || Mouse.current == null) return;

        fireCooldownTimer += Time.deltaTime;

        if (isReloading) return;

        bool isAiming = Mouse.current.rightButton.isPressed;
        bool isShooting = Mouse.current.leftButton.isPressed;

        if (isAiming)
            currentSpool = Mathf.MoveTowards(currentSpool, 1f, Time.deltaTime / windUpTime);
        else
            currentSpool = Mathf.MoveTowards(currentSpool, 0f, Time.deltaTime / windDownTime);

        if (barrelTransform != null)
        {
            float currentRotationSpeed = maxBarrelRotationSpeed * currentSpool;
            barrelTransform.Rotate(barrelRotationAxis * currentRotationSpeed * Time.deltaTime, Space.Self);
        }

        if (isAiming && isShooting)
        {
            TryShoot();
        }
    }

    private void TryShoot()
    {
        if (currentSpool < minSpoolToFire) return;

        float spoolMultiplier = windUpCurve.Evaluate(currentSpool);
        float maxFireRate = PlayerStats.FireRate * fireRateMultiplier;
        float finalFireRate = Mathf.Max(0.01f, maxFireRate * spoolMultiplier);

        float currentRequiredDelay = 1f / finalFireRate;

        if (fireCooldownTimer > currentRequiredDelay)
        {
            fireCooldownTimer = currentRequiredDelay;
        }

        if (fireCooldownTimer < currentRequiredDelay) return;

        if (currentAmmo <= 0)
        {
            if (reserveMagazines > 0) LoadNextMagazine();
            else TryFullReload();
            return;
        }

        if (firePoint == null || trailPrefab == null) return;

        Shoot(currentRequiredDelay);

        fireCooldownTimer -= currentRequiredDelay;
    }

    private void Shoot(float delay)
    {
        // =========================================================
        // 특수탄(부착탄) 발사 여부 판정
        // =========================================================
        bool isStickyShot =
            stickyRoundPrefab != null &&
            stickyProcChance > 0f &&
            UnityEngine.Random.value <= stickyProcChance;

        // =========================================================
        // Camera Recoil (일반탄 / 부착탄 분기 적용)
        // =========================================================
        if (thirdPersonCam != null)
        {
            float currentKickPerSec = Mathf.Lerp(minCameraKickPerSec, maxCameraKickPerSec, currentSpool);
            float baseKickThisShot = currentKickPerSec * delay;

            float kickPitch;
            float kickYaw;

            if (isStickyShot && useCustomStickyRecoil)
            {
                float stickyKick = baseKickThisShot * stickyRecoilMultiplier + stickyBonusPitchKick;
                kickPitch = stickyKick;
                kickYaw = UnityEngine.Random.Range(-stickyKick, stickyKick) * stickyHorizontalKickRatio;
            }
            else
            {
                kickPitch = baseKickThisShot;
                kickYaw = UnityEngine.Random.Range(-baseKickThisShot, baseKickThisShot) * horizontalKickRatio;
            }

            thirdPersonCam.AddRecoil(kickPitch, kickYaw);
        }

        // =========================================================
        // 특수탄 총구 파티클 생성
        // =========================================================
        if (isStickyShot)
        {
            SpawnStickyMuzzleVFX();
        }

        // =========================================================
        // 화면 중앙으로 Ray
        // =========================================================
        Ray aimRay = PlayerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        Vector3 targetPoint;

        // =========================================================
        // Hit
        // =========================================================
        if (Physics.Raycast(
                aimRay,
                out RaycastHit hit,
                maxAimDistance,
                aimMask,
                QueryTriggerInteraction.Ignore))
        {
            targetPoint = hit.point;

            // 회전문 / 미닫이문 Raycast 명중
            DoorHitUtility.HitRaycast(hit, aimRay.direction, doorImpactSpeed);

            // 아이템 Raycast 명중
            ItemHitUtility.HitRaycast(hit, aimRay.direction, itemImpactSpeed);

            // Enemy / NPC 공통 체력 검색
            IHealth health = hit.collider.GetComponentInParent<IHealth>();
            bool isAliveTarget = health != null && !health.IsDead;

            if (isAliveTarget)
            {
                float finalDamage = PlayerStats.AttackPower * damageMultiplier;

                CombatImpact.Apply(
                    health,
                    finalDamage,
                    false,
                    aimRay.direction
                );
            }

            // 특수탄 당첨 시 탄착 지점에 부착탄 생성 및 대상에 부착
            if (isStickyShot && (!onlyStickToLivingTargets || isAliveTarget))
            {
                SpawnStickyRound(hit, health);
            }
        }
        else
        {
            targetPoint = aimRay.GetPoint(maxAimDistance);
        }

        // =========================================================
        // Trail (특수탄 전용 트레일이 있으면 우선 사용)
        // =========================================================
        MinigunTrailVFX selectedTrail = (isStickyShot && specialTrailPrefab != null)
            ? specialTrailPrefab
            : trailPrefab;

        MinigunTrailVFX trail = Instantiate(
            selectedTrail,
            firePoint.position,
            Quaternion.identity
        );

        trail.DrawTrail(firePoint.position, targetPoint);

        // =========================================================
        // Ammo
        // =========================================================
        currentAmmo--;
        NotifyAmmo();

        if (currentAmmo <= 0)
        {
            if (reserveMagazines > 0)
            {
                LoadNextMagazine();
            }
            else
            {
                TryFullReload();
            }
        }
    }

    private void SpawnStickyMuzzleVFX()
    {
        if (stickyMuzzleVFXPrefab == null || firePoint == null)
            return;

        GameObject muzzleVfx = Instantiate(
            stickyMuzzleVFXPrefab,
            firePoint.position,
            firePoint.rotation
        );

        if (attachMuzzleVFXToFirePoint)
        {
            muzzleVfx.transform.SetParent(firePoint, true);
        }

        if (stickyMuzzleVFXCleanupDelay > 0f)
        {
            Destroy(muzzleVfx, stickyMuzzleVFXCleanupDelay);
        }
    }

    private void SpawnStickyRound(RaycastHit hit, IHealth targetHealth)
    {
        Vector3 spawnPosition = hit.point + hit.normal * surfaceNormalOffset;
        Quaternion spawnRotation = hit.normal.sqrMagnitude > 0.0001f
            ? Quaternion.LookRotation(hit.normal)
            : Quaternion.identity;

        MinigunStickyRound stickyInstance = Instantiate(
            stickyRoundPrefab,
            spawnPosition,
            spawnRotation
        );

        float tickDamage = PlayerStats.AttackPower * stickyTickDamageMultiplier;
        float expireDamage = PlayerStats.AttackPower * stickyExpireDamageMultiplier;

        stickyInstance.Initialize(
            targetHealth,
            hit.collider.transform,
            tickDamage,
            expireDamage,
            stickyDuration,
            stickyTickInterval,
            stickyExpireRadius,
            stickyExplosionMask,
            PlayerStats
        );
    }

    private void LoadNextMagazine()
    {
        if (reserveMagazines <= 0) return;
        reserveMagazines--;
        currentAmmo = magazineSize;
        NotifyAmmo();
    }

    private void TryFullReload()
    {
        if (isReloading || (currentAmmo > 0 || reserveMagazines > 0)) return;
        StartCoroutine(FullReloadRoutine());
    }

    private IEnumerator FullReloadRoutine()
    {
        isReloading = true;
        currentSpool = 0f;
        NotifyAmmo();

        float reloadTime = PlayerStats.GetReloadTime(baseFullReloadTime);
        yield return new WaitForSeconds(reloadTime);

        currentAmmo = magazineSize;
        reserveMagazines = maxReserveMagazines;
        isReloading = false;
        NotifyAmmo();
    }

    private void NotifyAmmo() => OnAmmoStateChanged?.Invoke();

    public override void Unequip()
    {
        StopAllCoroutines();
        isReloading = false;
        currentSpool = 0f;
        NotifyAmmo();
        base.Unequip();
    }
}