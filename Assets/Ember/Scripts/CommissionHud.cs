using TMPro;
using UnityEngine;

namespace Ember
{
    public sealed partial class Hud
    {
        UnityEngine.UI.Image commission, commandBar;
        readonly UnityEngine.UI.Image[] milestones=new UnityEngine.UI.Image[3];
        readonly TextMeshProUGUI[] markerNames=new TextMeshProUGUI[3];
        TextMeshProUGUI commissionTitle, clock, headline, brief, command, footnote;
        static readonly string[] stops={"林间哨所","沉炉地牢","返回栖火村"};
        static readonly string[] heats={"一档   /   低温","二档   /   中温","三档   /   高温"};

        void BuildCommission(Transform canvas,Vector2 mid)
        {
            commission=Box(canvas,mid,0,0,0,0,Hex("05161d",.62f));
            commission.rectTransform.anchorMin=Vector2.zero;
            commission.rectTransform.anchorMax=Vector2.one;
            var page=Box(commission.transform,mid,0,0,868,520,Hex("0a2029")).transform;
            var left=TextAlignmentOptions.Left;
            var right=TextAlignmentOptions.Right;
            Box(page,mid,0,258,868,4,amber);
            commissionTitle=Label(page,mid,-209,202,364,54,"",33,ivory,left);
            clock=Label(page,mid,189,201,404,38,"",18,amber,right);
            Box(page,mid,0,158,780,1,Hex("426069"));
            Box(page,mid,0,96,528,2,Hex("659198"));
            Box(page,mid,-399,17,4,25,sea);
            for (int i=0;i<3;i++)
            {
                milestones[i]=Box(page,mid,(i-1)*268,96,244,66,ink);
                markerNames[i]=Label(milestones[i].transform,mid,0,0,232,48,"",20,ivory);
            }
            headline=Label(page,mid,0,17,780,42,"",24,sea,left);
            brief=Label(page,mid,0,-47,780,80,"",19,pale,left);
            brief.lineSpacing=20;
            commandBar=Box(page,mid,0,-132,780,56,amber);
            command=Label(commandBar.transform,mid,0,0,764,50,"",20,ink);
            footnote=Label(page,mid,-61,-209,658,38,"",17,pale,left);
            Label(page,mid,324,-209,132,38,"Esc    返回",17,ivory,right);
            commission.gameObject.SetActive(false);
        }

        void DrawCommission()
        {
            commission.gameObject.SetActive(game.AtCommission);
            if (!game.AtCommission) return;
            var trip=game.Quest;
            var m=trip.Mission;
            bool smith=trip.CanInspect;
            bool ready=game.Trades.smith.paid>0;
            bool arrived=trip.Progress==Journey.Stage.AtGuild;
            commissionTitle.text=smith ? "热锻检验" : arrived ? "归队战报" : "公会远征";
            clock.text=$"{m.Clock}      /      铜币   {game.Coins}";
            for (int i=0;i<3;i++)
            {
                bool selected=smith ? m.inspection<3 && game.Heat==i+1 : m.Away && m.Leg==i;
                bool passed=arrived || m.Away && i<m.Leg || smith && m.inspection==3;
                milestones[i].color=selected ? amber : passed ? Hex("15474a") : Hex("163942");
                markerNames[i].color=selected ? ink : passed ? sea : ivory;
                markerNames[i].text=smith ? heats[i] : $"0{i+1}     {stops[i]}";
            }
            bool enabled=smith || ready;
            commandBar.color=enabled ? amber : Hex("20454d");
            command.color=enabled ? ink : ivory;
            if (smith)
            {
                bool done=m.inspection==3;
                headline.text=done ? "三道工序合格   /   等待交货" : $"第 {m.inspection+1} 道   ·   {m.Process}     /     目标   {heats[m.Heat-1]}";
                brief.text=done ? "护甲已通过炉温检验，交给巡卫即可完成「冷炉余光」。\n你将升至 2 级，焰心石仍可留在背包中使用。" :
                    "用重燃的炉火锻好最后一块护甲。按目标调节炉温，再落锤。\n"+
                    (game.WrongHeat ? "炉温不合，试件已保留。调整档位后再试。" : $"已检验   {m.inspection} / 3     ·     离开后可从当前工序继续");
                command.text=done ? "Enter    交付护甲并结章" : "A / D    调节炉温                 Enter    落锤检验";
                footnote.text="也可戴上焰心石出村试用   ·   结章奖励仅发一次";
            }
            else if (arrived)
            {
                headline.text=$"火种已入公会库房   /   消耗补给 {m.Supplies} 箱";
                brief.text=$"公会小队带回一枚火种。领取后，在村东找铁匠点炉。\n远征报酬已入账   {Expedition.BasePay} 铜币"+
                    (m.supported ? $"    +    支援 {Expedition.Bonus} 铜币" : "");
                command.text="Enter    领取火种";
                footnote.text="个人首胜与悬赏只记录你亲手击败的敌人";
            }
            else if (m.Away)
            {
                headline.text=$"{m.Location}   /   预计 {m.Arrival} 归队";
                brief.text=(m.supported ? $"增援护甲已送到，节省 1 箱补给。归队报酬共 {m.Pay} 铜币。" :
                    $"可再交付一单修甲，提前 1 小时归队，省 1 箱补给，额外赚 {Expedition.Bonus} 铜币。")+
                    "\n关闭面板后时间继续。可接单、出村或在这里休息。";
                command.text=$"R    休息至归队       /       跳过游戏内 {m.Remaining} 分钟";
                footnote.text="休息不会刷新敌人   ·   亲征先取火种也会收到远征报酬";
            }
            else
            {
                headline.text=ready ? "护甲已备齐   /   可以出发" : "筹备物资   /   缺少巡卫护甲";
                brief.text=(ready ? "村民已备好其余物资。队伍必定带回火种，出发后仍可亲征。" :
                    "在村东铁匠旁按 V 拜师，完成练习后再交付一单巡卫护甲。")+
                    $"\n往返 3 小时   ·   公会提供补给 3 箱   ·   归队报酬 {Expedition.BasePay} 铜币";
                command.text=ready ? "Enter    派遣远征队" : "交付修甲订单后，回到这里派遣";
                footnote.text="也可从北门亲征   ·   两条路线共用一枚火种";
            }
        }
    }
}
