using System;
using System.Linq;
using UnityEngine;
using Trade = Ember.TradeBook.Trade;

namespace Ember
{
    public sealed class BrokenBridge : MonoBehaviour
    {
        public Transform southBank, northBank;
        public GameObject wreckage, deck;
        internal const int Reward = 30;
        internal Trade RepairedBy { get; private set; }
        internal bool Open => RepairedBy!=Trade.None;

        internal void Restore(Trade trade)
        {
            RepairedBy=trade;
            wreckage.SetActive(!Open);
            deck.SetActive(Open);
        }

        internal Transform Nearby(Vector3 point)
        {
            bool Near(Transform bank) => Vector3.Distance(point,bank.position)<1.8f && Field.Clear(point,bank.position);
            return Near(southBank) ? southBank : Near(northBank) ? northBank : null;
        }

        internal bool AtBank(Transform spot) => spot==southBank || spot==northBank;

        internal static bool Valid(string value,Journey.Stage stage,TradeBook trades)
        {
            if (value==nameof(Trade.None)) return true;
            return Enum.TryParse(value,out Trade trade) && trade>=Trade.Adventurer && (int)trade<=TradeBook.Count &&
                value==trade.ToString() && stage==Journey.Stage.Complete && trades.Page((int)trade-1).Learned;
        }

        internal static Trade[] Plans(TradeBook trades) => Enumerable.Range(0,TradeBook.Count)
            .Where(i=>trades.Page(i).Learned).Select(i=>trades.Page(i).trade).ToArray();

        internal sealed class Plan
        {
            internal readonly string Task, Hint, Result;
            internal readonly string[] Options;
            internal readonly int Correct;

            internal Plan(string task,string hint,string first,string second,string third,int correct,string result)
            {
                Task=task;
                Hint=hint;
                Options=new[]{first,second,third};
                Correct=correct;
                Result=result;
            }
        }

        internal static Plan For(Trade trade) => trade switch {
            Trade.Adventurer => new("踏勘运料路线","临崖松土不承重，沿内侧石径试走能避开碎坡。",
                "紧贴崖边","走内侧石径","闯过碎坡",1,"标出安全运料路线"),
            Trade.Smith => new("锻制桥梁铁箍","铁箍合拢后要包住方梁的四个面。",
                "留一面敞口","改用细铁丝","锻合方箍",2,"交付承重铁箍"),
            Trade.Merchant => new("安排木梁配送","村民已备好长梁，整车同送能减少往返。",
                "整车合运","逐根零送","转卖木梁",0,"安排桥材准时到货"),
            Trade.Hunter => new("标出安全施工区","新足印朝兽径深处，先把施工标线移离这条兽径。",
                "顺兽径放线","避开湿泥新印","跟随干碎旧印",1,"标出避让兽径的工地"),
            Trade.Miner => new("选定桥锚岩层","桥锚要咬进连续整岩，不能落在松屑或分层裂面。",
                "松散碎屑","开裂页岩","完整基岩",2,"定下两岸桥锚位置"),
            Trade.Woodcutter => new("挑选桥板木料","桥板晒干后才不易变形，长直干料才足以跨过横梁。",
                "取长直干料","取湿枝新料","取虫蛀短木",0,"交付干直的桥板"),
            Trade.Fisher => new("找出下水系绳点","岸湾的浮漂几乎不动，适合让施工队下水系引绳。",
                "进外侧急流","选岸湾缓流","追中央回旋",1,"找出下水系绳的缓流"),
            Trade.Farmer => new("稳固冲刷岸坡","裸土会继续被冲走，盘结的草根能压住表土。",
                "翻松裸土","铺浮叶","铺带根草皮",2,"用草皮稳固岸坡"),
            Trade.Cook => new("准备施工口粮","工人轮班离不开桥头，口粮需便携耐放。",
                "谷饼配熏肉","热汤配软糕","散装生谷",0,"交付轮班施工的便携餐"),
            Trade.Alchemist => new("调制护木涂料","干木需涂可封住孔隙的树脂油，才扛得住水汽。",
                "用泉水刷洗","调树脂护木油","撒粗盐",1,"调好桥板防潮涂料"),
            Trade.Tailor => new("缝制吊运织带","吊带受力要沿经纹，回折处用密针锁住。",
                "沿纬纹松缝","斜裁后打结","顺经纹回折密缝",2,"缝好吊运木梁的织带"),
            Trade.Jeweler => new("安装近路反光标","完整的抛光晶面应朝行人来路，才能在暮色中引路。",
                "抛亮晶面朝来路","让碎面朝桥头","把晶面埋入泥中",0,"装好两岸引路晶标"),
            Trade.Architect => new("编排搭桥工序","桥墩先承重，横梁就位后才能铺面。",
                "先铺板再立墩","立墩、架梁、铺板","先架梁再挖桥墩",1,"排好桥墩、横梁和桥板工序"),
            Trade.Trainer => new("调度驮队运送桥材","长梁要分摊两侧重量，驮队才过得了宽缓绕行路。",
                "同侧绑梁走陡坡","轻装空驮走窄径","配平两侧走宽坡",2,"用重载驮队运来长梁"),
            _ => throw new ArgumentOutOfRangeException(nameof(trade))
        };
    }
}
