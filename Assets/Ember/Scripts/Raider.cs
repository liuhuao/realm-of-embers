using UnityEngine;
using UnityEngine.AI;

namespace Ember
{
    [RequireComponent(typeof(Fighter))]
    public sealed class Raider : MonoBehaviour
    {
        public Transform warning;
        public Fighter Unit { get; private set; }
        public bool Winding => mode == Mode.Windup;
        public bool Engaged => mode == Mode.Chase || mode == Mode.Windup || mode == Mode.Recover;
        public Vector3 Mark => warning.position;
        public float Radius => Unit.elite ? 1.78f : 1.06f;
        enum Mode { Guard, Chase, Windup, Recover, Return, Down }
        Mode mode;
        NavMeshAgent agent;
        BattleRules rules;
        float timer, delay, nextPath;
        Vector3 hitAt;

        public void Bind(BattleRules tuning)
        {
            rules = tuning;
            Unit = GetComponent<Fighter>();
            Unit.Bind(Unit.elite ? tuning.eliteHP : tuning.soldierHP);
            agent = gameObject.AddComponent<NavMeshAgent>();
            agent.updateRotation = false;
            agent.acceleration = 22;
            agent.radius = Unit.elite ? .68f : .39f;
            agent.speed = Unit.elite ? rules.approach : rules.pursuit;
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

        public void Wound(int amount)
        {
            Unit.Hurt(amount);
            if (!Unit.Alive)
            {
                agent.enabled = false;
                warning.gameObject.SetActive(false);
                mode = Mode.Down;
                timer = 1.25f;
            }
            else if (!Engaged || (!Unit.elite && !Winding))
            {
                mode = Mode.Recover;
                agent.isStopped = true;
                Unit.Play("Stagger",1.25f,true);
                timer = .22f;
            }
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
                Unit.body.speed = Winding ? .865f/delay : 1;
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
                Unit.trail.emitting = timer < .174f;
                warning.localScale = Vector3.one * (Radius * (1f + .035f * Mathf.Sin(timer*24f)));
                if (timer > 0) return;
                warning.gameObject.SetActive(false);
                Vector3 diff = target-hitAt;
                diff.y = 0;
                if (diff.magnitude <= Radius + .17f && Field.Clear(Unit.Position, target))
                    game.TakeHit(Unit.elite ? rules.eliteDamage : rules.soldierDamage);
                if (!Unit.Alive) return;
                mode = Mode.Recover;
                timer = Unit.elite ? .98f : .82f;
                return;
            }
            if (mode == Mode.Recover)
            {
                Unit.trail.emitting = false;
                if (timer > 0)
                {
                    if (timer < .56f && Unit.Motion == "Smash") Unit.Play("Idle");
                    return;
                }
                mode = Mode.Chase;
                nextPath = 0;
            }
            float reach = Unit.elite ? 2.5f : 1.63f;
            if (distance > reach || !Field.Clear(Unit.Position, target))
            {
                Go(target);
                return;
            }
            agent.isStopped = true;
            Unit.Face(delta);
            Unit.Play("Idle");
            if (!game.CanWindUp(this)) return;
            delay = Unit.elite ? rules.smashDelay : rules.attackDelay;
            timer = delay;
            mode = Mode.Windup;
            hitAt = Unit.Position + Unit.Forward * Mathf.Clamp(distance, .67f, reach-.14f);
            hitAt.y = .109f;
            warning.position = hitAt;
            warning.localScale = Vector3.one * Radius;
            warning.gameObject.SetActive(true);
            Unit.Play("Smash", .865f / delay, true);
        }
    }
}
