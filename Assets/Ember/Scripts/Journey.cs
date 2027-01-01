using UnityEngine;

namespace Ember
{
    public sealed class Journey : MonoBehaviour
    {
        public enum Area { Village, Woods, Vault }
        public enum Stage { Offer, Smith, Ready, Seeking, AtGuild, Carrying, Returned, Repaired, Forged, Complete }
        public Transform villageSpawn, envoy, smith, departure, campExit, vaultGate, retreat, homeGate;
        public Field vault;
        public Raider[] guards;
        public Raider king;
        public Area Region { get; private set; }
        public Stage Progress { get; private set; }
        public bool HasEmber => Progress==Stage.Carrying || Progress==Stage.Returned;
        public bool Rebuilt => Progress>=Stage.Repaired;
        public int Level => Progress==Stage.Complete ? 2 : 1;
        public bool InVillage => Region==Area.Village;
        public bool InVault => Region==Area.Vault;
        public GameObject Workshop { get; private set; }
        internal Transform merchant { get; private set; }
        internal Transform[] Worksites { get; private set; }
        internal GameObject SupplyCampFrame { get; private set; }
        internal GameObject SupplyCampStores { get; private set; }
        internal Transform HunterBranch { get; private set; }
        internal int WorksiteIndex(Transform spot) => spot==HunterBranch ? 0 : System.Array.IndexOf(Worksites,spot);
        public Guild Guild { get; private set; }
        internal BrokenBridge Bridge => owner.field.bridge;
        internal bool CanRepairBridge => Progress==Stage.Complete && !Bridge.Open;
        internal Expedition Mission { get; set; } = new();
        Encounter owner;
        double fractionalMs;
        internal bool CanInspect => Progress==Stage.Forged && owner.Trades.WorkshopQualified;
        internal bool CanDispatch => Progress==Stage.Ready || Progress==Stage.Seeking;

        internal void Bind(Encounter game)
        {
            owner=game;
            Guild=new Guild(game);
            merchant=Instantiate(envoy,villageSpawn.position+new Vector3(2.7f,0,-1.7f),
                Quaternion.Euler(0,300,0),villageSpawn.parent);
            merchant.name="Merchant";
            Worksites=Gathering.PlaceSites(villageSpawn);
            var campSite=Worksites[Gathering.Index(TradeBook.Trade.Architect)];
            SupplyCampFrame=CampPart(campSite,"Waymark",new Vector3(-1.15f,0,0),.65f);
            SupplyCampStores=CampPart(campSite,"Supplies",new Vector3(1.18f,0,.48f),.73f);
            var storeWall=SupplyCampStores.AddComponent<BoxCollider>();
            storeWall.center=new Vector3(0,.47f,0);
            storeWall.size=new Vector3(.88f,.94f,.86f);
            SupplyCampStores.layer=8;
            SupplyCampFrame.SetActive(false);
            SupplyCampStores.SetActive(false);
            var camp=owner.field.arrival;
            HunterBranch=Gathering.Sites[0].Place("哨所南岔猎径",camp.parent,camp.position+new Vector3(3.85f,0,1.68f));
            var forge=transform.Find("Hearthvale/ColdForge");
            Workshop=Instantiate(Resources.Load<GameObject>("Forgework"),forge,false);
            var light=new GameObject("Furnace").AddComponent<Light>();
            light.transform.SetParent(Workshop.transform,false);
            light.transform.position=forge.TransformPoint(0,.93f,1.75f);
            light.type=LightType.Point;
            light.range=3.8f;
            light.color=new Color(1,.39f,.08f);
            light.intensity=3.5f;
            Workshop.SetActive(false);
        }

        GameObject CampPart(Transform site,string prop,Vector3 offset,float scale)
        {
            var part=Instantiate(villageSpawn.parent.Find(prop),site,false);
            part.localPosition=offset;
            part.localRotation=Quaternion.identity;
            part.localScale=Vector3.one*scale;
            return part.gameObject;
        }

        internal void UpdateSupplyCamp(TradeBook.Career builder)
        {
            bool stocked=builder.paid>0 || builder.stage==TradeBook.Stage.Delivery;
            bool framed=builder.stage==TradeBook.Stage.Working && builder.steps>0;
            SupplyCampFrame.SetActive(stocked || framed);
            SupplyCampStores.SetActive(stocked || framed && builder.operation==1);
        }

        internal void Restore(Area area,Stage stage)
        {
            Region=area;
            Progress=stage;
            Workshop.SetActive(Rebuilt);
        }

        public bool ClaimEmber()
        {
            if (!InVault || king.Unit.Alive) return false;
            Mission.kingSlain=true;
            if (Progress!=Stage.Seeking) return false;
            if (Mission.Away) Mission.state=Expedition.State.HeroFirst;
            Progress=Stage.Carrying;
            return true;
        }

        internal void TickClock(float dt)
        {
            fractionalMs+=dt*1000d;
            long elapsed=(long)fractionalMs;
            fractionalMs-=elapsed;
            Mission.elapsedMs+=elapsed;
            CheckArrival();
        }

        internal void RestUntilReturn()
        {
            if (Mission.Away) RestUntil(Mission.DueMs);
        }

        internal void RestUntil(long time)
        {
            Mission.elapsedMs=time;
            CheckArrival();
        }

        internal void CheckArrival()
        {
            if (!Mission.Away || Mission.elapsedMs<Mission.DueMs) return;
            Mission.state=Expedition.State.GuildFirst;
            Progress=Stage.AtGuild;
            owner.Changed();
            owner.hud.Notice($"远征归队   /   铜币 +{Mission.Pay}   ·   找公会使者取火种",5);
        }

        internal void Commission()
        {
            if (CanDispatch && Mission.state==Expedition.State.Idle && owner.Trades.Supplies>0)
            {
                Mission.departedMs=Mission.elapsedMs;
                Mission.state=Expedition.State.Away;
            }
            else if (Progress==Stage.AtGuild)
            {
                Progress=Stage.Returned;
                owner.CloseCommission();
                owner.hud.Notice("已领取火种   /   找铁匠修复冷炉",5);
            }
            else if (CanInspect && Mission.inspection==3)
            {
                owner.CloseCommission();
                Finish(true);
            }
            else return;
            owner.Changed();
        }

        public string Objective(bool sentinelAlive,Pack bag)
        {
            if (Progress==Stage.Complete) return Guild.Objective(this,sentinelAlive);
            if (Progress==Stage.AtGuild) return InVillage ? "找公会使者领取火种" : InVault ?
                king.Unit.Alive ? "远征已归 · 从地牢南门退回哨所" : "远征已归 · 从王座后回村" :
                "远征已归 · 从篝火南门回村";
            if (Progress==Stage.Forged)
            {
                if (InVillage && CanInspect) return "铁匠处热锻验收或出村试用";
                if (!bag.WearingEmber) return "打开背包 B，装备焰心石";
                if (InVillage) return "前往哨所，试用焰心石";
                return "篝火旁 R 刷新，命中敌人";
            }
            if (!InVillage && (Progress==Stage.Repaired || Progress==Stage.Returned))
                return InVault ? "从南门退回哨所，再回村" : "从篝火南门回村找铁匠";
            if (InVillage)
            {
                if (Mission.Away) return $"远征 · {Mission.Location}   还需 {Mission.Remaining} 分";
                return Progress switch {
                    Stage.Offer => "找公会使者接取委托",
                    Stage.Smith => "向铁匠打听熄火的原因",
                    Stage.Returned => "交给铁匠一枚火种，修复冷炉",
                    Stage.Repaired => "请铁匠锻造焰心石",
                    _ => owner.Trades.Supplies>0 ? "找使者派遣远征或北门亲征" : "北门亲征，或 V 查看补给订单"
                };
            }
            if (InVault)
                return !king.Unit.Alive ? "从王座后的符文门回村" :
                    HasEmber ? "已持有火种  ·  可再战灰烬王" : "穿过地牢，击败灰烬王";
            return HasEmber ? "从篝火南侧回村  ·  已持火种" :
                sentinelAlive ? "穿过石门，击败余烬卫士" : "从祭坛后的符文门进入地牢";
        }

        public Transform Nearby(Vector3 point)
        {
            bool Near(Transform spot) => Vector3.Distance(point,spot.position)<2.25f &&
                Field.Clear(point,spot.position);
            if (InVillage)
            {
                foreach (var site in Worksites)
                    if (Vector3.Distance(point,site.position)<1f && Field.Clear(point,site.position)) return site;
                return Near(envoy) ? envoy : Near(smith) ? smith : Near(merchant) ? merchant :
                    Near(departure) ? departure : null;
            }
            if (InVault) return Near(retreat) ? retreat : Near(homeGate) ? homeGate : null;
            if (Vector3.Distance(point,HunterBranch.position)<1f && Field.Clear(point,HunterBranch.position))
                return HunterBranch;
            return Near(campExit) ? campExit : Near(vaultGate) ? vaultGate : Bridge.Nearby(point);
        }

        public string Prompt(Transform spot, bool sentinelAlive)
        {
            if (Bridge.AtBank(spot)) return Bridge.Open ? "查看已修复的近路" : "查看断桥";
            if (spot==envoy) return Progress==Stage.Offer ? "接取委托「冷炉余光」" :
                Progress==Stage.AtGuild ? "查看归队战报" :
                CanDispatch ? Mission.Away ? "查看远征 / 休息" : "筹备公会远征" :
                Progress==Stage.Complete ? "查看公会悬赏" : "与公会使者交谈";
            if (spot==smith) return Progress switch {
                Stage.Returned => "修复铁匠铺   ·   消耗火种 × 1",
                Stage.Repaired => "锻造焰心石   ·   攻击 +"+Pack.EmberPower,
                Stage.Forged when CanInspect => "热锻检验与交货",
                _ => "与铁匠交谈"
            };
            if (spot==merchant) return "查看寄售与配送";
            if (WorksiteIndex(spot)>=0) return spot.name;
            if (spot==departure) return Progress==Stage.Offer || Progress==Stage.Smith ? "查看出发条件" : "前往林间哨所";
            if (spot==vaultGate) return sentinelAlive ? "查看封印" : "进入沉炉地牢";
            if (spot==retreat) return "退回林间哨所";
            if (spot==homeGate && king.Unit.Alive) return "查看封印";
            return HasEmber ? "携火种回村" : "返回栖火村";
        }

        public void Interact(Encounter game, Transform spot)
        {
            var hud=game.hud;
            if (Bridge.AtBank(spot))
            {
                if (CanRepairBridge) game.OpenBridge();
                else hud.Notice(Bridge.Open ? "断桥重连   /   西侧近路双向通行" : "完成「冷炉余光」后，村民就能协助修桥");
                return;
            }
            if (spot==merchant || WorksiteIndex(spot)>=0)
            {
                game.OpenTrades();
                return;
            }
            if (spot==envoy)
            {
                if (CanDispatch || Progress==Stage.AtGuild)
                {
                    game.OpenCommission();
                    return;
                }
                if (Progress==Stage.Complete)
                {
                    game.OpenBoard();
                    return;
                }
                if (Progress==Stage.Offer) Progress=Stage.Smith;
                hud.Notice(Rebuilt ? "使者   炉火又亮了。谢谢你，行者。" :
                    HasEmber ? "使者   火种回来了，村子有救了！" :
                    "使者   村里的炉火熄了。请替铁匠找回火种。",5);
                return;
            }
            if (spot==smith)
            {
                switch (Progress)
                {
                    case Stage.Returned:
                        Progress=Stage.Repaired;
                        Workshop.SetActive(true);
                        hud.Notice("铁匠铺已修复   /   再按 F 锻造焰心石",5);
                        break;
                    case Stage.Repaired:
                        game.Bag.Ember.Owned=true;
                        Progress=Stage.Forged;
                        hud.Notice(CanInspect ? "焰心石已入包   /   F 热锻验收或装备后出村试用" :
                            "锻造完成   /   按 B 打开背包，Enter 装备焰心石",5);
                        break;
                    case Stage.Forged:
                        if (CanInspect) game.OpenCommission();
                        else hud.Notice(Objective(game.Elite.Alive,game.Bag));
                        break;
                    case Stage.Complete:
                        hud.Notice("铁匠   炉火不熄，随时欢迎你回来。");
                        break;
                    default:
                        if (Progress==Stage.Smith) Progress=Stage.Ready;
                        hud.Notice(Progress==Stage.AtGuild ? "铁匠   先找公会使者取回火种。" :
                            Mission.Away ? "铁匠   远征途中可以继续交付补给订单。" :
                            "铁匠   去北门亲征，或按 V 查看能筹备远征的订单。",5);
                        break;
                }
                return;
            }
            if (spot==departure && (Progress==Stage.Offer || Progress==Stage.Smith))
            {
                hud.Notice(Progress==Stage.Offer ? "先向公会使者接取委托" : "出发前先和铁匠交谈");
                return;
            }
            if (spot==vaultGate && game.Elite.Alive || spot==homeGate && king.Unit.Alive)
            {
                hud.Notice(spot==vaultGate ? "卫士镇守着封印" : "击败灰烬王解除封印");
                return;
            }
            game.LeaveArea();
            if (spot==departure || spot==retreat)
            {
                if (Progress==Stage.Ready) Progress=Stage.Seeking;
                Region=Area.Woods;
                game.Arrive(game.field.arrival);
                hud.Notice(CanRepairBridge ? "林间哨所   /   西侧可查看断桥" : "林间哨所   /   北上穿过双柱石门");
            }
            else if (spot==vaultGate)
            {
                Region=Area.Vault;
                game.Arrive(vault.arrival);
                hud.Notice("沉炉地牢   /   正面格挡时绕到盾卫身后",4);
            }
            else
            {
                Region=Area.Village;
                game.Arrive(villageSpawn);
                if (Progress==Stage.Carrying)
                {
                    Progress=Stage.Returned;
                    hud.Notice("火种已带回   /   找铁匠修复冷炉",5);
                }
                else hud.Notice("栖火村");
            }
        }

        internal void TryFinish()
        {
            if (Progress==Stage.Forged && owner.Bag.WearingEmber) Finish(false);
        }

        void Finish(bool smith)
        {
            Mission.smithEnding=smith;
            Mission.inspection=0;
            Progress=Stage.Complete;
            owner.Bag.Recalculate();
            owner.hud.Notice($"升至 2 级，生命 +{owner.rules.levelHealth}   ·   开放断桥重连与悬赏",5);
            owner.Changed();
        }
    }
}
