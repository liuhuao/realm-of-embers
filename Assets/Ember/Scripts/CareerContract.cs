namespace Ember
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal sealed class CareerContract
    {
        internal const int UnlockOrders=2, SpecialtyOrders=4, Premium=10, PreparationFee=8;
        static readonly int[] Milestones={1,3,6,10};
        static readonly int[] Awards={10,20,30,50};

        static readonly CareerContract[] Contracts={
            new("攻坚","前哨巡防演练","前哨巡防队",
                "前哨需要能守住狭口、掩护换班的小队。",
                "双列轮换","分头追击","全员离岗"),
            new("铸锋","工坊制式维修","制式铁匠工坊",
                "巡防队的护具要在野外快修，先备可替换的标准件。",
                "制式插扣","装饰铆钉","一体铆死"),
            new("商队","北道商路补给","北道商队",
                "北道卸货点狭窄，选可分批装卸的小车队。",
                "分载短车","并排大车","整批独轮"),
            new("引路","迁徙图册","南界向导站",
                "兽群正向水边迁徙，从高处观察可以避开兽径。",
                "林缘高地","饮水浅滩","正面穿过兽径"),
            new("勘脉","旧矿井支护","旧矿勘探队",
                "支护要完整坚实的矿料，从露头整面取样。",
                "结实矿面","松散尾砂","片状风化岩"),
            new("营林","林场梁木","南界林场",
                "长梁要纹理连续、直径足够，同时保留幼树。",
                "取成熟直材","截细幼树","取腐空倒木"),
            new("留种","公田留种","栖火粮仓",
                "下一季的谷种要留足一冬，先挑干燥饱满的籽粒。",
                "干燥饱种","受潮陈粮","发芽湿谷"),
            new("养塘","鱼塘补种","南岸鱼塘",
                "鱼苗要在有缓流的浅水处暂养，避开急流。",
                "背流浅湾","河心水眼","无水泥岸"),
            new("宴席","庆典备餐","栖火酒馆",
                "庆典要给两班巡卫供餐，选容易分份并保温的菜。",
                "分盒炖谷","整锅冷汤","单盘脆饼"),
            new("提炼","药坊净水","栖火药坊",
                "药坊要先滤掉悬浮炉灰，选细密且惰性的滤材。",
                "洁净细砂","粗砾石","碎醒叶"),
            new("纹绣","公会纹章","栖火裁衣坊",
                "纹章要换到备用披风上，边缘用便于拆换的缝法。",
                "可拆包边","粘死布面","剪开披风"),
            new("镶嵌","远征队信物","栖火首饰铺",
                "信物要耐碰撞，晶石应嵌在边缘有保护的镶座里。",
                "包边嵌座","裸尖夹座","软布裹座"),
            new("桥工","营地货路整修","栖火营造队",
                "整修期间要照常通行，先开临时便道再动主路。",
                "先铺便道","先封主路","双路同时封闭"),
            new("育兽","山地驮队值勤","山地驮运队",
                "新驮兽第一次上坡，安排步幅相近的老兽领队。",
                "同速老兽","急行快兽","初训幼兽")
        };

        internal readonly string Specialty, Title, Goal, Brief;
        readonly string[] plans;

        CareerContract(string specialty,string title,string goal,string brief,string correct,string other,string last)
        {
            Specialty=specialty;
            Title=title;
            Goal=goal;
            Brief=brief;
            plans=new[]{correct,other,last};
        }

        internal static CareerContract For(TradeBook.Trade trade) => Contracts[(int)trade-1];
        internal static int CorrectPlan(TradeBook.Career job) => ((int)job.trade+job.contracts)%3+1;
        internal string Plan(TradeBook.Career job,int choice) => plans[(choice-CorrectPlan(job)+3)%3];

        internal static int AwardFor(int completed)
        {
            int award=0;
            for (int i=0;i<Milestones.Length && completed>=Milestones[i];i++) award+=Awards[i];
            return award;
        }

        internal string Progress(int completed)
        {
            int next=System.Array.FindIndex(Milestones,count=>count>completed);
            return next<0 ? $"{Goal}已成名   ·   累计委托 {completed} 单" :
                $"{Goal}   {completed} / {Milestones[next]} 单   ·   达成奖 {Awards[next]} 铜";
        }
    }
}
