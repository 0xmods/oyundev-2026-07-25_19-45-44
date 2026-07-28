using UnityEngine;
using Unity.FPS.Game;

namespace Unity.FPS.Game
{
    [RequireComponent(typeof(AudioSource))]
    public class DualBarrelWeaponController : WeaponController
    {
        [Header("Dual Barrel Settings")]
        [Tooltip("Second muzzle for dual barrel firing")]
        public Transform SecondWeaponMuzzle;

        [Tooltip("Whether both barrels fire at exactly the same time (true) or slightly staggered (false)")]
        public bool SimultaneousFire = true;

        [Tooltip("Delay between left and right barrel fire when not simultaneous (seconds)")]
        public float StaggerDelay = 0.05f;

        protected void Awake()
        {
            if (SecondWeaponMuzzle == null)
            {
                Debug.LogWarning("[DualBarrelWeaponController] " + name + ": SecondWeaponMuzzle not assigned! Dual barrel firing disabled.");
            }
        }

        public void FireSecondBarrel()
        {
            if (SecondWeaponMuzzle != null && ProjectilePrefab != null)
            {
                FireFromMuzzle(SecondWeaponMuzzle);
            }
        }

        void FireFromMuzzle(Transform muzzle)
        {
            int bulletsPerShotFinal = ShootType == WeaponShootType.Charge
                ? Mathf.CeilToInt(CurrentCharge * BulletsPerShot)
                : BulletsPerShot;

            for (int i = 0; i < bulletsPerShotFinal; i++)
            {
                Vector3 shotDirection = GetShotDirectionWithinSpread(muzzle);
                ProjectileBase newProjectile = Instantiate(ProjectilePrefab, muzzle.position,
                    Quaternion.LookRotation(shotDirection));
                newProjectile.Shoot(this);
            }

            if (MuzzleFlashPrefab != null)
            {
                GameObject muzzleFlashInstance = Instantiate(MuzzleFlashPrefab, muzzle.position,
                    muzzle.rotation, muzzle.transform);
                if (UnparentMuzzleFlash)
                {
                    muzzleFlashInstance.transform.SetParent(null);
                }
                Destroy(muzzleFlashInstance, 2f);
            }

            // ShootShell() is protected, cannot call from derived class
            // if (HasPhysicalBullets && EjectionPort != null)
            // {
            //     ShootShell();
            // }
        }

        protected void OnDrawGizmosSelected()
        {
            if (SecondWeaponMuzzle != null)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireSphere(SecondWeaponMuzzle.position, 0.05f);
                Gizmos.DrawRay(SecondWeaponMuzzle.position, SecondWeaponMuzzle.forward * 1f);
            }
        }
    }
}
