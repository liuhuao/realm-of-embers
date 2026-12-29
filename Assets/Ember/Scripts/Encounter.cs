using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ember
{
    public sealed partial class Encounter : MonoBehaviour
    {
        public BattleRules rules;
        public Fighter player;
        public Raider[] enemies;
        public Field field;
        public Lookout cameraRig;
        public Hud hud;
        public Fighter Elite { get; private set; }
        public BladeState Blade { get; private set; }
        public bool CloseToFire => Vector3.Distance(player.Position,field.fire.position) < 2.85f;
        public bool Paused { get; private set; }
        public float Now { get; private set; }
        public bool Safe => protection > 0 || Blade.Invulnerable;
        public int Living => enemies.Count(e => e.Unit.Alive);
        public Pack Bag { get; private set; }
        public bool Browsing { get; private set; }
        public int Selected { get; private set; }
        CharacterController motor;
        float protection, windupGap, down, dodgeStep;
        bool checking;
        Vector3 evade, recoil;
        readonly string[] strikes = { "Slash","Return","Cleave" };
        static readonly float[] clipSeconds = { .6f,.6f,.8f };

        void Start()
        {
            Application.targetFrameRate = 90;
            Application.runInBackground = true;
            field.Bake();
            foreach (var e in enemies) e.Bind(rules);
            Elite = enemies.Single(e => e.Unit.elite).Unit;
            player.Bind(rules.health);
            motor = player.GetComponent<CharacterController>();
            Blade = new BladeState(rules);
            cameraRig.Snap();
            Bag = new Pack(this);
            hud.Bind(this);
            checking = Environment.GetCommandLineArgs().Contains("-emberCheck");
            if (checking)
                gameObject.AddComponent<PlayCheck>().Begin(this);
        }

        public bool CanWindUp(Raider e)
        {
            if (windupGap > 0 && !e.Unit.elite) return false;
            windupGap = .43f;
            return true;
        }

        void Update()
        {
            if (checking) return;
            var key = Keyboard.current;
            var mouse = Mouse.current;
            if (key == null || mouse == null) return;
            if (!Paused && player.Alive && (key.bKey.wasPressedThisFrame || Browsing && key.escapeKey.wasPressedThisFrame))
            {
                TogglePack();
                return;
            }
            if (Browsing)
            {
                int step = key.downArrowKey.wasPressedThisFrame || key.sKey.wasPressedThisFrame ? 1 :
                    key.upArrowKey.wasPressedThisFrame || key.wKey.wasPressedThisFrame ? -1 : 0;
                Selected = (Selected+step+Bag.Items.Length)%Bag.Items.Length;
                if (key.enterKey.wasPressedThisFrame) Bag.Equip(Bag.Items[Selected]);
                return;
            }
            if (key.escapeKey.wasPressedThisFrame)
            {
                Paused = !Paused;
                Time.timeScale = Paused ? 0 : 1;
            }
            if (Paused)
            {
                if (key.qKey.wasPressedThisFrame) Application.Quit();
                return;
            }
            if (!Application.isFocused && !Application.isBatchMode) return;
            if (player.Alive && key.fKey.wasPressedThisFrame) Bag.Collect();
            int skill = mouse.rightButton.wasPressedThisFrame ? 1 : key.cKey.wasPressedThisFrame ? 2 : 0;
            float turn = (key.eKey.isPressed ? 1 : 0) - (key.qKey.isPressed ? 1 : 0);
            cameraRig.Orbit(mouse.middleButton.isPressed ? mouse.delta.ReadValue().x*.23f : turn*108*Time.deltaTime,
                Mathf.Clamp(mouse.scroll.ReadValue().y,-1,1)*1.18f);
            Vector3 dir = new Vector3((key.dKey.isPressed ? 1 : 0) - (key.aKey.isPressed ? 1 : 0),0,
                (key.wKey.isPressed ? 1 : 0) - (key.sKey.isPressed ? 1 : 0));
            Step(cameraRig.Yaw * dir.normalized,cameraRig.Aim(mouse.position.ReadValue()),key.leftShiftKey.isPressed,
                mouse.leftButton.wasPressedThisFrame,key.spaceKey.wasPressedThisFrame,key.rKey.wasPressedThisFrame,Time.deltaTime,skill);
        }

        public void TogglePack()
        {
            if (!Browsing && Blade.Action!=BladeState.Phase.Free)
            {
                hud.Notice("动作结束后可打开背包");
                return;
            }
            if (!Browsing) Selected=Bag.Weapon;
            Browsing=!Browsing;
            Time.timeScale=Browsing ? 0 : 1;
        }

        public void Step(Vector3 motion, Vector3 aim, bool sprint, bool strike, bool dodge, bool reset, float dt, int skill=0)
        {
            if (Paused || Browsing) return;
            Now += dt;
            if (skill!=0 && (Remaining(skill)>0 || Blade.Action!=BladeState.Phase.Free)) skill=0;
            windupGap -= dt;
            protection -= dt;
            if (!player.Alive)
            {
                down -= dt;
                if (down <= 0) Revive();
                return;
            }
            if (reset && CloseToFire)
            {
                foreach (var enemy in enemies) enemy.ResetEnemy();
                windupGap = 0;
                hud.Notice("余烬重燃   /   敌人已刷新");
            }
            Blade.Tick(dt,strike,dodge,Bag.Weapon,skill);
            var travel = motion * ((sprint ? rules.sprint : rules.walk)+Bag.Speed) * dt;
            switch (Blade.Action)
            {
                case BladeState.Phase.Dodge:
                    if (Blade.Started)
                    {
                        evade = motion.sqrMagnitude > .01f ? motion.normalized : player.Forward;
                        player.Face(evade);
                        dodgeStep = 0;
                        player.Play("Evade",.3667f/rules.dodgeTime,true);
                    }
                    float t = Mathf.Clamp01(dodgeStep + dt / rules.dodgeTime);
                    travel = evade * ((1-dodgeStep)*(1-dodgeStep)-(1-t)*(1-t)) * rules.dodgeDistance;
                    dodgeStep = t;
                    break;
                case BladeState.Phase.Strike:
                    if (Blade.Started)
                    {
                        player.Face(Assist(aim));
                        if (Bag.Weapon==1) player.Play("Idle");
                        else
                        {
                            int pose=Bag.Weapon==2 ? 2 : Blade.Cut;
                            player.Play(strikes[pose],clipSeconds[pose]/Blade.Duration,true);
                        }
                        if (Blade.Skill!=0) ready[Blade.Skill]=Now+(Blade.Skill==1 ? rules.skillDelay : rules.defenseDelay);
                    }
                    travel *= .21f;
                    if (Blade.HitNow) Swing();
                    if (Bag.Weapon==1 && Blade.Skill==2)
                        travel=-player.Forward*(rules.retreat*dt/Blade.Duration);
                    break;
                default:
                    if (motion.sqrMagnitude > .01f)
                    {
                        player.Face(motion);
                        player.Play("Run",sprint ? 1.48f : 1.06f);
                    }
                    else player.Play("Idle");
                    break;
            }
            player.Draw = Bag.Weapon!=0 && Blade.Action==BladeState.Phase.Strike ?
                Mathf.Clamp01(Mathf.Min(Blade.Progress*3,(1-Blade.Progress)*2)) : 0;
            player.trail.emitting = Bag.Weapon==0 && Blade.Action == BladeState.Phase.Strike && Blade.Progress > .215f && Blade.Progress < .733f;
            motor.Move(travel + (recoil + Vector3.down * 2)*dt);
            recoil = Vector3.MoveTowards(recoil,Vector3.zero,dt*29);
            foreach (var enemy in enemies) enemy.Tick(this,dt);
        }

        Vector3 Assist(Vector3 desired)
        {
            float best = rules.assistDegrees;
            var direction = desired;
            foreach (var e in enemies)
            {
                if (!Target(e)) continue;
                var delta = Vector3.ProjectOnPlane(e.Unit.Position - player.Position,Vector3.up);
                float angle = Vector3.Angle(desired,delta);
                if (angle >= best || delta.magnitude > Reach+.6f) continue;
                best = angle;
                direction = delta;
            }
            return direction;
        }

        public void TakeHit(int amount)
        {
            if (!player.Alive || Safe) return;
            if (Now<guardUntil && Bag.Weapon==0)
            {
                guardUntil=0;
                protection=.46f;
                Burst(player.Position,rules.spinRadius,rules.counter);
                hud.Notice("反击成功");
                return;
            }
            player.Hurt(amount);
            protection = .46f;
            recoil = -player.Forward * 2.1f;
            cameraRig.Impact(.138f);
            hud.Damage(player,amount);
            if (!player.Alive) down = 1.6f;
        }

        void Revive()
        {
            motor.enabled = false;
            player.ResetBody();
            player.transform.position = field.arrival.position;
            motor.enabled = true;
            foreach (var enemy in enemies) if (enemy.Unit.Alive) enemy.ResetEnemy();
            Blade = new BladeState(rules);
            protection = 1.4f;
            recoil = Vector3.zero;
            cameraRig.Snap();
            hud.Notice("重返篝火   /   本局清怪进度保留");
        }

        void OnDestroy() => Time.timeScale = 1;
    }
}
