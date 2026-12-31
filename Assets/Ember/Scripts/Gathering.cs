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
                new[]{"盐水与灰粉","清泉与醒叶","树脂与苦根"}, "调制", "清醒剂", "Outcrop", .55f)
        };

        internal readonly string Title, Specialty, Site, Order, Clue, Action, Product, Prop;
        internal readonly string[] Signs;
        internal readonly float Scale;

        Gathering(string title,string specialty,string site,string order,string clue,
            string[] signs,string action,string product,string prop,float scale)
        {
            Title=title;
            Specialty=specialty;
            Site=site;
            Order=order;
            Clue=clue;
            Signs=signs;
            Action=action;
            Product=product;
            Prop=prop;
            Scale=scale;
        }

        internal static int Index(Trade trade) => (int)trade-(int)Trade.Hunter;
        internal static bool IsFieldTrade(Trade trade) => Index(trade)>=0 && Index(trade)<Sites.Length;
        internal static string Directions(int index) => index switch {
            0 => "井西南外侧", 1 => "井西南内侧", 2 => "井东南内侧", 3 => "井东南外侧",
            4 => "北门西侧", 5 => "主路东北侧", 6 => "北门东侧",
            _ => throw new System.ArgumentOutOfRangeException(nameof(index))
        };

        internal int CorrectChoice(TradeBook.Career job) =>
            (System.Array.IndexOf(Sites,this)%3+job.paid+job.steps)%3+1;

        internal string Sign(TradeBook.Career job,int choice) =>
            Signs[(choice-CorrectChoice(job)+1+Signs.Length)%Signs.Length];

        internal static Transform[] PlaceSites(Transform spawn)
        {
            var sites=new Transform[Sites.Length];
            Vector3[] offsets={new(-5.325f,0,-3.2f),new(-1.775f,0,-3.2f),new(1.1f,0,-3.2f),new(5.325f,0,-3.2f),
                new(-1.15f,0,7.25f),new(1.85f,0,5.25f),new(1.85f,0,7.75f)};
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
