using Unity.FPS.Game;
using UnityEngine;
using UnityEngine.AI;

namespace Unity.FPS.AI
{
    [RequireComponent(typeof(EnemyController))]
    public class EnemyWalker : MonoBehaviour
    {
        public enum AIState
        {
            Patrol,
            Follow,
            Attack,
        }

        public Animator Animator;

        [Header("Melee Attack Settings")]
        [Tooltip("Damage dealt per melee attack")]
        public float MeleeDamage = 20f;

        [Tooltip("Time between melee attacks")]
        public float AttackCooldown = 1.5f;

        [Tooltip("Range at which melee attack can hit")]
        public float MeleeAttackRange = 2.5f;

        [Tooltip("Layer mask for detecting player during attack")]
        public LayerMask AttackLayers;

        [Tooltip("Fraction of the enemy's attack range at which it will stop moving towards target while attacking")]
        [Range(0f, 1f)]
        public float AttackStopDistanceRatio = 0.3f;

        [Header("Visual & Audio Feedback")]
        [Tooltip("The random hit damage effects")]
        public ParticleSystem[] RandomHitSparks;

        public ParticleSystem[] OnDetectVfx;
        public AudioClip OnDetectSfx;

        [Header("Sound")]
        public AudioClip MovementSound;
        public MinMaxFloat PitchDistortionMovementSpeed;

        [Header("Melee Attack Visuals")]
        public ParticleSystem AttackEffect;
        public AudioClip AttackSfx;

        public AIState AiState { get; private set; }
        EnemyController m_EnemyController;
        AudioSource m_AudioSource;
        float m_LastAttackTime = -999f;
        Health m_PlayerHealth;

        const string k_AnimMoveSpeedParameter = "MoveSpeed";
        const string k_AnimAttackParameter = "Attack";
        const string k_AnimAlertedParameter = "Alerted";
        const string k_AnimOnDamagedParameter = "OnDamaged";

        void Start()
        {
            m_EnemyController = GetComponent<EnemyController>();
            DebugUtility.HandleErrorIfNullGetComponent<EnemyController, EnemyWalker>(m_EnemyController, this,
                gameObject);

            m_EnemyController.onAttack += OnAttack;
            m_EnemyController.onDetectedTarget += OnDetectedTarget;
            m_EnemyController.onLostTarget += OnLostTarget;
            m_EnemyController.SetPathDestinationToClosestNode();
            m_EnemyController.onDamaged += OnDamaged;

            // Start patrolling
            AiState = AIState.Patrol;

            // Add audio source for movement sound
            m_AudioSource = GetComponent<AudioSource>();
            if (m_AudioSource == null)
                m_AudioSource = gameObject.AddComponent<AudioSource>();

            if (MovementSound != null)
            {
                m_AudioSource.clip = MovementSound;
                m_AudioSource.loop = true;
                m_AudioSource.spatialBlend = 1f;
                m_AudioSource.Play();
            }

            // Cache player health for melee damage
            var actorsManager = FindAnyObjectByType<ActorsManager>();
            if (actorsManager != null && actorsManager.Player != null)
            {
                m_PlayerHealth = actorsManager.Player.GetComponent<Health>();
            }
        }

        void Update()
        {
            UpdateAiStateTransitions();
            UpdateCurrentAiState();

            float moveSpeed = m_EnemyController.NavMeshAgent.velocity.magnitude;

            // Update animator speed parameter
            if (Animator != null)
                Animator.SetFloat(k_AnimMoveSpeedParameter, moveSpeed);

            // Change pitch of movement sound based on speed
            if (m_AudioSource != null && m_EnemyController.NavMeshAgent.speed > 0)
            {
                m_AudioSource.pitch = Mathf.Lerp(PitchDistortionMovementSpeed.Min, PitchDistortionMovementSpeed.Max,
                    moveSpeed / m_EnemyController.NavMeshAgent.speed);
            }
        }

        void UpdateAiStateTransitions()
        {
            switch (AiState)
            {
                case AIState.Follow:
                    // Transition to attack when close enough for melee
                    if (m_EnemyController.IsSeeingTarget && IsInMeleeRange())
                    {
                        AiState = AIState.Attack;
                        m_EnemyController.SetNavDestination(transform.position);
                    }
                    break;

                case AIState.Attack:
                    // Transition back to follow if target moves out of melee range
                    if (!IsInMeleeRange())
                    {
                        AiState = AIState.Follow;
                    }
                    break;
            }
        }

        void UpdateCurrentAiState()
        {
            switch (AiState)
            {
                case AIState.Patrol:
                    m_EnemyController.UpdatePathDestination();
                    m_EnemyController.SetNavDestination(m_EnemyController.GetDestinationOnPath());
                    break;

                case AIState.Follow:
                    m_EnemyController.SetNavDestination(m_EnemyController.KnownDetectedTarget.transform.position);
                    m_EnemyController.OrientTowards(m_EnemyController.KnownDetectedTarget.transform.position);
                    break;

                case AIState.Attack:
                    // Stop and face target
                    m_EnemyController.OrientTowards(m_EnemyController.KnownDetectedTarget.transform.position);
                    m_EnemyController.SetNavDestination(transform.position);

                    // Attempt melee attack
                    TryMeleeAttack();
                    break;
            }
        }

        bool IsInMeleeRange()
        {
            if (m_EnemyController.KnownDetectedTarget == null)
                return false;

            float distance = Vector3.Distance(transform.position,
                m_EnemyController.KnownDetectedTarget.transform.position);
            return distance <= MeleeAttackRange;
        }

        void TryMeleeAttack()
        {
            if (Time.time - m_LastAttackTime < AttackCooldown)
                return;

            if (m_EnemyController.KnownDetectedTarget == null)
                return;

            m_LastAttackTime = Time.time;

            // Play attack animation
            if (Animator != null)
                Animator.SetTrigger(k_AnimAttackParameter);

            // Play attack sound
            if (AttackSfx != null)
                AudioUtility.CreateSFX(AttackSfx, transform.position, AudioUtility.AudioGroups.EnemyDetection, 1f);

            // Play attack visual effect
            if (AttackEffect != null)
                AttackEffect.Play();

            // Apply melee damage
            ApplyMeleeDamage();
        }

        void ApplyMeleeDamage()
        {
            if (m_PlayerHealth == null)
            {
                var actorsManager = FindAnyObjectByType<ActorsManager>();
                if (actorsManager != null && actorsManager.Player != null)
                    m_PlayerHealth = actorsManager.Player.GetComponent<Health>();
            }

            if (m_PlayerHealth != null)
            {
                m_PlayerHealth.TakeDamage(MeleeDamage, gameObject);
            }
        }

        void OnAttack()
        {
            if (Animator != null)
                Animator.SetTrigger(k_AnimAttackParameter);
        }

        void OnDetectedTarget()
        {
            if (AiState == AIState.Patrol)
            {
                AiState = AIState.Follow;
            }

            for (int i = 0; i < OnDetectVfx.Length; i++)
            {
                OnDetectVfx[i].Play();
            }

            if (OnDetectSfx != null)
            {
                AudioUtility.CreateSFX(OnDetectSfx, transform.position, AudioUtility.AudioGroups.EnemyDetection, 1f);
            }

            if (Animator != null)
                Animator.SetBool(k_AnimAlertedParameter, true);
        }

        void OnLostTarget()
        {
            if (AiState == AIState.Follow || AiState == AIState.Attack)
            {
                AiState = AIState.Patrol;
            }

            for (int i = 0; i < OnDetectVfx.Length; i++)
            {
                OnDetectVfx[i].Stop();
            }

            if (Animator != null)
                Animator.SetBool(k_AnimAlertedParameter, false);
        }

        void OnDamaged()
        {
            if (RandomHitSparks.Length > 0)
            {
                int n = Random.Range(0, RandomHitSparks.Length);
                RandomHitSparks[n].Play();
            }

            if (Animator != null)
                Animator.SetTrigger(k_AnimOnDamagedParameter);
        }
    }
}