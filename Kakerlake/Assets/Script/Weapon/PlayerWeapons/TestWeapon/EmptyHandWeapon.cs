using UnityEngine;

public class EmptyHandWeapon : WeaponBase
{
    // =========================================================
    // Equip
    // =========================================================

    public override void Equip()
    {
        base.Equip();

        Debug.Log(
            "[EmptyHandWeapon] 빈손 상태 장착"
        );
    }


    // =========================================================
    // Unequip
    // =========================================================

    public override void Unequip()
    {
        base.Unequip();

        Debug.Log(
            "[EmptyHandWeapon] 빈손 상태 해제"
        );
    }
}