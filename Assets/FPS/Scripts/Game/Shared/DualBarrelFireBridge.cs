using UnityEngine;
using Unity.FPS.Game;

namespace Unity.FPS.Game
{
    /// <summary>
    /// Simple bridge that makes two WeaponControllers fire simultaneously.
    /// Attach to the WeaponRoot and assign both WeaponControllers.
    /// </summary>
    public class DualBarrelFireBridge : MonoBehaviour
    {
        [Header("Dual Barrel Setup")]
        [Tooltip("Left barrel WeaponController")]
        public WeaponController LeftWeapon;
        
        [Tooltip("Right barrel WeaponController")]
        public WeaponController RightWeapon;

        [Tooltip("Whether both barrels fire simultaneously")]
        public bool SimultaneousFire = true;

        /// <summary>
        /// Call this to fire both barrels (called by EnemyController via OnShoot event)
        /// </summary>
        public void FireBothBarrels()
        {
            if (LeftWeapon != null)
            {
                LeftWeapon.HandleShootInputs(false, true, false);
            }
            
            if (RightWeapon != null)
            {
                RightWeapon.HandleShootInputs(false, true, false);
            }
        }

        /// <summary>
        /// Subscribe to left weapon's OnShoot to trigger right weapon
        /// </summary>
        void Awake()
        {
            if (LeftWeapon != null)
            {
                LeftWeapon.OnShoot += OnLeftWeaponFired;
            }
        }

        void OnLeftWeaponFired()
        {
            if (RightWeapon != null && SimultaneousFire)
            {
                RightWeapon.HandleShootInputs(false, true, false);
            }
        }

        void OnDestroy()
        {
            if (LeftWeapon != null)
            {
                LeftWeapon.OnShoot -= OnLeftWeaponFired;
            }
        }

        void OnDrawGizmosSelected()
        {
            if (LeftWeapon?.WeaponMuzzle != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(LeftWeapon.WeaponMuzzle.position, 0.05f);
            }
            if (RightWeapon?.WeaponMuzzle != null)
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawWireSphere(RightWeapon.WeaponMuzzle.position, 0.05f);
            }
        }
    }
}