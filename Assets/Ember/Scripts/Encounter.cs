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
        public Journey Quest { get; private set; }
        public Raider[] Foes => Quest.InVillage ? Array.Empty<Raider>() : Quest.InVault ? Quest.guards : enemies;
        Field Camp => Quest.InVault ? Quest.vault : field;
        public bool CloseToFire => !Quest.InVillage && Vector3.Distance(player.Position,Camp.fire.position) < 2.85f;
        public bool Paused { get; private set; }
        public float Now { get; private set; }
        public bool Safe => protection > 0 || Blade.Invulnerable;
        public int Living => Foes.Count(e => e.Unit.Alive);
        public Pack Bag { get; private set; }
        public bool Browsing { get; private set; }
        public bool AtBoard { get; private set; }
        internal bool AtCommission { get; private set; }
        internal int Heat { get; private set; }
        internal bool WrongHeat { get; private set; }
        internal long Coins => Trades.Income+Quest.Mission.Earned-Trades.marketCost+(Quest.Bridge.Open ? BrokenBridge.Reward : 0);
        internal bool AtBridge => bridgeTrades!=null;
        TradeBook.Trade[] bridgeTrades;
        int bridgeTradeIndex;
        internal TradeBook.Trade BridgeTrade => bridgeTrades[bridgeTradeIndex];
        internal BrokenBridge.Plan BridgePlan { get; private set; }
        internal int BridgeChoice { get; private set; }
        internal bool WrongBridgeChoice { get; private set; }
        public int Selected { get; private set; }
        public TrialRecord Record { get; internal set; } = new();
        internal AdventureSave Save { get; private set; }
        bool pendingSave;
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
            Quest = Instantiate(Resources.Load<GameObject>("ColdEmber")).GetComponent<Journey>();
            field.Bake();
            Quest.vault.Bake();
            foreach (var e in enemies) e.Bind(rules);
            foreach (var e in Quest.guards) e.Bind(rules);
            Elite = enemies.Single(e => e.Unit.elite).Unit;
            Quest.Bind(this);
            BuildTrainingPost();
            cameraRig.Bind(this);
            player.Bind(rules.health);
            motor = player.GetComponent<CharacterController>();
            Blade = new BladeState(rules);
            Bag = new Pack(this);
            checking = Environment.GetCommandLineArgs().Contains("-emberCheck");
            string folder=Application.isEditor ? "Logs/EditorSave" : Application.persistentDataPath;
            Save=new AdventureSave(this,checking ? PlayCheck.SaveFolder() : folder);
            Save.Load();
            if (!Save.Loaded) Bag.StockCamp();
            Quest.UpdateSupplyCamp(Trades.Page((int)TradeBook.Trade.Architect-1));
            pendingSave=false;
            Arrive(Quest.InVillage ? Quest.villageSpawn : Camp.arrival);
            hud.Bind(this);
            if (checking)
                gameObject.AddComponent<PlayCheck>().Begin(this);
        }

        internal void Changed() => pendingSave=true;

        void LateUpdate()
        {
            if (!pendingSave) return;
            pendingSave=false;
            Save.Write();
        }

        void OnApplicationQuit()
        {
            if (!checking && Save!=null && (Quest.Progress!=Journey.Stage.Offer || Trades.Started)) Save.Write();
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
            int step = key.downArrowKey.wasPressedThisFrame || key.sKey.wasPressedThisFrame ? 1 :
                key.upArrowKey.wasPressedThisFrame || key.wKey.wasPressedThisFrame ? -1 : 0;
            if (AtTrades || AtCommission || AtBridge)
            {
                int cut=key.rightArrowKey.wasPressedThisFrame || key.dKey.wasPressedThisFrame ? 1 :
                    key.leftArrowKey.wasPressedThisFrame || key.aKey.wasPressedThisFrame ? -1 : 0;
                if (AtBridge) BridgeInput(step,cut,key.enterKey.wasPressedThisFrame,key.escapeKey.wasPressedThisFrame);
                else if (AtCommission) CommissionInput(cut,key.enterKey.wasPressedThisFrame,
                    key.rKey.wasPressedThisFrame,key.escapeKey.wasPressedThisFrame);
                else TradeInput(step,cut,key.xKey.wasPressedThisFrame,key.enterKey.wasPressedThisFrame,
                    key.vKey.wasPressedThisFrame || key.escapeKey.wasPressedThisFrame,
                    key.cKey.wasPressedThisFrame,key.rKey.wasPressedThisFrame,key.tKey.wasPressedThisFrame);
                return;
            }
            if (key.vKey.wasPressedThisFrame && !Paused && !Browsing && !AtBoard && player.Alive)
            {
                OpenTrades();
                return;
            }
            if (AtBoard)
            {
                BoardInput(step,key.enterKey.wasPressedThisFrame,key.escapeKey.wasPressedThisFrame);
                return;
            }
            if (!Paused && player.Alive && (key.bKey.wasPressedThisFrame || Browsing && key.escapeKey.wasPressedThisFrame))
            {
                TogglePack();
                return;
            }
            if (Browsing)
            {
                Selected = (Selected+step+Bag.Items.Length)%Bag.Items.Length;
                if (key.enterKey.wasPressedThisFrame) Bag.Equip(Bag.Items[Selected]);
                return;
            }
            if (key.escapeKey.wasPressedThisFrame)
            {
                TogglePause();
            }
            if (Paused)
            {
                if (key.qKey.wasPressedThisFrame) Application.Quit();
                return;
            }
            if (!Application.isFocused && !Application.isBatchMode) return;
            if (key.fKey.wasPressedThisFrame) Interact();
            if (AtBoard || AtTrades || AtCommission || AtBridge) return;
            int skill = mouse.rightButton.wasPressedThisFrame ? 1 : key.cKey.wasPressedThisFrame ? 2 : 0;
            float turn = (key.eKey.isPressed ? 1 : 0) - (key.qKey.isPressed ? 1 : 0);
            cameraRig.Orbit(mouse.middleButton.isPressed ? mouse.delta.ReadValue().x*.23f : turn*108*Time.deltaTime,
                Mathf.Clamp(mouse.scroll.ReadValue().y,-1,1)*1.18f);
            Vector3 dir = new Vector3((key.dKey.isPressed ? 1 : 0) - (key.aKey.isPressed ? 1 : 0),0,
                (key.wKey.isPressed ? 1 : 0) - (key.sKey.isPressed ? 1 : 0));
            Step(cameraRig.Yaw * dir.normalized,cameraRig.Aim(mouse.position.ReadValue()),key.leftShiftKey.isPressed,
                mouse.leftButton.wasPressedThisFrame,key.spaceKey.wasPressedThisFrame,key.rKey.wasPressedThisFrame,Time.deltaTime,skill);
        }

        internal void TogglePause()
        {
            Paused=!Paused;
            Time.timeScale=Paused ? 0 : 1;
            if (Paused && (Quest.Progress!=Journey.Stage.Offer || Trades.Started)) Changed();
        }

        public void Interact()
        {
            if (!player.Alive || Paused || Browsing || AtBoard || AtTrades || AtCommission || AtBridge) return;
            if (Bag.Nearby!=null)
            {
                Bag.Collect();
                return;
            }
            var spot=Quest.Nearby(player.Position);
            if (!spot) return;
            if (Blade.Action!=BladeState.Phase.Free) hud.Notice("动作结束后可交互");
            else
            {
                var stage=Quest.Progress;
                var area=Quest.Region;
                Quest.Interact(this,spot);
                if (stage!=Quest.Progress || area!=Quest.Region) Changed();
            }
        }

        internal void OpenBridge()
        {
            var plans=BrokenBridge.Plans(Trades);
            if (plans.Length==0)
            {
                hud.Notice("先在村内按 V 学成一门职业，再回来选择修桥方案",5);
                return;
            }
            bridgeTrades=plans;
            bridgeTradeIndex=Array.IndexOf(plans,Trades.active);
            BridgePlan=BrokenBridge.For(BridgeTrade);
            BridgeChoice=0;
            WrongBridgeChoice=false;
            Time.timeScale=0;
        }

        internal void BridgeInput(int step=0,int choice=0,bool confirm=false,bool cancel=false)
        {
            if (!AtBridge) return;
            if (!cancel)
            {
                if (step!=0)
                {
                    bridgeTradeIndex=(bridgeTradeIndex+step+bridgeTrades.Length)%bridgeTrades.Length;
                    BridgePlan=BrokenBridge.For(BridgeTrade);
                    BridgeChoice=0;
                }
                BridgeChoice=(BridgeChoice+choice+BridgePlan.Options.Length)%BridgePlan.Options.Length;
                if (step!=0 || choice!=0) WrongBridgeChoice=false;
                if (!confirm) return;
                WrongBridgeChoice=BridgeChoice!=BridgePlan.Correct;
                if (WrongBridgeChoice) return;
                Quest.Bridge.Restore(BridgeTrade);
                Changed();
                hud.Notice($"{BridgePlan.Result}   /   近路开放   ·   铜币 +{BrokenBridge.Reward}",5);
            }
            bridgeTrades=null;
            Time.timeScale=1;
        }

        internal void OpenCommission()
        {
            AtCommission=true;
            Heat=1;
            WrongHeat=false;
            Time.timeScale=0;
        }

        internal void CloseCommission()
        {
            AtCommission=false;
            Time.timeScale=1;
        }

        internal void CommissionInput(int adjust=0,bool confirm=false,bool rest=false,bool cancel=false)
        {
            if (!AtCommission) return;
            if (cancel) { CloseCommission(); return; }
            var mission=Quest.Mission;
            if (rest)
            {
                Quest.RestUntilReturn();
                return;
            }
            if (Quest.CanInspect && mission.inspection<3)
            {
                if (adjust!=0)
                {
                    Heat=1+(Heat-1+adjust+3)%3;
                    WrongHeat=false;
                }
                if (!confirm) return;
                WrongHeat=Heat!=mission.Heat;
                if (WrongHeat) return;
                mission.inspection++;
                Changed();
            }
            else if (confirm) Quest.Commission();
        }

        internal void OpenBoard()
        {
            Selected=Quest.Guild.Suggested;
            AtBoard=true;
            Time.timeScale=0;
        }

        internal void BoardInput(int step,bool confirm,bool cancel)
        {
            if (!AtBoard) return;
            var guild=Quest.Guild;
            Selected=(Selected+step+guild.Jobs.Length)%guild.Jobs.Length;
            if (!cancel)
            {
                var job=guild.Jobs[Selected];
                if (!confirm || !guild.CanSelect(job)) return;
                if (guild.Active!=job || job.Ready)
                {
                    hud.Notice(guild.Confirm(job),4);
                    if (job.Delivered) Bag.Recalculate();
                    Changed();
                }
            }
            AtBoard=false;
            Time.timeScale=1;
        }

        public void TogglePack()
        {
            if (AtCommission || AtBridge) return;
            if (!Browsing && Blade.Action!=BladeState.Phase.Free)
            {
                hud.Notice("动作结束后可打开背包");
                return;
            }
            if (!Browsing) Selected=Quest.Progress==Journey.Stage.Forged && !Bag.WearingEmber ? Pack.EmberIndex : Bag.Weapon;
            Browsing=!Browsing;
            Time.timeScale=Browsing ? 0 : 1;
            if (!Browsing && Quest.Progress==Journey.Stage.Forged) hud.Notice(Quest.Objective(Elite.Alive,Bag));
        }

        public void Step(Vector3 motion, Vector3 aim, bool sprint, bool strike, bool dodge, bool reset, float dt, int skill=0)
        {
            if (Paused || Browsing || AtBoard || AtTrades || AtCommission || AtBridge) return;
            Now += dt;
            Record.Tick(Quest,dt);
            Quest.TickClock(dt);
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
                foreach (var enemy in Foes) enemy.ResetEnemy();
                Changed();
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
                        if (Quest.InVillage && Trades.Drill(true))
                        {
                            Changed();
                            hud.Notice("演练完成   /   回公会使者旁按 V 交付");
                        }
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
            foreach (var enemy in Foes) enemy.Tick(this,dt);
        }

        Vector3 Assist(Vector3 desired)
        {
            float best = rules.assistDegrees;
            var direction = desired;
            foreach (var e in Foes)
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

        public void TakeHit(int amount,Raider attacker)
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
            if (!player.Alive)
            {
                down = 1.6f;
                if (Quest.Progress!=Journey.Stage.Complete)
                {
                    Record.defeats++;
                    Record.lastDefeat=attacker.role switch {
                        Raider.Role.King => attacker.Sweeping ? "灰烬王横扫" : "灰烬王地火",
                        Raider.Role.Shield => "盾击", Raider.Role.Archer => "射手瞄准",
                        _ => attacker.Unit.elite ? "卫士重砸" : "斥候近战"
                    };
                    Changed();
                }
            }
        }

        internal void LeaveArea()
        {
            foreach (var enemy in Foes) if (enemy.Unit.Alive) enemy.ResetEnemy();
            windupGap = 0;
        }

        internal void Arrive(Transform spawn)
        {
            motor.enabled = false;
            player.ResetBody();
            player.transform.position = spawn.position;
            motor.enabled = true;
            Blade = new BladeState(rules);
            guardUntil = 0;
            protection = 1.4f;
            recoil = Vector3.zero;
            cameraRig.Snap(Quest.InVault);
        }

        void Revive()
        {
            LeaveArea();
            Arrive(Camp.arrival);
            hud.Notice("重返篝火   /   清怪进度保留");
        }

        void OnDestroy() => Time.timeScale = 1;
    }
}
