using UnityEngine;
using Unity.FPS.Game;

namespace Unity.FPS.AI
{
    /// <summary>
    /// Melee-only weapon controller for Walker enemies.
    /// No projectiles, just direct damage in attack range.
    /// </summary>
    public class MeleeWeaponController : MonoBehaviour
    {
        [Header("Melee Parameters")]
        [Tooltip("Damage dealt per hit")]
        public float MeleeDamage = 20f;

        [Tooltip("Attack range from weapon muzzle")]
        public float AttackRange = 2.5f;

        [Tooltip("Minimum time between attacks")]
        public float AttackCooldown = 1.5f;

        [Tooltip("Layer mask for valid targets")]
        public LayerMask TargetLayers;

        [Header("References")]
        [Tooltip("The root object for the weapon")]
        public GameObject WeaponRoot;

        [Tooltip("Tip of the weapon, where attacks originate")]
        public Transform WeaponMuzzle;

        [Header("VFX")]
        [Tooltip("VFX prefab to spawn on hit")]
        public GameObject HitVfxPrefab;

        [Header("Audio")]
        [Tooltip("Sound played on hit")]
        public AudioClip HitSound;

        float m_LastAttackTime = float.NegativeInfinity;
        AudioSource m_AudioSource;
        GameObject m_Owner;
        Collider[] m_SelfColliders;

        public GameObject Owner
        {
            get => m_Owner;
            set
            {
                m_Owner = value;
                if (m_Owner != null)
                {
                    m_AudioSource = m_Owner.GetComponent<AudioSource>();
                    m_SelfColliders = m_Owner.GetComponentsInChildren<Collider>();
                }
            }
        }

        void Awake()
        {
            if (WeaponRoot == null)
                WeaponRoot = gameObject;
            
            if (WeaponMuzzle == null)
                WeaponMuzzle = transform;
        }

        /// <summary>
        /// Try to perform a melee attack on the target.
        /// </summary>
        /// <param name="targetPosition">Position of the target</param>
        /// <returns>True if attack was performed</returns>
        public bool TryMeleeAttack(Vector3 targetPosition)
        {
            // Check cooldown
            if (Time.time < m_LastAttackTime + AttackCooldown)
                return false;

            // Check range
            Vector3 attackOrigin = WeaponMuzzle != null ? WeaponMuzzle.position : transform.position;
            float distance = Vector3.Distance(attackOrigin, targetPosition);
            
            if (distance > AttackRange)
                return false;

            // Raycast to check line of sight and hit
            Vector3 direction = (targetPosition - attackOrigin).normalized;
            if (Physics.Raycast(attackOrigin, direction, out RaycastHit hit, AttackRange, TargetLayers, QueryTriggerInteraction.Ignore))
            {
                // Check if hit the target (or valid damageable)
                var health = hit.collider.GetComponentInParent<Unity.FPS.Game.Health>();
                if (health != null && health.gameObject != m_Owner)
                {
                    // Apply damage
                    health.TakeDamage(MeleeDamage, m_Owner);

                    // Spawn hit VFX
                    if (HitVfxPrefab != null)
                    {
                        var vfx = Instantiate(HitVfxPrefab, hit.point, Quaternion.LookRotation(hit.normal));
                        Destroy(vfx, 2f);
                    }

                    // Play hit sound
                    if (HitSound != null && m_AudioSource != null)
                    {
                        AudioUtility.CreateSFX(HitSound, hit.point, AudioUtility.AudioGroups.EnemyAttack, 0f);
                    }

                    m_LastAttackTime = Time.time;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Show/hide the weapon (for weapon swapping compatibility)
        /// </summary>
        public void ShowWeapon(bool show)
        {
            if (WeaponRoot != null)
                WeaponRoot.SetActive(show);
        }

        /// <summary>
        /// Orient weapon towards target (for compatibility with EnemyController)
        /// </summary>
        public void OrientTowards(Vector3 lookPosition)
        {
            if (WeaponRoot != null)
            {
                Vector3 direction = (lookPosition - WeaponRoot.transform.position).normalized;
                if (direction.sqrMagnitude > 0.001f)
                {
                    WeaponRoot.transform.forward = direction;
                }
            }
        }

        /// <summary>
        /// Handle shoot inputs - called by EnemyController
        /// </summary>
        /// <param name="shootDown">Not used for melee</param>
        /// <param name="shootHeld">Not used for melee</param>
        /// <param name="shootUp">Not used for melee</param>
        /// <returns>True if attack was performed</returns>
        public bool HandleShootInputs(bool shootDown, bool shootHeld, bool shootUp)
        {
            // For melee, we just return false here.
            // Actual melee attacks are handled by EnemyWalker directly.
            // This method exists for EnemyController compatibility.
            return false;
        }

        void OnDrawGizmosSelected()
        {
            // Draw attack range
            Gizmos.color = Color.red;
            Vector3 origin = WeaponMuzzle != null ? WeaponMuzzle.position : transform.position;
            Gizmos.DrawWireSphere(origin, AttackRange);
        }
    }
}