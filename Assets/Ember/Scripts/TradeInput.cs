using UnityEngine;
using Stage = Ember.TradeBook.Stage;

namespace Ember
{
    public sealed partial class Encounter
    {
        internal TradeBook Trades { get; set; } = new() { gathering=TradeBook.NewGatheringCareers() };
        internal bool AtTrades { get; private set; }
        internal Transform Post { get; private set; }
        internal int CutLength { get; private set; }
        internal string TradeMessage { get; private set; }
        internal bool AtMarket { get; private set; }
        internal bool Buying { get; private set; }
        internal bool ViewingContract { get; private set; }
        internal bool CanOfferContract => Page.stage==Stage.Qualified && Page.paid>=CareerContract.UnlockOrders &&
            Quest.Progress==Journey.Stage.Complete;
        internal TradeBook.Career Page => Trades.Page(Selected);
        internal bool AtMerchant => Quest.InVillage && Quest.Nearby(player.Position)==Quest.merchant;
        internal bool BesideMentor => Quest.InVillage &&
            Quest.Nearby(player.Position)==(Page.Merchant && Page.stage!=Stage.Delivery ? Quest.merchant :
                Page.Smith ? Quest.smith : Quest.envoy);
        internal bool BesideWork => Page.Gathers &&
            Quest.WorksiteIndex(Quest.Nearby(player.Position))==Gathering.Index(Page.trade);
        TradeBook.Career lastViewedCareer;

        internal TradeBook.Career GuideCareer
        {
            get
            {
                bool Pending(TradeBook.Career career) => career!=null && career.stage!=Stage.New && career.stage!=Stage.Qualified;
                if (Pending(lastViewedCareer)) return lastViewedCareer;
                if (Trades.active!=TradeBook.Trade.None)
                {
                    var active=Trades.Page((int)Trades.active-1);
                    if (Pending(active)) return active;
                }
                for (int i=0;i<TradeBook.Count;i++)
                {
                    var career=Trades.Page(i);
                    if (Pending(career)) return career;
                }
                return null;
            }
        }

        void BuildTrainingPost()
        {
            Post=new GameObject("Practice yard").transform;
            Post.SetParent(Quest.villageSpawn.parent,false);
            Post.position=Quest.villageSpawn.position+new Vector3(-3.15f,0,.05f);
            Post.rotation=Quaternion.Euler(0,134,0);
            Instantiate(Resources.Load<GameObject>("TrainingPost"),Post,false);
            var body=Post.gameObject.AddComponent<CapsuleCollider>();
            body.center=Vector3.up*.94f;
            body.height=1.88f;
            body.radius=.43f;
        }

        void PracticeHit()
        {
            var target=Vector3.ProjectOnPlane(Post.position-player.Position,Vector3.up);
            bool aimed=Bag.Weapon==0 ? Vector3.Angle(player.Forward,target)<=rules.halfAngle[Blade.Cut] :
                Vector3.Dot(player.Forward,target)>0 && Mathf.Abs(Vector3.Dot(player.transform.right,target))<=.57f;
            if (!aimed || target.magnitude>Reach || !Field.Clear(player.Position,Post.position) || !Trades.Drill(false))
                return;
            Changed();
            cameraRig.Impact(.075f);
            var job=Trades.adventurer;
            hud.Notice(job.steps==job.Goal ? "木靶命中   /   按空格闪避" : $"命中木靶    {job.steps} / {job.Goal}",2);
        }

        internal void OpenTrades()
        {
            if (Paused || Browsing || AtBoard || AtTrades || AtCommission || AtBridge || !player.Alive) return;
            if (Blade.Action!=BladeState.Phase.Free)
            {
                hud.Notice("动作结束后可查看职业");
                return;
            }
            var spot=Quest.Nearby(player.Position);
            int site=Quest.WorksiteIndex(spot);
            Selected=site>=0 ? site+3 : spot==Quest.merchant ? 2 : spot==Quest.smith ? 1 : spot==Quest.envoy ?
                (Trades.merchant.stage==Stage.Delivery ? 2 : Gathering.IsFieldTrade(Trades.active) ? (int)Trades.active-1 : 0) :
                GuideCareer is { } pending ? (int)pending.trade-1 : Mathf.Max(0,(int)Trades.active-1);
            TradeMessage="";
            AtMarket=false;
            ViewingContract=false;
            CutLength=1;
            AtTrades=true;
            Time.timeScale=0;
        }

        internal void TradeInput(int step=0,int cut=0,bool equip=false,bool confirm=false,bool close=false,
            bool market=false,bool cancelOrder=false,bool contract=false)
        {
            if (!AtTrades) return;
            if (!close && step==0 && cut==0 && !equip && !confirm && !market && !cancelOrder && !contract) return;
            hud.RefreshTrades();
            if (close)
            {
                lastViewedCareer=Page;
                AtTrades=false;
                Time.timeScale=1;
                return;
            }
            if (step!=0)
            {
                Selected=(Selected+step+TradeBook.Count)%TradeBook.Count;
                AtMarket=false;
                ViewingContract=false;
                TradeMessage="";
                CutLength=1;
                return;
            }
            var job=Page;
            if (market && job.Merchant && AtMerchant)
            {
                AtMarket=!AtMarket;
                ViewingContract=false;
                Buying=true;
                TradeMessage="";
                return;
            }
            if (AtMarket)
            {
                if (cut!=0)
                {
                    Buying=cut<0;
                    TradeMessage="";
                }
                else if (confirm && AtMerchant)
                {
                    TradeMessage=Trades.Exchange(Buying,Coins);
                    Changed();
                }
                return;
            }
            if (equip)
            {
                if (!job.Learned) TradeMessage="完成入门练习并回报导师后解锁";
                else if (Trades.Equip(job))
                {
                    Changed();
                    TradeMessage="当前专精   /   "+Trades.Focus;
                }
                else TradeMessage="已启用此专精";
                return;
            }
            if (contract && CanOfferContract)
            {
                ViewingContract=!ViewingContract;
                CutLength=1;
                TradeMessage="";
                return;
            }
            if (ViewingContract && cut!=0)
            {
                CutLength=1+(CutLength-1+cut+3)%3;
                TradeMessage="";
                return;
            }
            if (job.Gathers && job.Practicing)
            {
                if (!BesideWork) return;
                long ready=job.Farms ? Trades.cropReadyMs : job.Trains ? Trades.haulReadyMs : 0;
                if (cancelOrder && ready>Quest.Mission.elapsedMs)
                {
                    Quest.RestUntil(ready);
                    TradeMessage=job.Farms ? "休息结束，谷物已经成熟" : "休息结束，驮队已经归来";
                    Changed();
                    return;
                }
                if (cut!=0)
                {
                    CutLength=1+(CutLength-1+cut+3)%3;
                    TradeMessage="";
                }
                if (!confirm) return;
                TradeMessage=Trades.WorkAtSite(job,CutLength,Quest.Mission.elapsedMs);
                if (job.trade==TradeBook.Trade.Architect) Quest.UpdateSupplyCamp(job);
                Changed();
                return;
            }
            if (!BesideMentor) return;
            if (cancelOrder && job.Merchant && job.stage==Stage.Working)
            {
                Trades.CancelMerchantOrder();
                TradeMessage="订单已撤回，来料退还商队";
                CutLength=1;
                Changed();
                return;
            }
            if (job.Practicing)
            {
                if (!job.Smith && !job.Merchant) return;
                if (cut!=0)
                {
                    if (!job.Merchant || job.steps==0)
                    {
                        CutLength=1+(CutLength-1+cut+3)%3;
                        TradeMessage="";
                    }
                    return;
                }
            }
            if (!confirm) return;
            bool delivery=job.stage==Stage.Delivery && (job.Smith || job.Merchant || job.Gathers);
            var gear=delivery ? Bag.FirstOrderGear(job) : null;
            TradeMessage=Trades.Visit(job,CutLength,Quest.Rebuilt,ViewingContract && CanOfferContract);
            if (ViewingContract && job.stage==Stage.Qualified) return;
            if (gear is {Owned:false})
            {
                Bag.Grant(gear);
                TradeMessage+="   /   获得 "+gear.Name+"，B 装备";
            }
            var mission=Quest.Mission;
            if (delivery && mission.Away && !mission.supported)
            {
                mission.supported=true;
                Quest.CheckArrival();
                TradeMessage+=$"   /   已支援，归队加奖 {Expedition.Bonus} 铜币";
            }
            Changed();
            ViewingContract=false;
            CutLength=1;
            if (job.Practicing && !job.Smith && !job.Merchant)
            {
                lastViewedCareer=job;
                AtTrades=false;
                Time.timeScale=1;
                hud.Notice(TradeMessage,4);
            }
        }
    }
}
