using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Stage = Ember.TradeBook.Stage;

namespace Ember
{
    public sealed partial class Hud
    {
        Image tradesPanel, tradeAction;
        readonly Image[] tradeCards=new Image[2], stripes=new Image[2];
        readonly TextMeshProUGUI[] skillLines=new TextMeshProUGUI[2], jobLines=new TextMeshProUGUI[2];
        TextMeshProUGUI purse, tradeTitle, tradeState, tradeBody, tradeKey, tradeNote, focusLine, focusEffect;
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
            for (int i=0;i<2;i++)
            {
                tradeCards[i]=Box(page,mid,-293,83-146*i,282,130,ink);
                var card=tradeCards[i].transform;
                stripes[i]=Box(card,mid,-139,0,4,130,amber);
                var mark=Box(card,mid,-91,2,48,48,amber);
                mark.rectTransform.localRotation=Quaternion.Euler(0,0,45);
                Box(mark.transform,mid,0,0,44,44,Hex("0e3540"));
                var handle=Box(card,mid,-91,0,5,38,amber);
                handle.rectTransform.localRotation=Quaternion.Euler(0,0,-32);
                Box(handle.transform,mid,0,i==0 ? 6 : 13,i==0 ? 7 : 29,i==0 ? 30 : 13,ivory);
                Box(handle.transform,mid,0,i==0 ? -7 : -14,i==0 ? 22 : 9,4,amber);
                Label(card,mid,40,32,158,38,i==0 ? "冒险者" : "铁匠",24,ivory,left);
                skillLines[i]=Label(card,mid,41,0,160,25,"",16,pale,left);
                jobLines[i]=Label(card,mid,41,-32,160,26,"",16,sea,left);
            }
            Label(page,mid,-292,-156,282,32,"W / S    切换职业",16,pale);
            var detail=Box(page,mid,154,11,560,274,Hex("13313b")).transform;
            tradeTitle=Label(detail,mid,-51,94,402,42,"",25,ivory,left);
            tradeState=Label(detail,mid,176,94,150,32,"",16,sea,right);
            Box(detail,mid,0,62,500,1,Hex("355762"));
            tradeBody=Label(detail,mid,0,4,500,104,"",18,pale,left);
            tradeBody.lineSpacing=15;
            tradeAction=Box(detail,mid,0,-87,502,50,amber);
            tradeKey=Label(tradeAction.transform,mid,0,0,494,42,"",18,ink);
            focusLine=Label(page,mid,154,-156,552,32,"",17,sea,left);
            focusEffect=Label(page,mid,154,-156,552,32,"",16,pale,right);
            Box(page,mid,0,-191,864,1,Hex("426069"));
            tradeNote=Label(page,mid,-113,-231,640,40,"",17,amber,left);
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
            for (int i=0;i<2;i++)
            {
                var career=i==0 ? book.adventurer : book.smith;
                bool selected=career==job;
                stripes[i].enabled=selected;
                tradeCards[i].color=selected ? Hex("20505a") : Hex("112e38");
                skillLines[i].text=career.Learned ? $"{career.Rank}  ·  熟练 {career.Skill}" : "导师  ·  "+career.Mentor;
                jobLines[i].text=career.Progress+(career.stage==Stage.Qualified ? $"   /   {career.paid} 单" : "");
                jobLines[i].color=selected ? amber : sea;
            }
            tradeTitle.text=job.Learned ? job.Order : job.Lesson;
            tradeState.text=job.Progress;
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
                        $"\n报酬   /   {job.Fee} 铜币    熟练度 +15";
                    key="Enter    接取订单";
                    break;
                case Stage.Delivery:
                    tradeBody.text=(smith ? "护甲已修好   ·   皮带用量 "+(job.used==TradeBook.Trade.Smith ? "5 / 6 格" : "6 / 6 格") : "南门演练完成   ·   命中与闪避均已达标")+
                        $"\n基础报酬 {job.Fee} 铜币    熟练度 +15\n"+
                        (job.used==TradeBook.Trade.Smith ? "已用巧修   /   余料折价 +6 铜币" :
                         job.Extra(book.active)>0 ? "护运奖励   /   +4 铜币" : "本单无额外加成");
                    key=$"Enter    交付并领取 {job.Fee+job.Extra(book.active)} 铜币";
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
            focusLine.text=job.Specialty+"   /   "+(!job.Learned ? "待解锁" : book.active==job.trade ? "已启用" : "X 启用");
            focusEffect.text=smith ? "完工时节省皮带   ·   折价 6 铜币" : "交付时护运   ·   加收 4 铜币";
            tradeNote.text=game.TradeMessage!="" ? game.TradeMessage :
                smith && mission.Away && !mission.supported ? $"交付一单修甲支援远征   ·   提前 1 小时   ·   归队多得 {Expedition.Bonus} 铜币" :
                smith && game.Quest.CanDispatch && !mission.Away ? job.paid>0 ?
                    "远征护甲已备好   ·   找公会使者按 F 派遣" : "交付一单修甲后可找公会使者派遣远征" :
                job.Learned ? "每笔订单限一种专精   ·   切换保留熟练度" : "自由兼修   ·   拜师不影响主线进度";
        }
    }
}
