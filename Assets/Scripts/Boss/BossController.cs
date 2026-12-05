using UnityEngine;

namespace AshenTrial
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController), typeof(Health))]
    public sealed class BossController : MonoBehaviour
    {
        public enum BossState { Ready, Chase, Attack, Recovery, Dead }
        public enum AttackPhase { None, Windup, Active, Interval }
        public enum Pattern { None, MeleeCombo, Charge, CircleAoE }
        public enum FightPhase { One = 1, Two = 2 }
        private const float RangeTolerance = 0.01f;
        private const int MeleeSwingCount = 3;

        [SerializeField] private BossConfig config;
        [SerializeField] private Health health;
        [SerializeField] private Transform target;
        [SerializeField] private Health targetHealth;
        [SerializeField] private AttackHitbox hitbox;
        [SerializeField] private BossTelegraph telegraph;
        [SerializeField] private GameAudio gameAudio;
        [SerializeField] private BossPhaseTransitionVfx phaseTransition;
        [SerializeField, Min(0f)] private float meleeDirectionLockLead = 0.15f;
        [SerializeField] private FightPhase fightPhase = FightPhase.One;
        [SerializeField] private BossState state;
        [SerializeField] private AttackPhase phase;
        [SerializeField] private Pattern currentPattern;
        [SerializeField] private Pattern previousPattern;
        [SerializeField] private int swingIndex;
        private CharacterController controller;
        private float remainingTime;
        private float verticalSpeed;
        private Vector3 chargeDirection;
        private float chargeRemaining;
        private bool chargeTargetLocked;
        private bool chargeHitObstacle;
        private bool chargeDealtDamage;
        private Vector3 chargeStart;
        private float chargeWidth;
        private float chargeLength;
        private float chargeReadyAt;
        private float aoeReadyAt;
        private bool patternPhaseTwo;

        public BossState State => state;
        public float PhaseTimeRemaining => remainingTime;
        public AttackPhase Phase => phase;
        public Pattern CurrentPattern => currentPattern;
        public Pattern PreviousPattern => previousPattern;
        public int SwingIndex => swingIndex;
        public FightPhase CurrentFightPhase => fightPhase;
        public float CurrentAoERadius => state == BossState.Attack || state == BossState.Recovery ?
            (patternPhaseTwo ? config.PhaseTwoAoERadius : config.AoERadius) :
            (fightPhase == FightPhase.Two ? config.PhaseTwoAoERadius : config.AoERadius);
        public float ChargeCooldownRemaining => Mathf.Max(0f, chargeReadyAt - Time.time);
        public float AoECooldownRemaining => Mathf.Max(0f, aoeReadyAt - Time.time);

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (config == null || health == null || target == null || targetHealth == null || hitbox == null || telegraph == null)
            {
                Debug.LogError("BossController: Config, Health, Target, Target Health, Hitbox, Telegraph 참조가 필요합니다.", this);
                enabled = false;
                return;
            }
            health.Initialize(config.MaxHealth);
            fightPhase = FightPhase.One;
            // 플레이어 전방 마커에는 몸체 밖의 Solid Collider가 있다.
            // 몸체 충돌은 유지하되 시각용 자식 Collider가 접근을 막지 않도록 제외한다.
            BossLocomotion.IgnoreTargetChildSolidColliders(controller, target);
            StopAttack();
            state = BossState.Ready;
        }

        private void OnEnable()
        {
            if (targetHealth != null) targetHealth.DamageAppliedBy += OnTargetDamageApplied;
            if (health != null)
            {
                health.Died += OnDeath;
                health.Damaged += UpdateFightPhase;
            }
        }

        private void OnDisable()
        {
            if (targetHealth != null) targetHealth.DamageAppliedBy -= OnTargetDamageApplied;
            if (health != null)
            {
                health.Died -= OnDeath;
                health.Damaged -= UpdateFightPhase;
            }
            StopAttack();
            verticalSpeed = 0f;
            state = health != null && health.IsDead ? BossState.Dead : BossState.Ready;
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            if (health.IsDead)
            {
                if (state != BossState.Dead) OnDeath();
                return;
            }
            UpdateFightPhase();
            if (target == null || targetHealth == null || !target.gameObject.activeInHierarchy || targetHealth.IsDead)
            {
                StopAttack();
                state = BossState.Ready;
                return;
            }
            if (!controller.enabled) return;

            if (currentPattern == Pattern.Charge && phase == AttackPhase.Active && chargeDealtDamage)
            {
                EnterRecovery();
                return;
            }

            Vector3 toTarget = target.position - transform.position;
            toTarget.y = 0f;
            Vector3 displacement = Vector3.zero;
            if (state == BossState.Ready || state == BossState.Chase)
            {
                RotateTowards(toTarget);
                float distance = toTarget.magnitude;
                Pattern selected = SelectPattern(distance);
                if (selected != Pattern.None)
                {
                    StartPattern(selected);
                }
                else if (distance > config.AttackRange + RangeTolerance)
                {
                    state = BossState.Chase;
                    float step = Mathf.Min(config.MoveSpeed * Time.deltaTime, distance - config.AttackRange);
                    displacement = toTarget.normalized * step;
                }
                else
                {
                    state = BossState.Ready;
                }
            }
            else if (state == BossState.Attack)
            {
                displacement = UpdatePattern(toTarget);
            }
            else if (state == BossState.Recovery)
            {
                remainingTime -= Time.deltaTime;
                if (remainingTime <= 0f)
                {
                    currentPattern = Pattern.None;
                    state = BossState.Ready;
                }
            }

            // 치명타는 GameOver 처리로 이 보스를 같은 프레임에 비활성화할 수 있다.
            if (!isActiveAndEnabled || !controller.enabled) return;
            verticalSpeed = BossLocomotion.TickGravity(controller, verticalSpeed, Time.deltaTime);
            Vector3 previousPosition = transform.position;
            chargeHitObstacle = false;
            CollisionFlags collision = controller.Move(displacement + Vector3.up * (verticalSpeed * Time.deltaTime));
            if ((collision & CollisionFlags.Above) != 0 && verticalSpeed > 0f) verticalSpeed = 0f;
            if (currentPattern == Pattern.Charge && phase == AttackPhase.Active)
            {
                Vector3 actualMovement = transform.position - previousPosition;
                actualMovement.y = 0f;
                hitbox.SweepMovement(actualMovement);
                if (!isActiveAndEnabled || !controller.enabled) return;
                if (chargeRemaining <= 0f || chargeHitObstacle || chargeDealtDamage)
                    EnterRecovery();
            }
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (currentPattern != Pattern.Charge || phase != AttackPhase.Active || hit.collider == null)
                return;
            if (!IsChargeObstacle(hit)) return;
            DestructiblePillar pillar = hit.collider.GetComponentInParent<DestructiblePillar>();
            if (pillar != null)
            {
                Vector3 direction = chargeDirection.sqrMagnitude > 0.0001f ? chargeDirection : transform.forward;
                pillar.TryBreak(transform.position, direction);
            }
            chargeHitObstacle = true;
        }

        private bool IsChargeObstacle(ControllerColliderHit hit)
        {
            Collider col = hit.collider;
            if (col.isTrigger) return false;
            // 바닥 접촉도 이 콜백을 호출하므로 수직 법선은 장애물로 취급하지 않는다.
            if (Mathf.Abs(hit.normal.y) >= 0.5f) return false;
            if (col.transform.IsChildOf(transform)) return false;
            if (target != null && col.transform != target && col.transform.IsChildOf(target))
                return false;
            return true;
        }

        private Pattern SelectPattern(float distance)
        {
            bool melee = distance <= config.AttackRange + RangeTolerance;
            bool charge = !melee && distance <= config.ChargeTriggerRange + RangeTolerance &&
                ChargeCooldownRemaining <= 0f;
            bool aoe = distance <= CurrentAoERadius && AoECooldownRemaining <= 0f;
            if (melee && previousPattern != Pattern.MeleeCombo) return Pattern.MeleeCombo;
            if (charge && previousPattern != Pattern.Charge) return Pattern.Charge;
            if (aoe && previousPattern != Pattern.CircleAoE) return Pattern.CircleAoE;
            // 다른 실행 가능한 패턴이 없을 때만 직전 패턴을 다시 선택한다.
            if (melee) return Pattern.MeleeCombo;
            if (charge) return Pattern.Charge;
            if (aoe) return Pattern.CircleAoE;
            return Pattern.None;
        }

        private void StartPattern(Pattern pattern)
        {
            currentPattern = pattern;
            previousPattern = pattern;
            // 진행 중인 패턴은 HP 임계값을 넘어도 타이밍과 경고 범위를 유지한다.
            patternPhaseTwo = fightPhase == FightPhase.Two;
            swingIndex = 0;
            phase = AttackPhase.Windup;
            state = BossState.Attack;
            remainingTime = pattern == Pattern.MeleeCombo ? config.AttackWindup :
                pattern == Pattern.Charge ? config.ChargeWindup : config.AoEWindup;
            chargeTargetLocked = false;
            telegraph.Show(pattern, config.ChargeDistance, CurrentAoERadius);
        }

        private Vector3 UpdatePattern(Vector3 toTarget)
        {
            if (currentPattern == Pattern.Charge && phase == AttackPhase.Active)
            {
                float speed = patternPhaseTwo ? config.PhaseTwoChargeSpeed : config.ChargeSpeed;
                float step = Mathf.Min(speed * Time.deltaTime, chargeRemaining);
                chargeRemaining -= step;
                return chargeDirection * step;
            }
            if (phase == AttackPhase.Windup && currentPattern == Pattern.Charge && !chargeTargetLocked &&
                remainingTime <= config.ChargeLockLeadTime)
            {
                LockChargePath();
                chargeTargetLocked = true;
            }
            if (phase == AttackPhase.Windup && currentPattern != Pattern.CircleAoE &&
                (currentPattern != Pattern.MeleeCombo || remainingTime > Mathf.Min(meleeDirectionLockLead, config.AttackWindup)) &&
                (currentPattern != Pattern.Charge || !chargeTargetLocked))
                RotateTowards(toTarget);
            if (phase == AttackPhase.Windup)
                telegraph.Show(currentPattern, config.ChargeDistance, CurrentAoERadius);
            remainingTime -= Time.deltaTime;
            if (remainingTime > 0f) return Vector3.zero;
            telegraph.Hide();

            if (currentPattern == Pattern.MeleeCombo)
            {
                if (phase == AttackPhase.Windup || phase == AttackPhase.Interval)
                {
                    swingIndex++;
                    hitbox.BeginSwing(config.AttackDamage, transform);
                    gameAudio?.PlayBossMeleeSwing();
                    hitbox.SetActive(true);
                    phase = AttackPhase.Active;
                    remainingTime = config.AttackActiveDuration;
                }
                else if (swingIndex < MeleeSwingCount)
                {
                    hitbox.SetActive(false);
                    phase = AttackPhase.Interval;
                    remainingTime = config.MeleeInterval;
                    telegraph.Show(currentPattern, config.ChargeDistance, CurrentAoERadius);
                }
                else EnterRecovery();
            }
            else if (currentPattern == Pattern.Charge)
            {
                if (!chargeTargetLocked)
                {
                    LockChargePath();
                    chargeTargetLocked = true;
                    telegraph.Hide();
                }
                hitbox.BeginSwing(config.ChargeDamage, transform);
                hitbox.SetDamageFilter(IsInsideChargeArea);
                gameAudio?.PlayBossCharge();
                phase = AttackPhase.Active;
                hitbox.SetActive(true);
            }
            else if (currentPattern == Pattern.CircleAoE)
            {
                gameAudio?.PlayBossAoE();
                if (toTarget.magnitude <= CurrentAoERadius)
                    targetHealth.TakeDamage(config.AoEDamage);
                EnterRecovery();
            }
            return Vector3.zero;
        }

        private void EnterRecovery()
        {
            telegraph.Hide();
            hitbox.SetActive(false);
            hitbox.SetDamageFilter(null);
            phase = AttackPhase.None;
            state = BossState.Recovery;
            if (currentPattern == Pattern.Charge)
            {
                remainingTime = config.ChargeRecovery;
                chargeReadyAt = Time.time + config.ChargeCooldown;
            }
            else if (currentPattern == Pattern.CircleAoE)
            {
                remainingTime = config.AoERecovery;
                aoeReadyAt = Time.time + (patternPhaseTwo ? config.PhaseTwoAoECooldown : config.AoECooldown);
            }
            else remainingTime = patternPhaseTwo ? config.PhaseTwoMeleeRecovery : config.AttackRecovery;
        }

        private void UpdateFightPhase()
        {
            if (health.IsDead || fightPhase == FightPhase.Two) return;
            if (health.CurrentHp / health.MaxHp <= config.PhaseTwoHealthRatio)
            {
                fightPhase = FightPhase.Two;
                if (phaseTransition != null) phaseTransition.Play();
            }
        }

        private void LockChargePath()
        {
            Vector3 toPlayer = target.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;
            if (distance > 0.0001f)
            {
                chargeDirection = toPlayer / distance;
            }
            else
            {
                chargeDirection = transform.forward;
                chargeDirection.y = 0f;
                if (chargeDirection.sqrMagnitude < 0.0001f) chargeDirection = Vector3.forward;
                else chargeDirection.Normalize();
            }

            transform.rotation = Quaternion.LookRotation(chargeDirection, Vector3.up);
            telegraph.Show(Pattern.Charge, config.ChargeDistance, CurrentAoERadius);
            chargeStart = telegraph.ChargeStart;
            chargeDirection = telegraph.ChargeDirection;
            chargeWidth = telegraph.ChargeWidth;
            chargeLength = telegraph.ChargeLength;
            chargeRemaining = chargeLength;
            chargeDealtDamage = false;
        }

        private bool IsInsideChargeArea(Collider other)
        {
            Vector3 offset = other.bounds.center - chargeStart;
            float forward = Vector3.Dot(offset, chargeDirection);
            float sideways = Vector3.Dot(offset, Vector3.Cross(Vector3.up, chargeDirection));
            return forward >= 0f && forward <= chargeLength && Mathf.Abs(sideways) <= chargeWidth * 0.5f;
        }

        private void OnTargetDamageApplied(float amount, Transform attacker)
        {
            if (attacker == transform && currentPattern == Pattern.Charge && phase == AttackPhase.Active)
                chargeDealtDamage = true;
        }

        private void RotateTowards(Vector3 direction)
        {
            if (direction.sqrMagnitude < 0.0001f) return;
            Quaternion desired = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, desired, config.RotationSpeed * Time.deltaTime);
        }

        private void StopAttack()
        {
            if (telegraph != null) telegraph.Hide();
            if (hitbox != null)
            {
                hitbox.SetActive(false);
                hitbox.SetDamageFilter(null);
            }
            phase = AttackPhase.None;
            currentPattern = Pattern.None;
            remainingTime = 0f;
            swingIndex = 0;
            chargeRemaining = 0f;
            chargeDirection = Vector3.zero;
            chargeTargetLocked = false;
            chargeDealtDamage = false;
        }

        private void OnDeath()
        {
            StopAttack();
            verticalSpeed = 0f;
            state = BossState.Dead;
        }

        private void OnDrawGizmosSelected()
        {
            if (config == null) return;
            Color previous = Gizmos.color;
            Gizmos.color = Color.cyan;
            const int segments = 64;
            float radius = Application.isPlaying ? CurrentAoERadius : config.AoERadius;
            Vector3 previousPoint = transform.position + Vector3.right * radius;
            for (int index = 1; index <= segments; index++)
            {
                float angle = index * Mathf.PI * 2f / segments;
                Vector3 point = transform.position +
                    new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                Gizmos.DrawLine(previousPoint, point);
                previousPoint = point;
            }
            Gizmos.color = previous;
        }
    }
}
