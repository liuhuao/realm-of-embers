using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Stage = Ember.TradeBook.Stage;

namespace Ember
{
    public sealed partial class Hud
    {
        Image tradesPanel, tradeAction;
        const int VisibleTrades=10;
        readonly Image[] tradeCards=new Image[VisibleTrades], stripes=new Image[VisibleTrades];
        readonly TextMeshProUGUI[] tradeNames=new TextMeshProUGUI[VisibleTrades],
            skillLines=new TextMeshProUGUI[VisibleTrades], jobLines=new TextMeshProUGUI[VisibleTrades];
        TextMeshProUGUI purse, tradeTitle, tradeState, tradeBody, tradeKey, tradeNote, focusLine, focusEffect, tradePosition;
        TextMeshProUGUI secondLine, secondEffect, careerGoal;
        bool tradeDirty=true;

        void BuildTrades(Transform canvas,Vector2 mid)
        {
            tradesPanel=Box(canvas,mid,0,0,0,0,Hex("05161d",.62f));
            tradesPanel.rectTransform.anchorMin=Vector2.zero;
            tradesPanel.rectTransform.anchorMax=Vector2.one;
            var page=Box(tradesPanel.transform,mid,0,0,952,556,Hex("0a2029")).transform;
            var left=TextAlignmentOptions.Left;
            var right=TextAlignmentOptions.Right;
            Box(page,mid,0,276,952,4,amber);
            Label(page,mid,-306,221,260,54,"百业手册",34,ivory,left);
            Label(page,mid,-162,218,230,30,"栖火村   /   导师名册",16,amber,left);
            purse=Label(page,mid,226,218,414,40,"",19,amber,right);
            Box(page,mid,0,174,864,1,Hex("426069"));
            for (int i=0;i<tradeCards.Length;i++)
            {
                tradeCards[i]=Box(page,mid,-293,150-32*i,282,29,ink);
                var card=tradeCards[i].transform;
                stripes[i]=Box(card,mid,-139,0,4,29,amber);
                tradeNames[i]=Label(card,mid,-84,0,78,34,"",19,ivory,left);
                skillLines[i]=Label(card,mid,6,0,95,32,"",14,pale,left);
                jobLines[i]=Label(card,mid,83,0,92,32,"",14,sea,right);
            }
            tradePosition=Label(page,mid,-292,-171,282,32,"",16,pale);
            var detail=Box(page,mid,154,24,560,256,Hex("13313b")).transform;
            tradeTitle=Label(detail,mid,-51,94,402,42,"",25,ivory,left);
            tradeState=Label(detail,mid,176,94,150,32,"",16,sea,right);
            Box(detail,mid,0,62,500,1,Hex("355762"));
            tradeBody=Label(detail,mid,0,4,500,104,"",18,pale,left);
            tradeBody.lineSpacing=15;
            tradeAction=Box(detail,mid,0,-87,502,50,amber);
            tradeKey=Label(tradeAction.transform,mid,0,0,494,42,"",18,ink);
            focusLine=Label(page,mid,14,-124,272,24,"",17,sea,left);
            focusEffect=Label(page,mid,298,-124,264,24,"",16,pale,right);
            secondLine=Label(page,mid,14,-149,272,24,"",17,sea,left);
            secondEffect=Label(page,mid,298,-149,264,24,"",16,pale,right);
            careerGoal=Label(page,mid,154,-176,552,26,"",16,amber,left);
            Box(page,mid,0,-199,864,1,Hex("426069"));
            tradeNote=Label(page,mid,-113,-231,640,40,"",17,amber,left);
            tradeNote.enableAutoSizing=true;
            tradeNote.fontSizeMin=14;
            tradeNote.fontSizeMax=17;
            Label(page,mid,329,-231,208,40,"V / Esc    返回",17,pale,right);
            tradesPanel.gameObject.SetActive(false);
        }

        internal void RefreshTrades() => tradeDirty=true;

        void DrawTrades()
        {
            if (tradesPanel.gameObject.activeSelf!=game.AtTrades)
            {
                tradesPanel.gameObject.SetActive(game.AtTrades);
                tradeDirty=true;
            }
            if (!game.AtTrades || !tradeDirty) return;
            tradeDirty=false;
            var book=game.Trades;
            var job=game.Page;
            var mission=game.Quest.Mission;
            purse.text=$"{mission.Clock}      专精  ·  {book.Focus}      铜币  {game.Coins}";
            int start=Mathf.Clamp(game.Selected-VisibleTrades+1,0,TradeBook.Count-VisibleTrades);
            tradePosition.text=$"W / S    切换职业      {game.Selected+1} / {TradeBook.Count}";
            for (int i=0;i<tradeCards.Length;i++)
            {
                var career=book.Page(start+i);
                bool selected=career==job;
                stripes[i].enabled=selected;
                tradeCards[i].color=selected ? Hex("20505a") : Hex("112e38");
                tradeNames[i].text=career.Title;
                skillLines[i].text=career.Learned ? $"{career.Rank} · {career.Skill}" : career.Mentor;
                jobLines[i].text=career.Progress;
                jobLines[i].color=selected ? amber : sea;
            }
            tradeTitle.text=job.contract ? job.Contract.Title : job.Learned ? job.Order : job.Lesson;
            tradeState.text=job.Progress;
            DrawSpecialties(book,job);
            if (game.ViewingContract)
            {
                DrawContract(book,job);
                return;
            }
            if (job.Gathers)
            {
                DrawGathering(book,job,mission);
                return;
            }
            if (job.Merchant)
            {
                DrawMerchant(book,job,mission);
                return;
            }
            var smith=job.Smith;
            string guide=smith ? "村东铁匠旁" : "村西公会使者旁";
            bool canAct=game.BesideMentor;
            string key;
            switch (job.stage)
            {
                case Stage.New:
                    tradeBody.text=smith ?
                        "铁匠  /  炉火虽冷，手艺可不能生疏。\n用借来的工具，给旧护臂换一根皮带。\n材料免费   ·   完成后解锁巧修" :
                        "公会使者  /  学会出手，也得学会收手。\n在村西命中木靶一次，随后闪避。\n无需出村   ·   完成后解锁护运";
                    key="Enter    拜师并领取练习";
                    break;
                case Stage.Report:
                    tradeBody.text="练习已完成，向"+job.Mentor+"回报。\n熟练度 +10   ·   开放首份订单\n专精   /   "+job.Specialty;
                    key="Enter    完成拜师";
                    break;
                case Stage.Qualified:
                    tradeBody.text=(smith ? "按三处缺口量裁皮带，为巡卫修好护甲。\n来料加工   ·   提供 6 格皮带" :
                        "为村口守卫演示进退，命中木靶三次再闪避。\n村西练习场   ·   无需耗材")+
                        $"\n{OrdinaryPay(job,book)}";
                    key="Enter    接取订单";
                    break;
                case Stage.Delivery:
                    tradeBody.text=(smith ? "护甲已修好   ·   皮带用量 "+(job.used==TradeBook.Trade.Smith ? "5 / 6 格" : "6 / 6 格") : "南门演练完成   ·   命中与闪避均已达标")+
                        "\n熟练度 +15\n"+
                        job.Benefit(book.Primary);
                    key=$"Enter    交付并领取 {job.OrderPay(book.Primary)} 铜币";
                    break;
                default:
                    if (smith)
                    {
                        tradeBody.text=$"装配 {job.steps+1} / {job.Goal}    剩余皮带 {job.Remaining} 格\n"+
                            $"缺口   <color=#FFD17C>{new string('◆',job.Cut)}</color>   {job.Cut} 格\n"+
                            $"裁切   <color=#50DCCA>{new string('◆',game.CutLength)}</color>   {game.CutLength} 格";
                        key="A / D    调整长度          Enter    裁切装配";
                    }
                    else
                    {
                        tradeBody.text=$"击中木靶   {job.steps} / {job.Goal}      闪避   0 / 1\n"+
                        "村西木靶在公会使者南侧，靠近后瞄准。\n左键命中指定次数，再按空格闪避。";
                        key=game.Quest.InVillage ? "关闭手册，前往村西木靶" : "返回栖火村练习";
                        canAct=false;
                    }
                    break;
            }
            if (!game.BesideMentor && !(job.Practicing && !smith)) key="请到"+guide+"按 V";
            tradeKey.text=key;
            tradeAction.color=canAct ? amber : Hex("20454d");
            tradeKey.color=canAct ? Hex("102630") : ivory;
            tradeNote.text=game.TradeMessage!="" ? game.TradeMessage :
                smith && mission.Away && !mission.supported ? $"交付一单修甲支援远征   ·   提前 1 小时   ·   归队多得 {Expedition.Bonus} 铜币" :
                smith && game.Quest.CanDispatch && !mission.Away ? job.paid>0 ?
                    "远征护甲已备好   ·   找公会使者按 F 派遣" : "交付一单修甲后可找公会使者派遣远征" :
                job.Learned ? "每笔订单限一种专精   ·   切换保留熟练度" : "自由兼修   ·   拜师不影响主线进度";
        }

        void DrawGathering(TradeBook book,TradeBook.Career job,Expedition mission)
        {
            var work=job.Work;
            var operation=work.Current(job);
            string location=Gathering.Directions(Gathering.Index(job.trade))+"的"+work.Site;
            bool canAct=job.Practicing ? game.BesideWork : game.BesideMentor;
            string key;
            switch (job.stage)
            {
                case Stage.New:
                    tradeBody.text=job.Produces ?
                        $"向公会使者免费领来料，去{location}。\n做出 1 份{work.Product}，再回公会报到。\n零本金   ·   无需学习其他职业" :
                        $"向公会使者领借用工具，去{location}。\n完成 1 次{operation.Action}，再回公会报到。\n无需铜币   ·   无需出村";
                    key=job.Produces ? "Enter    领取练习与来料" : "Enter    领取工具和练习";
                    break;
                case Stage.Report:
                    tradeBody.text=$"已取得{work.Product}，向公会使者回报。\n熟练度 +10   ·   解锁{work.Specialty}和补给订单";
                    key="Enter    完成入门练习";
                    break;
                case Stage.Qualified:
                    tradeBody.text=job.Produces ?
                        $"公会免费供给 2 份来料，在{location}开工。\n{OrdinaryPay(job,book)}\n已交付 {job.paid} 单" :
                        $"到{location}采集 2 份{work.Product}。\n{OrdinaryPay(job,book)}\n已交付 {job.paid} 单";
                    key=job.Produces ? "Enter    接单并领取来料" : "Enter    接取采集订单";
                    break;
                case Stage.Delivery:
                    tradeBody.text=$"{work.Product}已备齐   ·   {job.steps} / {job.Goal} 份\n回公会使者处交付。";
                    if (game.Bag.FirstOrderGear(job) is {Owned:false} gear) tradeBody.text+="\n首单另赠"+gear.Name;
                    else tradeBody.text+="\n"+job.Benefit(book.Primary);
                    key=$"Enter    交付并领取 {job.OrderPay(book.Primary)} 铜币";
                    break;
                default:
                    if (job.Produces)
                    {
                        long ready=book.cropReadyMs;
                        string stock=$"{work.Product} {job.steps} / {job.Goal}   ·   {(job.Farms ? "谷种" : "来料")} {job.Materials(ready)} 份";
                        if (job.Farms && ready!=0)
                        {
                            bool mature=mission.elapsedMs>=ready;
                            tradeBody.text=mature ? $"{stock}\n谷物已经成熟，可以收获。" :
                                $"{stock}\n谷物生长中，约 {(ready-mission.elapsedMs+999)/1000} 分钟后成熟。\n可以休息或离开苗圃继续经营。";
                            key=mature ? "Enter    收获" : "R    休息至成熟";
                        }
                        else if (job.Trains && book.haulReadyMs!=0)
                        {
                            long remaining=book.haulReadyMs-mission.elapsedMs;
                            string status=remaining<=0 ? "驮队已经归来。" :
                                $"驮队在途，约 {(remaining+999)/1000} 分钟后归来。\n可以休息或离开驮队场继续经营。";
                            tradeBody.text=$"已接收补给 {job.steps} / {job.Goal}   ·   {(job.steps==0 ? "轻装队" : "重载队")}\n{status}";
                            key=remaining<=0 ? "Enter    接收补给" : "R    休息至归队";
                        }
                        else
                        {
                            string phase=work.Staged ? $"   ·   工序 {job.operation+1} / 2" : "";
                            tradeBody.text=$"{stock}{phase}\n{operation.Clue}\n当前选择   /   {work.Sign(job,game.CutLength)}";
                            key=$"A / D    选择方案          Enter    {operation.Action}";
                        }
                        break;
                    }
                    tradeBody.text=$"{operation.Clue}\n{work.Product}   {job.steps} / {job.Goal}      观察：{work.Sign(job,game.CutLength)}\n线索   {game.CutLength} / 3";
                    key=$"A / D    查看线索          Enter    {operation.Action}";
                    break;
            }
            tradeKey.text=canAct ? key : job.Practicing ? "前往"+location+"，按 F 开工" : "到村西公会使者旁按 V";
            tradeAction.color=canAct ? amber : Hex("20454d");
            tradeKey.color=canAct ? ink : ivory;
            tradeNote.text=game.TradeMessage!="" ? game.TradeMessage :
                mission.Away && !mission.supported ? "再交一份订单可支援远征   ·   提前 1 小时归队" :
                job.trade==TradeBook.Trade.Hunter && job.Practicing && game.Quest.Progress>=Journey.Stage.Ready ?
                    "也可走哨所篝火东侧南岔猎径，标记计入同一份委托" :
                    job.paid>0 ? "补给已送达，可继续接单" : "交付一单可为公会远征备货";
        }

        void DrawMerchant(TradeBook book,TradeBook.Career job,Expedition mission)
        {
            if (game.AtMarket)
            {
                tradeTitle.text="行商货铺";
                tradeState.text="基础材料";
                tradeBody.text=$"皮料库存 {book.leather} / {TradeBook.StockLimit}\n"+
                    $"买入 {TradeBook.BuyPrice} 铜币 / 份   ·   卖出 {TradeBook.SellPrice} 铜币 / 份\n"+
                    $"当前选择   /   {(game.Buying ? "买入一份" : "卖出一份")}";
                tradeKey.text="A 买入 / D 卖出     Enter 成交     C 返回订单";
                tradeAction.color=amber;
                tradeKey.color=ink;
                tradeNote.text=game.TradeMessage;
                return;
            }
            if (job.Learned && !job.contract)
                tradeTitle.text=(job.stage==Stage.Qualified ? game.Quest.Rebuilt : job.toolsOrder) ?
                    "工坊工具配送" : "巡卫防护用品配送";
            string key;
            switch (job.stage)
            {
                case Stage.New:
                    tradeBody.text="井东南的行商可以教你替村民寄售。\n先替村民卖一只旧行囊，售出后领 8 铜币佣金。\n无需垫款，主线未接也可入行。";
                    key="Enter    拜师并领取寄售品";
                    break;
                case Stage.Report:
                    tradeBody.text="旧行囊已售出，向行商回报。\n领取 8 铜币佣金   ·   熟练度 +10\n解锁配送专精与巡卫物资订单。";
                    key="Enter    回报并结算寄售";
                    break;
                case Stage.Qualified:
                    tradeBody.text="商队每单供 3 份来料，报价后委托加工。\n送至公会使者处，基础报酬已扣运费 4 铜。\n"+OrdinaryPay(job,book);
                    key="Enter    接单并领料";
                    break;
                case Stage.Delivery:
                    tradeBody.text=$"整箱物资已打包   ·   用料 {(job.used==TradeBook.Trade.Smith ? "2 / 3" : "3 / 3")} 份\n"+
                        "熟练度 +15\n"+job.Benefit(book.Primary);
                    key=$"Enter    配送并领取 {job.OrderPay(book.Primary)} 铜币";
                    break;
                default:
                    if (job.steps==0)
                    {
                        string terms=job.stage==Stage.Training ? "货主底价与买家上限" : "公会本批采购价";
                        tradeBody.text=$"{terms}   /   {QuotePrice(job.Quote)} 铜币\n"+
                            $"你的报价   /   {QuotePrice(game.CutLength)} 铜币\n"+
                            (job.stage==Stage.Training ? "货款归货主，你领取 8 铜币佣金。" : "采购款含来料与加工成本，按净酬结算。");
                        key="A / D    调整报价          Enter    确认报价";
                    }
                    else
                    {
                        tradeBody.text="报价已确认   ·   来料 3 份\n"+
                            (!job.contract && book.Primary==TradeBook.Trade.Smith ? "巧修启用   /   用 2 份来料加工，余料折价。" : "用 3 份来料加工并装箱。")+
                            "\n加工完成后可配送。";
                        key="Enter    委托加工并装箱";
                    }
                    break;
            }
            bool canAct=game.BesideMentor;
            tradeKey.text=canAct ? key : job.stage==Stage.Delivery ?
                "到公会使者旁打开手册，切到商人页配送" : "请到水井东南的行商旁按 V";
            tradeAction.color=canAct ? amber : Hex("20454d");
            tradeKey.color=canAct ? Hex("102630") : ivory;
            tradeNote.text=game.TradeMessage!="" ? game.TradeMessage :
                game.AtMerchant ? "C 货铺"+(job.stage==Stage.Working ? "    R 撤回订单" : "") :
                mission.Away && !mission.supported ? "配送一箱物资可支援远征   ·   提前 1 小时归队" :
                job.paid>0 ? "已为远征备货   ·   商队会为下一单继续供料" : "交付一单可为远征备货";
        }

        void DrawSpecialties(TradeBook book,TradeBook.Career job)
        {
            if (game.AtMarket)
            {
                focusLine.text=focusEffect.text=secondLine.text=secondEffect.text=careerGoal.text="";
                return;
            }
            bool primary=book.Primary==job.trade, second=book.WaivesPreparation(job);
            focusLine.color=primary ? sea : pale;
            secondLine.color=second ? sea : pale;
            focusLine.text=job.Specialty+"   ·   "+(!job.Learned ? "入门后解锁" : primary ? "已启用" : "X 启用");
            focusEffect.text=job.Smith ? "普通修甲或加工节料折价 +6 铜" : job.Merchant ? "普通修甲或配送免运费 4 铜" :
                job.Gathers ? "本职普通交付加收 4 铜" : "普通交付加收 4 铜";
            secondLine.text=job.Contract.Specialty+"   ·   "+(!job.SecondUnlocked ?
                $"交付 {CareerContract.SpecialtyOrders} 单解锁" : second ? "已启用" : primary ? "X 切换" : "X 先启用本职");
            secondEffect.text="接本职经营委托免备料费 8 铜";
            careerGoal.text=game.CanOfferContract ?
                (game.ViewingContract ? "T 返回普通订单     " : "T 查看经营委托     ")+job.Contract.Progress(job.contracts) :
                game.Quest.Progress<Journey.Stage.Complete ? "结章后可筹办"+job.Contract.Goal :
                job.paid<CareerContract.UnlockOrders ? $"交付 {job.paid} / {CareerContract.UnlockOrders} 单后可筹办{job.Contract.Goal}" :
                job.Contract.Progress(job.contracts);
        }

        void DrawContract(TradeBook book,TradeBook.Career job)
        {
            var contract=job.Contract;
            bool waive=book.WaivesPreparation(job), canAct=game.BesideMentor;
            int award=CareerContract.AwardFor(job.contracts+1)-CareerContract.AwardFor(job.contracts);
            tradeTitle.text=contract.Title;
            tradeState.text="经营委托";
            tradeBody.text=contract.Brief+"\n当前方案   /   "+contract.Plan(job,game.CutLength)+"\n"+
                $"净得 {job.ContractPay(waive)} 铜   ·   {(waive ? "免备料费" : "交付时扣备料费 8 铜")}"+
                (award>0 ? $"   ·   含里程碑奖 {award}" : "");
            tradeKey.text=canAct ? "A / D    选择方案          Enter    接取委托" : $"到{job.Mentor}旁按 V 接取";
            tradeAction.color=canAct ? amber : Hex("20454d");
            tradeKey.color=canAct ? ink : ivory;
            tradeNote.text=game.TradeMessage!="" ? game.TradeMessage :
                $"普通单预计 {job.OrdinaryQuote(book.Primary)} 铜   ·   公会供料   ·   接单时确认减免";
        }

        static string OrdinaryPay(TradeBook.Career job,TradeBook book) =>
            $"预计实收 {job.OrdinaryQuote(book.Primary)} 铜   ·   基础 {job.Fee} 铜   ·   熟练度 +15";

        static int QuotePrice(int option) => 28+option*4;
    }
}
