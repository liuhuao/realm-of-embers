using UnityEngine;
using Trade = Ember.TradeBook.Trade;

namespace Ember
{
    internal sealed class Gathering
    {
        internal static readonly Gathering[] Sites={
            new("猎人","辨迹","南界猎径","巡卫猎获","猎径三股踪迹中，只有新鲜足印值得追踪。",
                new[]{"风干旧印","湿泥新印","碎石擦痕"}, "标记兽径", "兽肉", "Waymark", .9f),
            new("矿工","辨矿","南侧矿壁","炉膛矿样","敲取露出暗红矿脉的一面，保留完整矿样。",
                new[]{"灰白围岩","暗红矿脉","松散碎屑"}, "敲取", "铁矿", "Outcrop", .85f),
            new("伐木工","择材","南侧木场","巡卫燃柴","从绿枝、枯枝和朽枝中选干燥结实的燃柴。",
                new[]{"长叶绿枝","干实枯枝","开裂朽枝"}, "截取", "燃柴", "Rowan", .72f),
            new("渔夫","观漂","南岸钓台","巡卫鲜鱼","认准鱼漂没入水面的一刻收线。",
                new[]{"浮漂回弹","浮漂没入","浮漂横移"}, "收线", "鲜鱼", "Causeway", 1.25f),
            new("农夫","育种","西北苗圃","巡卫口粮原粮","谷种适合播在松软湿润的畦土里。",
                new[]{"硬结干土","湿润畦土","积水洼地"}, "播种", "谷物", "Tuft", 3f),
            new("厨师","配餐","井北灶台","巡卫便携餐","巡卫要带干粮上路，选能装入布袋的配餐。",
                new[]{"清汤与软糕","谷饼与熏肉","热粥与炖果"}, "配餐", "便携餐", "Supplies", .88f),
            new("炼金师","调制","北侧药台","巡卫清醒剂","清醒剂用清泉作基底，配带清香的醒叶。",
                new[]{"盐水与灰粉","清泉与醒叶","树脂与苦根"}, "调制", "清醒剂", "Outcrop", .55f),
            new("裁缝","顺纹","西侧裁衣台","巡卫防尘内衬","护甲内衬需要挺括，沿不易拉长的经纹剪裁。",
                new[]{"沿弹性纬纹","沿直向经纹","沿斜纹裁切"}, "裁布", "防尘内衬", "Supplies", .68f,
                new WorkStep("风沙容易钻进粗疏的接缝，用细密回针收口。",new[]{"疏缝","细密回针","敞口包边"},"缝制")),
            new("珠宝匠","切磨","东侧晶石台","巡卫引路晶饰","从普通晶石选一面切磨，避开裂纹与孔洞。",
                new[]{"裂纹朝上","完整晶面","凹孔朝上"}, "切面", "引路晶饰", "Outcrop", .75f,
                new WorkStep("晶面粗磨后仍有细痕，用细砂抛光。",new[]{"粗砂再切","细砂抛光","木屑打底"},"抛光")),
            new("建筑师","营造","西北营地","巡卫补给营地","先划出中央通道，供挑担的巡卫通过。",
                new[]{"封住入口","两侧留通道","交叉占道"}, "放线", "营地工序", "Causeway", .92f,
                new("承重之前先在硬地立稳营地支架。",new[]{"先堆重物","在硬地立架","在松土架空"},"立架"),
                new("支架已稳固，储物应放在两边，留空中路。",new[]{"堆在正中央","靠边留出中路","堵住入口"},"布置储物"),
                new("最后从中路检查，确保挑担的巡卫能穿过。",new[]{"只查立架","沿中路验收","从围栏外验收"},"验收通行")),
            new("驯兽师","驮运","东北驮队场","巡卫驮队补给","先用空驮架牵行，让驮兽适应步子与指令。",
                new[]{"立刻满载催行","空驮牵行","在原地猛拉"}, "练习牵行", "驮运补给", "Supplies", 1.08f,
                new("轻装队可从较短、平缓的林间便道折返。",new[]{"湿滑河滩","林间缓径","陡石阶"},"调度轻装队"),
                new("两边的负重需要一致，起步才不会偏向一侧。",new[]{"只装左侧","两边均分","只装右侧"},"配平货袋"),
                new("重载驮兽须走宽阔缓坡，绕开狭窄弯道。",new[]{"窄岔短坡","宽阔缓坡","陡坡直下"},"调度重载队"))
        };

        internal sealed class WorkStep
        {
            internal readonly string Clue, Action;
            internal readonly string[] Signs;

            internal WorkStep(string clue,string[] signs,string action)
            {
                Clue=clue;
                Signs=signs;
                Action=action;
            }
        }

        internal readonly string Title, Specialty, Site, Order, Product, Prop;
        readonly WorkStep[] operations;
        internal readonly float Scale;
        internal bool Staged => operations.Length>1;
        internal WorkStep Current(TradeBook.Career job) => operations[(operations.Length==4 && job.steps==1 ? 2 : 0)+job.operation];

        Gathering(string title,string specialty,string site,string order,string clue,
            string[] signs,string action,string product,string prop,float scale,params WorkStep[] next)
        {
            Title=title;
            Specialty=specialty;
            Site=site;
            Order=order;
            operations=new WorkStep[1+next.Length];
            operations[0]=new WorkStep(clue,signs,action);
            next.CopyTo(operations,1);
            Product=product;
            Prop=prop;
            Scale=scale;
        }

        internal static int Index(Trade trade) => (int)trade-(int)Trade.Hunter;
        internal static bool IsFieldTrade(Trade trade) => Index(trade)>=0 && Index(trade)<Sites.Length;
        internal static string Directions(int index) => index switch {
            0 => "井西南外侧", 1 => "井西南内侧", 2 => "井东南内侧", 3 => "井东南外侧",
            4 => "北门西侧", 5 => "主路东北侧", 6 => "北门东侧",
            7 => "公会使者西侧", 8 => "铁匠东南侧", 9 => "村庄西北侧", 10 => "村庄东北侧",
            _ => throw new System.ArgumentOutOfRangeException(nameof(index))
        };

        internal int CorrectChoice(TradeBook.Career job) =>
            (System.Array.IndexOf(Sites,this)+job.paid+job.steps+job.operation)%3+1;

        internal string Sign(TradeBook.Career job,int choice)
        {
            var signs=Current(job).Signs;
            return signs[(choice-CorrectChoice(job)+1+signs.Length)%signs.Length];
        }

        internal static Transform[] PlaceSites(Transform spawn)
        {
            var sites=new Transform[Sites.Length];
            Vector3[] offsets={new(-5.325f,0,-3.2f),new(-1.775f,0,-3.2f),new(1.1f,0,-3.2f),new(5.325f,0,-3.2f),
                new(-1.15f,0,7.25f),new(1.85f,0,5.25f),new(1.85f,0,7.75f),
                new(-3.65f,0,3.9f),new(3.4f,0,2.93f),new(-5.05f,0,9.6f),new(4.35f,0,9.65f)};
            for (int i=0;i<sites.Length;i++)
            {
                sites[i]=Sites[i].Place(Sites[i].Site,spawn.parent,spawn.position+offsets[i]);
            }
            return sites;
        }

        internal Transform Place(string name,Transform parent,Vector3 position)
        {
            var site=new GameObject(name).transform;
            site.SetParent(parent,false);
            site.position=position;
            var prop=Object.Instantiate(parent.Find(Prop),site,false);
            prop.localPosition=Vector3.zero;
            prop.localRotation=Quaternion.identity;
            prop.localScale=Vector3.one*Scale;
            foreach (var collider in prop.GetComponentsInChildren<Collider>()) collider.enabled=false;
            return site;
        }
    }
}
