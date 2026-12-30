using UnityEngine;

namespace Ember
{
    public sealed class Journey : MonoBehaviour
    {
        public enum Area { Village, Woods, Vault }
        public enum Stage { Offer, Smith, Ready, Seeking, Carrying, Returned, Repaired, Forged, Complete }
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
        public Guild Guild { get; private set; }

        internal void Bind(Encounter game)
        {
            Guild=new Guild(game);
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

        internal void Restore(Area area,Stage stage)
        {
            Region=area;
            Progress=stage;
            Workshop.SetActive(Rebuilt);
        }

        public bool ClaimEmber()
        {
            if (!InVault || Progress!=Stage.Seeking || king.Unit.Alive) return false;
            Progress=Stage.Carrying;
            return true;
        }

        public string Objective(bool sentinelAlive,Pack bag)
        {
            if (Progress==Stage.Complete) return Guild.Objective(this,sentinelAlive);
            if (Progress==Stage.Forged)
            {
                if (!bag.WearingEmber) return "打开背包 B，装备焰心石";
                if (InVillage) return "前往哨所，试用焰心石";
                return "篝火旁 R 刷新，命中敌人";
            }
            if (!InVillage && (Progress==Stage.Repaired || Progress==Stage.Returned))
                return InVault ? "从南门退回哨所，再回村" : "从篝火南门回村找铁匠";
            if (InVillage)
                return Progress switch {
                    Stage.Offer => "找公会使者接取委托",
                    Stage.Smith => "向铁匠打听熄火的原因",
                    Stage.Returned => "交给铁匠一枚火种，修复冷炉",
                    Stage.Repaired => "请铁匠锻造焰心石",
                    _ => "从村口出发，前往林间哨所"
                };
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
            if (InVillage) return Near(envoy) ? envoy : Near(smith) ? smith : Near(departure) ? departure : null;
            if (InVault) return Near(retreat) ? retreat : Near(homeGate) ? homeGate : null;
            return Near(campExit) ? campExit : Near(vaultGate) ? vaultGate : null;
        }

        public string Prompt(Transform spot, bool sentinelAlive)
        {
            if (spot==envoy) return Progress==Stage.Offer ? "接取委托「冷炉余光」" :
                Progress==Stage.Complete ? "查看公会悬赏" : "与公会使者交谈";
            if (spot==smith) return Progress switch {
                Stage.Returned => "修复铁匠铺   ·   消耗火种 × 1",
                Stage.Repaired => "锻造焰心石   ·   攻击 +"+Pack.EmberPower,
                _ => "与铁匠交谈"
            };
            if (spot==departure) return Progress==Stage.Offer || Progress==Stage.Smith ? "查看出发条件" : "前往林间哨所";
            if (spot==vaultGate) return sentinelAlive ? "查看封印" : "进入沉炉地牢";
            if (spot==retreat) return "退回林间哨所";
            if (spot==homeGate && king.Unit.Alive) return "查看封印";
            return HasEmber ? "携火种回村" : "返回栖火村";
        }

        public void Interact(Encounter game, Transform spot)
        {
            var hud=game.hud;
            if (spot==envoy)
            {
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
                        hud.Notice("锻造完成   /   按 B 打开背包，Enter 装备焰心石",5);
                        break;
                    case Stage.Forged:
                        hud.Notice(Objective(game.Elite.Alive,game.Bag));
                        break;
                    case Stage.Complete:
                        hud.Notice("铁匠   炉火不熄，随时欢迎你回来。");
                        break;
                    default:
                        if (Progress==Stage.Smith) Progress=Stage.Ready;
                        hud.Notice("铁匠   灰烬王夺走了火种。地牢就在哨所祭坛后。",5);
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
                hud.Notice("林间哨所   /   北上穿过双柱石门");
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

        internal void TryFinish(Encounter game)
        {
            if (Progress!=Stage.Forged || !game.Bag.WearingEmber) return;
            Progress=Stage.Complete;
            game.Bag.Recalculate();
            game.hud.Notice($"升至 2 级，生命 +{game.rules.levelHealth}   /   公会悬赏已开放",5);
            game.Changed();
        }
    }
}
