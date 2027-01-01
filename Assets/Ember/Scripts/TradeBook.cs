using System;
using System.Linq;

namespace Ember
{
    [Serializable]
    internal sealed class TradeBook
    {
        public enum Trade { None, Adventurer, Smith, Merchant, Hunter, Miner, Woodcutter, Fisher, Farmer, Cook, Alchemist,
            Tailor, Jeweler, Architect, Trainer }
        public enum Stage { New, Training, Report, Qualified, Working, Delivery }

        [Serializable]
        internal sealed class Career
        {
            public Trade trade;
            public Stage stage;
            public int steps, paid, bonusCoins, operation, contracts, waivedPreparations;
            public Trade used;
            public bool toolsOrder, contract, waivedPreparation;

            public bool Smith => trade==Trade.Smith;
            public bool Merchant => trade==Trade.Merchant;
            public bool Gathers => Gathering.IsFieldTrade(trade);
            public bool Produces => trade>=Trade.Farmer;
            public bool Farms => trade==Trade.Farmer;
            public bool Trains => trade==Trade.Trainer;
            public int HaulDuration => steps==0 ? 12000 : 18000;
            public int Materials(long readyAt) => Goal-steps-(Farms && readyAt!=0 ? 1 : 0);
            internal Gathering Work => Gathering.Sites[Gathering.Index(trade)];
            public string Title => Gathers ? Work.Title : Merchant ? "商人" : Smith ? "铁匠" : "冒险者";
            public string Mentor => Merchant ? "行商" : Smith ? "铁匠" : "公会使者";
            public string Specialty => Gathers ? Work.Specialty : Merchant ? "配送" : Smith ? "巧修" : "护运";
            internal CareerContract Contract => CareerContract.For(trade);
            public bool SecondUnlocked => paid>=CareerContract.SpecialtyOrders;
            public string Lesson => Gathers ? Work.Site+"入门" : Merchant ? "寄售旧行囊" : Smith ? "旧护臂换带" : "木靶与闪避";
            public string Order => Gathers ? Work.Order : Smith ? "修缮巡卫护甲" : "南门护卫演练";
            public bool Learned => stage>=Stage.Qualified;
            public bool Practicing => stage==Stage.Training || stage==Stage.Working;
            public int Goal => stage==Stage.Training ? 1 : Merchant || Gathers ? 2 : 3;
            public int Fee => Merchant || Gathers ? 20 : Smith ? 24 : 18;
            public int Income => paid*Fee+bonusCoins+(Merchant && Learned ? 8 : 0)+
                contracts*(CareerContract.Premium-CareerContract.PreparationFee)+
                waivedPreparations*CareerContract.PreparationFee+CareerContract.AwardFor(contracts);
            public int Skill => Learned ? 10+paid*15 : 0;
            public string Rank => !Learned ? "未入行" : paid switch {
                <CareerContract.UnlockOrders => "学徒",
                <CareerContract.SpecialtyOrders => "熟手",
                <8 => "专家",
                <12 => "大师",
                <16 => "宗师",
                _ => "传奇"
            };
            int Length(int index) => stage==Stage.Training ? 2 : 1+(paid+index+1)%3;
            public int Cut => Length(steps);
            public int Quote => stage==Stage.Training ? 2 : 1+paid%3;
            public int Remaining
            {
                get
                {
                    int n=0;
                    for (int i=steps;i<Goal;i++) n+=Length(i);
                    return n;
                }
            }

            public string Progress => stage switch {
                Stage.New => "可拜师",
                Stage.Training => "入门练习",
                Stage.Report => "回报导师",
                Stage.Qualified => "可接订单",
                Stage.Working => "订单进行中",
                Stage.Delivery => "等待交付",
                _ => throw new InvalidOperationException()
            };

            int OrdinaryExtra(Trade active,bool savedMaterial) => savedMaterial ? 6 :
                active==Trade.Adventurer || Gathers && active==trade ||
                (Smith || Merchant) && active==Trade.Merchant ? 4 : 0;

            public int Extra(Trade active) => contract ? 0 : OrdinaryExtra(active,used==Trade.Smith);
            public int OrdinaryQuote(Trade active) => Fee+OrdinaryExtra(active,(Smith || Merchant) && active==Trade.Smith);

            public int ContractPay(bool waive) => Fee+CareerContract.Premium-(waive ? 0 : CareerContract.PreparationFee)+
                CareerContract.AwardFor(contracts+1)-CareerContract.AwardFor(contracts);

            public int OrderPay(Trade active) => contract ? ContractPay(waivedPreparation) : Fee+Extra(active);

            public string Benefit(Trade active) => contract ?
                (waivedPreparation ? Contract.Specialty+"免备料费 8 铜" : "备料费 8 铜已计入结算") :
                used==Trade.Smith ? "巧修节料   /   余料折价 +6 铜币" :
                active==Trade.Adventurer ? "护运奖励   /   +4 铜币" :
                Gathers && active==trade ? Specialty+"奖励   /   +4 铜币" :
                (Smith || Merchant) && active==Trade.Merchant ? "拼车配送   /   运费减免 4 铜币" : "本单无额外加成";

            internal bool Valid(Trade expected)
            {
                if (trade!=expected || stage<Stage.New || stage>Stage.Delivery || paid<0 || paid>int.MaxValue/60 ||
                    contracts<0 || contracts>Math.Max(0,paid-CareerContract.UnlockOrders) ||
                    waivedPreparations<0 || waivedPreparations>Math.Min(contracts,Math.Max(0,paid-CareerContract.SpecialtyOrders)) ||
                    bonusCoins<0 || bonusCoins>(paid-contracts)*(Smith || Merchant ? 6 : 4) ||
                    (Smith || Merchant ? bonusCoins%2!=0 || bonusCoins==2 : bonusCoins%4!=0) ||
                    !Learned && paid!=0 || steps<0) return false;
                if (used!=Trade.None && !((Smith || Merchant) && stage==Stage.Delivery && used==Trade.Smith)) return false;
                if (contract && (paid<CareerContract.UnlockOrders || used!=Trade.None || stage<Stage.Working) ||
                    waivedPreparation && (!contract || !SecondUnlocked)) return false;
                if (toolsOrder && !(Merchant && (stage==Stage.Working || stage==Stage.Delivery))) return false;
                if (operation!=0 && !(operation==1 && Practicing && Gathers && Work.Staged)) return false;
                if (Practicing) return Smith || Merchant || Gathers ? steps<Goal : steps<=Goal;
                return steps==(stage==Stage.Report ? 1 : stage==Stage.Delivery ? Goal : 0);
            }
        }

        public Career adventurer=new() {trade=Trade.Adventurer};
        public Career smith=new() {trade=Trade.Smith};
        public Career merchant=new() {trade=Trade.Merchant};
        public Career[] gathering;
        public Trade active;
        public bool activeSecond;
        public int leather;
        public long marketCost;
        public long cropReadyMs;
        public long haulReadyMs;
        internal const int BuyPrice=4, SellPrice=2, StockLimit=99;
        internal const int GrowthMs=20000;
        internal static int Count => 3+Gathering.Sites.Length;
        internal static Career[] NewGatheringCareers() => Enumerable.Range(4,Gathering.Sites.Length)
            .Select(i=>new Career {trade=(Trade)i}).ToArray();
        public long Income => (long)adventurer.Income+smith.Income+merchant.Income+gathering.Sum(j=>(long)j.Income);
        int GatheredOrders => gathering.Sum(j=>j.paid);
        public int Supplies => smith.paid+merchant.paid+GatheredOrders;
        public bool WorkshopQualified => smith.Learned || merchant.paid>0 || GatheredOrders>0;
        public bool Started => adventurer.stage!=Stage.New || smith.stage!=Stage.New || merchant.stage!=Stage.New ||
            gathering.Any(j=>j.stage!=Stage.New);
        public Trade Primary => activeSecond ? Trade.None : active;
        public string Focus => active==Trade.None ? "未启用" : FocusName(Page((int)active-1),activeSecond);
        static string FocusName(Career job,bool second) => second ? job.Contract.Specialty : job.Specialty;
        public bool WaivesPreparation(Career job) => activeSecond && active==job.trade;
        public Career Page(int index) => index switch { 0 => adventurer, 1 => smith, 2 => merchant, _ => gathering[index-3] };
        public bool Valid => adventurer!=null && smith!=null && merchant!=null &&
            adventurer.Valid(Trade.Adventurer) && smith.Valid(Trade.Smith) && merchant.Valid(Trade.Merchant) &&
            gathering!=null && gathering.Length==Gathering.Sites.Length &&
            gathering.Select((job,i)=>job!=null && job.Valid(Trade.Hunter+(int)i)).All(valid=>valid) &&
            (merchant.used!=Trade.Smith || smith.Learned) &&
            leather>=0 && leather<=StockLimit && marketCost>=leather*BuyPrice && (marketCost-leather*BuyPrice)%2==0 &&
            (active==Trade.None ? !activeSecond && !adventurer.Learned && !smith.Learned && !merchant.Learned && gathering.All(j=>!j.Learned) :
                active>=Trade.Adventurer && (int)active<=Count && Page((int)active-1).Learned &&
                (!activeSecond || Page((int)active-1).SecondUnlocked));

        public bool ValidContracts(bool chapterComplete) => chapterComplete || Enumerable.Range(0,Count)
            .Select(Page).All(job=>!job.contract && job.contracts==0);

        public string Exchange(bool buy,long coins)
        {
            if (buy)
            {
                if (coins<BuyPrice) return "铜币不足，可以继续寄售练习或接来料订单";
                if (leather==StockLimit) return "皮料袋已满";
                leather++;
                marketCost+=BuyPrice;
                return $"已买入皮料 × 1   ·   铜币 -{BuyPrice}";
            }
            if (leather==0) return "没有皮料可出售";
            leather--;
            marketCost-=SellPrice;
            return $"已卖出皮料 × 1   ·   铜币 +{SellPrice}";
        }

        public void CancelMerchantOrder()
        {
            merchant.stage=Stage.Qualified;
            merchant.steps=0;
            merchant.toolsOrder=false;
            merchant.contract=false;
            merchant.waivedPreparation=false;
        }

        public bool Equip(Career career)
        {
            if (!career.Learned || active==career.trade && !career.SecondUnlocked) return false;
            activeSecond=active==career.trade && !activeSecond;
            active=career.trade;
            return true;
        }

        // Recovering a unit of material reserves this order's only benefit.
        void Finish(Career career)
        {
            if (career.stage==Stage.Training) career.stage=Stage.Report;
            else
            {
                career.stage=Stage.Delivery;
                if (!career.contract && (career.Smith || career.Merchant) && Primary==Trade.Smith) career.used=Trade.Smith;
            }
        }

        public bool Drill(bool dodge)
        {
            var job=adventurer;
            if (!job.Practicing || dodge!=(job.steps==job.Goal)) return false;
            if (dodge) Finish(job);
            else job.steps++;
            return true;
        }

        public string WorkAtSite(Career job,int choice,long elapsedMs)
        {
            var work=job.Work;
            if (job.Farms && cropReadyMs!=0)
            {
                if (elapsedMs<cropReadyMs) return "谷物仍在生长，可以在苗圃休息";
                cropReadyMs=0;
            }
            else if (job.Trains && haulReadyMs!=0)
            {
                if (elapsedMs<haulReadyMs) return "驮队仍在路上，可在驮队场休息";
                haulReadyMs=0;
            }
            else
            {
                if (choice!=work.CorrectChoice(job)) return job.Produces ?
                    "选择不合要求，本批来料已保留，可重新选择" : "判断有误，本次未取得"+work.Product+"，可重新选择";
                if (work.Staged && job.operation==0)
                {
                    string action=work.Current(job).Action;
                    job.operation=1;
                    return $"{action}完成，可以{work.Current(job).Action}";
                }
                if (job.Farms)
                {
                    cropReadyMs=elapsedMs+GrowthMs;
                    return "已播下一份种子，谷物将在 20 分钟后成熟";
                }
                if (job.Trains)
                {
                    haulReadyMs=elapsedMs+job.HaulDuration;
                    return $"驮队已出发，约 {job.HaulDuration/1000} 分钟后归来";
                }
            }
            job.operation=0;
            if (++job.steps==job.Goal) Finish(job);
            string collected=job.trade==Trade.Hunter ? "已标记兽径并取得兽肉" : "已取得"+work.Product;
            return job.Practicing ? $"{collected}   ·   {job.steps} / {job.Goal}" :
                $"{collected}，本批已备齐，回公会使者处按 V";
        }

        public string Visit(Career job,int selection,bool rebuilt=false,bool contract=false)
        {
            switch (job.stage)
            {
                case Stage.New:
                    job.stage=Stage.Training;
                    if (job.Produces) return "已领练习来料，前往"+job.Work.Site;
                    if (job.Gathers) return "已领借用工具，前往"+job.Work.Site;
                    return job.Merchant ? "已收到村民托售的旧行囊" :
                        job.Smith ? "已领取旧护臂和两格皮带" : "练习已开始，前往村西的木靶";
                case Stage.Report:
                    job.steps=0;
                    job.stage=Stage.Qualified;
                    if (active==Trade.None) Equip(job);
                    return job.Merchant ? "寄售佣金 +8 铜币   ·   熟练度 +10   ·   解锁配送" :
                        $"学会{job.Title}   ·   熟练度 +10   ·   解锁{job.Specialty}";
                case Stage.Qualified:
                    if (contract && selection!=CareerContract.CorrectPlan(job))
                        return "方案与委托要求不合，可重新选择";
                    job.contract=contract;
                    job.waivedPreparation=contract && WaivesPreparation(job);
                    job.stage=Stage.Working;
                    if (contract)
                    {
                        job.toolsOrder=job.Merchant;
                        string next=job.Gathers ? "前往"+job.Work.Site : job.Merchant ? "向行商报价" :
                            job.Smith ? "量裁巡防护具" : "前往村西木靶演练";
                        return "方案已确认   ·   "+next;
                    }
                    if (job.Produces) return "订单已接取，已领两份来料，前往"+job.Work.Site;
                    if (job.Gathers) return "订单已接取，前往"+job.Work.Site;
                    job.toolsOrder=job.Merchant && rebuilt;
                    return job.Merchant ? "已领三份来料，先向巡卫报价" :
                        job.Smith ? "已领六格皮带，按护甲缺口逐段裁切" : "演练已接取，前往村西的木靶";
                case Stage.Training:
                case Stage.Working:
                    if (job.Merchant)
                    {
                        if (job.steps==0 && selection!=job.Quote) return "报价未获确认，寄售品和来料均已保留";
                        if (++job.steps==job.Goal) Finish(job);
                        return job.stage==Stage.Report ? "行囊已售出，可以结清寄售佣金" :
                            job.stage==Stage.Delivery ? "物资加工完成，可以配送给巡卫" : "报价已确认，可以加工来料";
                    }
                    if (!job.Smith) throw new InvalidOperationException("Visit the training post");
                    if (selection!=job.Cut) return "尺寸不合，已保留皮带，请重新量裁";
                    if (++job.steps==job.Goal) Finish(job);
                    return job.Practicing ? "已装好一段，继续修补下一处" : "修补完成，可以交付";
                case Stage.Delivery:
                    int pay=job.OrderPay(Primary), award=0;
                    if (job.contract)
                    {
                        award=CareerContract.AwardFor(job.contracts+1)-CareerContract.AwardFor(job.contracts);
                        job.contracts++;
                        if (job.waivedPreparation) job.waivedPreparations++;
                    }
                    else job.bonusCoins+=job.Extra(Primary);
                    job.paid++;
                    job.steps=0;
                    job.used=Trade.None;
                    job.toolsOrder=false;
                    job.contract=false;
                    job.waivedPreparation=false;
                    job.stage=Stage.Qualified;
                    return $"交付成功   ·   铜币 +{pay}   ·   熟练度 +15"+
                        (award>0 ? $"   ·   含里程碑奖 {award}" : "");
                default: throw new InvalidOperationException();
            }
        }
    }
}
