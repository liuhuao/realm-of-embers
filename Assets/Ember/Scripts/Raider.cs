using UnityEngine;
using UnityEngine.AI;

namespace Ember
{
    [RequireComponent(typeof(Fighter))]
    public sealed class Raider : MonoBehaviour
    {
        public enum Role { Scout, Archer, Shield, King }
        public Role role;
        public Transform warning;
        public Fighter Unit { get; private set; }
        public bool Winding => mode == Mode.Windup;
        public bool Engaged => mode == Mode.Chase || mode == Mode.Windup || mode == Mode.Recover;
        public Vector3 Mark => warning.position;
        public bool Sweeping => role==Role.King && !eruption;
        public bool Blocking => role==Role.Shield && !Frozen && (mode==Mode.Guard || mode==Mode.Chase);
        public string Tell => Frozen ? "冻结" : role switch {
            Role.Archer => Winding ? "瞄准射击" : "射手",
            Role.Shield => Winding ? "盾击" : Blocking ? "正面格挡" : "盾卫",
            Role.King => !Winding ? "灰烬王" : Sweeping ? "横扫" : "地火爆发",
            _ => Unit.elite ? Winding ? "蓄力重砸" : "余烬卫士" : Winding ? "挥击" : ""
        };
        float Radius => role==Role.King ? rules.eruptionRadius : Unit.elite ? 1.78f : 1.06f;
        enum Mode { Guard, Chase, Windup, Recover, Return, Down }
        Mode mode;
        NavMeshAgent agent;
        BattleRules rules;
        float timer, delay, nextPath;
        Vector3 hitAt;
        bool eruption;
        LineRenderer outline;

        public void Bind(BattleRules tuning)
        {
            rules = tuning;
            Unit = GetComponent<Fighter>();
            Unit.Bind(role switch {
                Role.Archer => rules.archerHP, Role.Shield => rules.shieldHP,
                Role.King => rules.kingHP, _ => Unit.elite ? rules.eliteHP : rules.soldierHP
            });
            if (role==Role.Archer) Unit.WeaponType=1;
            if (role==Role.King || role==Role.Archer)
            {
                outline=warning.gameObject.AddComponent<LineRenderer>();
                outline.sharedMaterial=Unit.trail.sharedMaterial;
                outline.startWidth=outline.endWidth=.087f;
                outline.loop=true;
            }
            agent = gameObject.AddComponent<NavMeshAgent>();
            agent.updateRotation = false;
            agent.acceleration = 22;
            agent.radius = Unit.elite ? .68f : .39f;
            agent.speed = role==Role.King ? rules.kingSpeed : Unit.elite ? rules.approach : rules.pursuit;
            agent.stoppingDistance = .08f;
            if (!agent.isOnNavMesh) throw new System.InvalidOperationException(name + " outside walkable region");
            ResetEnemy();
        }

        public bool Frozen => frozen>0 && Unit.Alive;
        float frozen;
        public void Freeze(float seconds)
        {
            frozen = seconds;
            Unit.body.speed = 0;
        }

        public void ResetEnemy()
        {
            frozen = 0;
            eruption = false;
            agent.enabled = false;
            Unit.ResetBody();
            agent.enabled = true;
            if (!agent.Warp(Unit.Home)) throw new System.InvalidOperationException(name + " invalid spawn");
            agent.ResetPath();
            agent.isStopped = true;
            warning.gameObject.SetActive(false);
            nextPath = 0;
            timer = 0;
            mode = Mode.Guard;
        }

        internal bool Blocks(Vector3 source) => Blocking && Vector3.Dot(Unit.Forward,source-Unit.Position)>0;

        internal void RestoreDefeat()
        {
            agent.enabled=false;
            Unit.RestoreDefeat();
            mode=Mode.Down;
            gameObject.SetActive(false);
        }

        public int Wound(int amount,Vector3 source)
        {
            bool blocked=Blocks(source);
            if (blocked) amount=Mathf.Max(1,Mathf.RoundToInt(amount*rules.blockFactor));
            Unit.Hurt(amount);
            if (!Unit.Alive)
            {
                agent.enabled = false;
                warning.gameObject.SetActive(false);
                mode = Mode.Down;
                timer = 1.25f;
            }
            else if (blocked) mode=Mode.Chase;
            else if (!Engaged || (!Unit.elite && !Winding))
            {
                mode = Mode.Recover;
                agent.isStopped = true;
                Unit.Play("Stagger",1.25f,true);
                timer = .22f;
            }
            return amount;
        }

        void Telegraph()
        {
            warning.position=hitAt;
            warning.localScale=Vector3.one*Radius;
            if (outline)
            {
                outline.enabled=Sweeping || role==Role.Archer;
                warning.GetComponentInChildren<MeshRenderer>(true).enabled=!outline.enabled;
                var center=Unit.Position;
                center.y=hitAt.y;
                if (Sweeping)
                {
                    outline.positionCount=26;
                    outline.SetPosition(0,center);
                    for (int i=0;i<=24;i++)
                    {
                        float angle=rules.sweepAngle*(i/12f-1);
                        outline.SetPosition(i+1,center+Quaternion.Euler(0,angle,0)*Unit.Forward*rules.sweepRange);
                    }
                }
                if (role==Role.Archer)
                {
                    var side=transform.right*.45f;
                    outline.positionCount=4;
                    outline.SetPositions(new[]{center-side,center+side,hitAt+side,hitAt-side});
                }
            }
            warning.gameObject.SetActive(true);
        }

        internal bool InStrike(Vector3 target)
        {
            var delta=Vector3.ProjectOnPlane(target-Unit.Position,Vector3.up);
            if (Sweeping) return delta.magnitude<=rules.sweepRange && Vector3.Angle(Unit.Forward,delta)<=rules.sweepAngle;
            if (role==Role.Archer)
            {
                float depth=Vector3.Dot(delta,Unit.Forward);
                return depth>=0 && depth<=rules.shotRange && Mathf.Abs(Vector3.Dot(delta,transform.right))<=.45f;
            }
            return Vector3.ProjectOnPlane(target-hitAt,Vector3.up).magnitude<=Radius+(role==Role.King ? 0 : .17f);
        }

        void Go(Vector3 point)
        {
            agent.isStopped = false;
            if (nextPath <= 0)
            {
                agent.SetDestination(point);
                nextPath = .128f;
            }
            if (agent.desiredVelocity.sqrMagnitude > .04f)
                Unit.Face(agent.desiredVelocity);
            Unit.Play("Run",agent.speed / 3.3f);
        }

        public void Tick(Encounter game, float dt)
        {
            if (Frozen)
            {
                frozen -= dt;
                agent.isStopped = true;
                if (frozen > 0) return;
                Unit.body.speed = Winding ? WindupSpeed : 1;
                nextPath = 0;
            }
            timer -= dt;
            nextPath -= dt;
            if (mode == Mode.Down)
            {
                if (timer <= 0 && gameObject.activeSelf) gameObject.SetActive(false);
                return;
            }
            var target = game.player.Position;
            Vector3 delta = target - Unit.Position;
            delta.y = 0;
            float distance = delta.magnitude;
            bool inZone = Unit.elite ? target.z >= rules.arenaZ : target.z < rules.arenaZ;
            if (Engaged && (!inZone || (!Unit.elite && (target-Unit.Home).sqrMagnitude > 126)))
            {
                mode = Mode.Return;
                nextPath = 0;
                warning.gameObject.SetActive(false);
                Unit.trail.emitting = false;
                Unit.Draw=0;
            }
            if (mode == Mode.Return)
            {
                if ((Unit.Position - Unit.Home).sqrMagnitude < .18f)
                {
                    ResetEnemy();
                    return;
                }
                Go(Unit.Home);
                return;
            }
            if (mode == Mode.Guard)
            {
                if (!inZone || distance > (Unit.elite ? 10.5f : rules.notice)) return;
                mode = Mode.Chase;
            }
            if (mode == Mode.Windup)
            {
                if (role==Role.Archer) Unit.Draw=Mathf.Clamp01(2*(1-timer/delay));
                else Unit.trail.emitting = timer < .174f;
                warning.localScale = Vector3.one * (Radius * (1f + .035f * Mathf.Sin(timer*24f)));
                if (timer > 0) return;
                warning.gameObject.SetActive(false);
                Unit.Draw=0;
                if (InStrike(target) && Field.Clear(Unit.Position, target))
                    game.TakeHit(role switch {
                        Role.Archer => rules.shotDamage, Role.Shield => rules.bashDamage,
                        Role.King => Sweeping ? rules.sweepDamage : rules.eruptionDamage,
                        _ => Unit.elite ? rules.eliteDamage : rules.soldierDamage
                    },this);
                if (!Unit.Alive) return;
                if (role==Role.King) eruption=!eruption;
                mode = Mode.Recover;
                timer = role==Role.King ? rules.kingRecovery : Unit.elite ? .98f : .82f;
                return;
            }
            if (mode == Mode.Recover)
            {
                Unit.trail.emitting = false;
                if (timer > 0)
                {
                    if (timer < .56f && (Unit.Motion == "Smash" || Unit.Motion=="Slash")) Unit.Play("Idle");
                    return;
                }
                mode = Mode.Chase;
                nextPath = 0;
            }
            float reach = role==Role.Archer ? rules.shotRange : eruption ? rules.eruptionReach : Unit.elite ? 2.5f : 1.63f;
            if (distance > reach || !Field.Clear(Unit.Position, target))
            {
                Go(target);
                return;
            }
            agent.isStopped = true;
            Unit.Face(delta);
            Unit.Play("Idle");
            if (!game.CanWindUp(this)) return;
            delay = role switch {
                Role.Archer => rules.shotDelay, Role.Shield => rules.bashDelay,
                Role.King => Sweeping ? rules.sweepDelay : rules.eruptionDelay,
                _ => Unit.elite ? rules.smashDelay : rules.attackDelay
            };
            timer = delay;
            mode = Mode.Windup;
            hitAt = Unit.Position + Unit.Forward * Mathf.Clamp(distance, .67f, reach-.14f);
            if (role==Role.Archer) hitAt=Unit.Position+Unit.Forward*rules.shotRange;
            if (eruption) hitAt=target;
            hitAt.y = .109f;
            Telegraph();
            Unit.Play(Sweeping ? "Slash" : role==Role.Archer ? "Idle" : "Smash",WindupSpeed,true);
        }

        float WindupSpeed => (Sweeping ? .267f : .865f)/delay;
    }
}
