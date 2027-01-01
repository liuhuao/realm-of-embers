using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ember
{
    public sealed partial class Hud : MonoBehaviour
    {
        static readonly Color danger = Hex("802d21",.95f), ink = Hex("102630",.94f), ivory = Hex("fff3d6"), amber = Hex("ffd17c"),
            sea = Hex("50dcca"), red = Hex("ff7658"), pale = Hex("cee2dc");
        Encounter game;
        TMP_FontAsset font;
        RectTransform root;
        CanvasGroup world;
        Image health, packPanel;
        TextMeshProUGUI actions, details, totals;
        Image board, selection;
        TextMeshProUGUI badge, boardHint, boardKeys;
        readonly Image[] contracts=new Image[2], seals=new Image[2];
        readonly TextMeshProUGUI[] contractState=new TextMeshProUGUI[2];
        int lastContract=-1;
        readonly TextMeshProUGUI[] rows=new TextMeshProUGUI[10];
        static readonly string[] skills={"回旋斩","架势反击","贯穿箭","后撤射击","火球","冰环"};
        static readonly string[] effects={
            "横扫身边敌人","架势生效时挡下攻击并反击",
            "命中沿途所有敌人","向后滑步并射击",
            "命中后爆炸，波及周围敌人","冻结周围敌人，短暂中断行动"
        };
        readonly Image[] pips = new Image[2];
        TextMeshProUGUI vital, prompt, quest, chapter, region, toast, defeat, menu, rank, warning;
        readonly TextMeshProUGUI[] landmarks=new TextMeshProUGUI[6+Gathering.Sites.Length];
        Image bridgePanel;
        TextMeshProUGUI bridgeTrade, bridgeHint, bridgeFeedback;
        readonly TextMeshProUGUI[] bridgeOptions=new TextMeshProUGUI[3];
        Image noticePanel, interaction, playerMark;
        Image[] tellPlates;
        Image[] bars, fills;
        TextMeshProUGUI[] tells;
        readonly TextMeshProUGUI[] hits = new TextMeshProUGUI[10];
        readonly float[] expiry = new float[10];
        readonly Vector3[] positions = new Vector3[10];
        readonly bool[] bountyHits = new bool[10];
        int next;
        float toastUntil;

        static Color Hex(string rgb, float a=1)
        {
            if (!ColorUtility.TryParseHtmlString("#"+rgb,out var c)) throw new System.ArgumentException(rgb);
            c.a = a;
            return c;
        }

        static RectTransform Rect(Transform parent,string label,Vector2 anchor,float x,float y,float w,float h)
        {
            var r = new GameObject(label,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);
            r.anchorMax = r.anchorMin = anchor;
            r.sizeDelta = new Vector2(w,h);
            r.anchoredPosition = new Vector2(x,y);
            return r;
        }

        Image Box(Transform parent,Vector2 a,float x,float y,float w,float h,Color color)
        {
            var image = Rect(parent,"Plate",a,x,y,w,h).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        TextMeshProUGUI Label(Transform parent,Vector2 a,float x,float y,float w,float h,
            string value,float size,Color color,TextAlignmentOptions align=TextAlignmentOptions.Center)
        {
            var text = Rect(parent,"Legend",a,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = align;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            text.text = value;
            return text;
        }

        public void Bind(Encounter owner)
        {
            game = owner;
            font = TMP_FontAsset.CreateFontAsset("Microsoft YaHei","Regular",56);
            if (!font) font = TMP_FontAsset.CreateFontAsset("SimHei","Regular",56);
            if (!font) font = TMP_Settings.defaultFontAsset;
            var canvas = new GameObject("Outpost HUD",typeof(Canvas),typeof(CanvasScaler));
            canvas.transform.SetParent(transform,false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280,720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var mid = new Vector2(.5f,.5f);
            root=Rect(canvas.transform,"Field HUD",mid,0,0,0,0);
            root.anchorMin=Vector2.zero;
            root.anchorMax=Vector2.one;
            world=root.gameObject.AddComponent<CanvasGroup>();
            var left = Vector2.up;
            var right = Vector2.one;
            var upper = new Vector2(.5f,1);
            var bottom = new Vector2(.5f,0);
            int n=Mathf.Max(game.enemies.Length,game.Quest.guards.Length);
            bars = new Image[n];
            fills = new Image[n];
            tells = new TextMeshProUGUI[n];
            tellPlates = new Image[n];
            for (int i=0;i<n;i++)
            {
                int width=53;
                bars[i] = Box(root,Vector2.zero,0,0,width+4,9,ink);
                fills[i] = Box(bars[i].transform,mid,0,0,width,5,red);
                fills[i].rectTransform.SetPivotAndGrowFromLeft();
                tellPlates[i] = Box(bars[i].transform,mid,0,22,91,27,ink);
                tells[i] = Label(tellPlates[i].transform,mid,0,0,107,27,"",16,ivory);
            }
            for (int i=0;i<hits.Length;i++)
            {
                hits[i] = Label(root,Vector2.zero,0,0,112,35,"",26,ivory);
                hits[i].outlineWidth=.21f;
                hits[i].outlineColor=ink;
            }
            for (int i=0;i<landmarks.Length;i++)
            {
                var sign=Box(root,Vector2.zero,0,0,136,31,ink);
                landmarks[i]=Label(sign.transform,mid,0,0,132,30,"",16,amber);
            }
            playerMark=Box(root,Vector2.zero,0,0,16,16,ink);
            playerMark.rectTransform.localRotation=Quaternion.Euler(0,0,45);
            Box(playerMark.transform,mid,0,0,12,12,sea);
            Box(playerMark.transform,mid,0,0,6,6,ivory);
            Box(root,left,163,-64,278,78,ink);
            Box(root,left,25,-64,3,78,amber);
            var crest=Box(root,left,63,-64,38,38,amber);
            crest.rectTransform.localRotation=Quaternion.Euler(0,0,45);
            Box(crest.transform,mid,0,0,34,34,Hex("19414a"));
            Box(crest.transform,mid,0,0,15,15,sea);
            Box(crest.transform,mid,0,0,6,6,ivory);
            rank=Label(root,left,151,-44,114,27,"",17,ivory,TextAlignmentOptions.Left);
            vital=Label(root,left,239,-44,92,27,"",16,ivory,TextAlignmentOptions.Right);
            Box(root,left,190,-66,192,10,Hex("45525a"));
            health=Box(root,left,190,-66,192,10,sea);
            health.rectTransform.SetPivotAndGrowFromLeft();
            for (int i=0;i<2;i++)
            {
                float x=129+i*77;
                Box(root,left,x,-86,70,5,Hex("43515a"));
                pips[i]=Box(root,left,x,-86,70,5,amber);
                pips[i].rectTransform.SetPivotAndGrowFromLeft();
            }
            Label(root,left,268,-85,45,22,"闪避",13,pale);
            Box(root,right,-173,-74,298,98,ink);
            Box(root,right,-321,-74,3,98,amber);
            chapter=Label(root,right,-169,-46,264,26,"",19,amber,TextAlignmentOptions.Left);
            quest=Label(root,right,-169,-75,264,25,"",16,ivory,TextAlignmentOptions.Left);
            region=Label(root,right,-169,-102,264,24,"",14,sea,TextAlignmentOptions.Left);
            quest.enableAutoSizing=true;
            quest.fontSizeMin=13;
            quest.fontSizeMax=16;
            Box(root,bottom,0,37,826,44,ink);
            Label(root,bottom,0,37,814,36,
                "<color=#FFD17C>WASD</color> 移动     <color=#FFD17C>Shift</color> 冲刺     <color=#FFD17C>左键</color> 攻击     <color=#FFD17C>空格</color> 闪避     <color=#FFD17C>Q E / 中键</color> 旋转     <color=#FFD17C>滚轮</color> 缩放     <color=#FFD17C>Esc</color> 暂停",16,ivory);
            Box(root,bottom,0,82,608,38,ink);
            actions=Label(root,bottom,0,82,600,34,"",17,sea);
            interaction=Box(root,bottom,0,125,356,34,ink);
            prompt=Label(interaction.transform,mid,0,0,350,33,"",16,ivory);
            noticePanel=Box(root,upper,0,-45,464,40,ink);
            toast=Label(noticePanel.transform,mid,0,0,460,39,"",17,amber);
            defeat=Label(root,mid,0,0,570,100,"余烬未熄   /   返回篝火",31,ivory);
            defeat.outlineWidth=.28f;
            defeat.outlineColor=ink;
            var pause = Box(canvas.transform,mid,0,0,510,372,ink);
            Box(pause.transform,mid,0,184,510,4,amber);
            menu=Label(pause.transform,mid,0,0,490,350,"",18,ivory);
            packPanel=Box(canvas.transform,mid,0,0,802,540,Hex("0b212b",.99f));
            var panel=packPanel.transform;
            Box(panel,mid,0,268,802,4,amber);
            Label(panel,mid,-228,220,270,55,"行者背包",30,amber,TextAlignmentOptions.Left);
            totals=Label(panel,mid,138,218,460,42,"",17,sea);
            Box(panel,mid,0,181,730,1,Hex("425760"));
            for (int i=0;i<rows.Length;i++)
                rows[i]=Label(panel,mid,-210,151-i*35,300,34,"",18,ivory,TextAlignmentOptions.Left);
            Box(panel,mid,151,0,416,340,Hex("15333d"));
            details=Label(panel,mid,154,0,362,318,"",17,pale,TextAlignmentOptions.Left);
            Label(panel,mid,0,-224,744,36,"W S   选择                 Enter   装备 / 卸下                 B / Esc   返回",17,amber);
            packPanel.gameObject.SetActive(false);
            BuildBoard(canvas.transform,mid);
            BuildTrades(canvas.transform,mid);
            BuildCommission(canvas.transform,mid);
            BuildBridge(canvas.transform,mid);
            warning=Label(canvas.transform,new Vector2(.5f,1),0,-82,460,32,"",17,amber);
            warning.outlineColor=ink;
            warning.outlineWidth=.32f;
            Notice(game.Save.Loaded ? "已读取旅程   /   "+game.Quest.Objective(game.Elite.Alive,game.Bag) :
                "栖火村    /    F 主线交谈    ·    V 拜师学艺",4);
        }

        void BuildBridge(Transform canvas,Vector2 mid)
        {
            bridgePanel=Box(canvas,mid,0,0,748,404,Hex("0b212b",.99f));
            var panel=bridgePanel.transform;
            Box(panel,mid,0,200,748,4,amber);
            Label(panel,mid,0,150,680,44,"断桥重连",30,amber);
            bridgeTrade=Label(panel,mid,0,98,680,38,"",22,ivory);
            bridgeHint=Label(panel,mid,0,55,680,34,"",17,pale);
            for (int i=0;i<bridgeOptions.Length;i++)
            {
                var option=Box(panel,mid,(i-1)*224,-7,212,54,ink);
                bridgeOptions[i]=Label(option.transform,mid,0,0,208,46,"",18,ivory);
            }
            bridgeFeedback=Label(panel,mid,0,-72,680,36,"",17,sea);
            Box(panel,mid,0,-119,680,1,Hex("425760"));
            Label(panel,mid,0,-154,680,38,"W S  切换职业       A D  选做法       Enter  确认       Esc  返回",17,amber);
            bridgePanel.gameObject.SetActive(false);
        }

        void DrawBridge()
        {
            bridgePanel.gameObject.SetActive(game.AtBridge);
            if (!game.AtBridge) return;
            var plan=game.BridgePlan;
            bridgeTrade.text=game.Trades.Page((int)game.BridgeTrade-1).Title+"   /   "+plan.Task;
            bridgeHint.text=plan.Hint;
            for (int i=0;i<bridgeOptions.Length;i++)
            {
                var label=bridgeOptions[i];
                bool chosen=i==game.BridgeChoice;
                label.text=plan.Options[i];
                label.color=chosen ? amber : pale;
                label.transform.parent.GetComponent<Image>().color=chosen ? Hex("24505a") : ink;
            }
            bridgeFeedback.text=game.WrongBridgeChoice ? "这个做法无法开工，再看看线索。" :
                $"完成本职工序后村民会搭通两岸   ·   铜币 +{BrokenBridge.Reward}";
            bridgeFeedback.color=game.WrongBridgeChoice ? red : sea;
        }

        void BuildBoard(Transform canvas,Vector2 mid)
        {
            board=Box(canvas,mid,0,0,0,0,Hex("06151e",.54f));
            board.rectTransform.anchorMin=Vector2.zero;
            board.rectTransform.anchorMax=Vector2.one;
            var panel=Box(board.transform,mid,0,0,832,460,Hex("0b212b",.99f)).transform;
            Box(panel,mid,0,228,832,4,amber);
            Label(panel,mid,-224,177,304,50,"公会悬赏",30,amber,TextAlignmentOptions.Left);
            badge=Label(panel,mid,138,175,476,36,"",18,sea,TextAlignmentOptions.Right);
            Box(panel,mid,0,136,752,1,Hex("425760"));
            for (int i=0;i<contracts.Length;i++)
            {
                var job=game.Quest.Guild.Jobs[i];
                contracts[i]=Box(panel,mid,0,60-i*126,752,112,ink);
                var row=contracts[i].transform;
                var seal=seals[i]=Box(row,mid,-318,0,48,48,amber);
                seal.rectTransform.localRotation=Quaternion.Euler(0,0,45);
                Box(seal.transform,mid,0,0,43,43,Hex("102630"));
                Label(row,mid,-318,0,56,46,i==0 ? "I" : "II",24,ivory);
                Label(row,mid,-83,19,376,40,job.Title,24,ivory,TextAlignmentOptions.Left);
                Label(row,mid,-83,-20,376,32,job.Goal,17,pale,TextAlignmentOptions.Left);
                contractState[i]=Label(row,mid,222,18,244,38,"",18,amber,TextAlignmentOptions.Right);
                Label(row,mid,222,-20,244,32,job.Reward,17,sea,TextAlignmentOptions.Right);
            }
            selection=Box(panel,mid,-374,60,4,112,amber);
            boardHint=Label(panel,mid,0,-154,752,32,"",17,pale);
            boardKeys=Label(panel,mid,0,-195,752,38,"",18,amber);
            board.gameObject.SetActive(false);
        }

        void DrawBoard()
        {
            board.gameObject.SetActive(game.AtBoard);
            if (!game.AtBoard) { lastContract=-1; return; }
            if (lastContract==game.Selected) return;
            lastContract=game.Selected;
            selection.rectTransform.anchoredPosition=new Vector2(-374,60-game.Selected*126);
            var guild=game.Quest.Guild;
            badge.text=$"{guild.Title}行者     /     已交付  {guild.Rank}/2";
            for (int i=0;i<contracts.Length;i++)
            {
                var job=guild.Jobs[i];
                bool focus=game.Selected==i;
                contracts[i].color=focus ? Hex("24505a") : Hex("15333d");
                seals[i].color=focus ? amber : Hex("54707a");
                string state=job.Delivered ? "已交付" : job.Ready ? "待交付" : guild.Active==job ? "追踪中" :
                    job.Marks.Count>0 ? "已暂停" : guild.CanSelect(job) ? "可接取" : "需先交付";
                contractState[i].text=state+"     "+job.Count;
                contractState[i].color=job.Delivered ? sea : focus ? amber : pale;
            }
            var selected=guild.Jobs[game.Selected];
            string nextRank=guild.Rank==0 ? "铜章" : "银章";
            boardHint.text=guild.Rank==2 ? "两份悬赏均已交付，奖励永久生效。" :
                guild.Active?.Ready==true ? $"交付「{guild.Active.Title}」，晋升{nextRank}行者。" :
                guild.Active!=null ? "切换悬赏会保留进度。仅追踪中的目标计入悬赏，篝火可刷新敌人。" :
                $"交付后晋升{nextRank}行者。接取后击败指定目标，每份奖励限领一次。";
            string action=selected.Ready ? "交付并晋升" : selected==guild.Active ? "继续追踪" :
                guild.Active!=null ? "切换悬赏" : selected.Marks.Count>0 ? "恢复追踪" : "接取悬赏";
            boardKeys.text="W S   选择            "+(guild.CanSelect(selected) ? "Enter   "+action+"            " : "")+"Esc   返回";
        }

        public void Notice(string value,float duration=2.4f)
        {
            toast.text=value;
            toastUntil=game.Now+duration;
        }

        public void Damage(Fighter unit,int damage,bool bountyTarget=false)
        {
            int i=next++ % hits.Length;
            hits[i].SetText("-{0}",damage);
            hits[i].color = unit == game.player ? red : amber;
            bountyHits[i]=bountyTarget;
            positions[i] = unit.Position + Vector3.up*(unit.elite ? 3.45f : 2.12f);
            expiry[i] = game.Now + .58f;
        }

        string Cooldown(int slot)
        {
            float left=game.Remaining(slot);
            return left>0 ? $" {left:0.0}s" : "";
        }

        void DrawPack()
        {
            var bag=game.Bag;
            int w=bag.Weapon;
            actions.text=$"{bag.Items[w].Name}       右键  {skills[2*w]}{Cooldown(1)}       C  {skills[2*w+1]}{Cooldown(2)}       B  背包";
            packPanel.gameObject.SetActive(game.Browsing);
            if (!game.Browsing) return;
            totals.text=$"攻击 +{bag.Attack}      生命上限 {game.player.MaxHP}      步速 {game.rules.walk+bag.Speed:0.0} m/s";
            int index=game.Selected;
            for (int i=0;i<rows.Length;i++)
            {
                var gear=bag.Items[i];
                rows[i].color=i==index ? amber : gear.Owned ? ivory : Hex("91a7ab");
                string state=bag.Equipped(gear)==gear ? "已装备" : gear.Owned ? "背包中" : gear==bag.Ember ? "待锻造" : "未拾取";
                rows[i].text=$"{(i==index ? ">" : " ")}   {gear.Name}     {state}";
            }
            var item=bag.Items[index];
            var current=bag.Equipped(item);
            string info=index<3 ?
                $"右键   {skills[2*index]}\n{effects[2*index]}\n\nC   {skills[2*index+1]}\n{effects[2*index+1]}" :
                $"{item.Stats}\n\n同部位装备\n"+(current==null ? "空" : current.Name+"\n"+current.Stats);
            string hint=item.Owned ? "" : index<3 ? "篝火旁按 F 拾取" : index==7 || index==9 ? "击败余烬卫士后拾取" : "击败石道斥候后拾取";
            if (item==current && index>=3) info=item.Stats+"\n\n已穿戴此装备，再按 Enter 卸下";
            if (item==bag.Ember) hint=!item.Owned ? "修复村里的铁匠铺后锻造" :
                bag.WearingEmber ? "锻造饰品   /   每次命中增加伤害" :
                current==null ? "按 Enter 装备" : "按 Enter 装备，将替换当前饰品";
            details.text=$"<size=26><color=#FFD17C>{item.Name}</color></size>\n\n{info}\n\n<color=#50DCCA>{hint}</color>";
        }

        string CareerDirections(TradeBook.Career job)
        {
            if (job.Practicing && job.Gathers)
                return $"{Gathering.Directions(Gathering.Index(job.trade))} · {job.Work.Site}   F 开工";
            if (job.Practicing && !job.Smith && !job.Merchant)
                return "公会使者南侧 · 木靶演练";
            string location=job.Merchant && job.stage!=TradeBook.Stage.Delivery ? "井东南行商" :
                job.Smith ? "村东铁匠" : "村西公会使者";
            string action=job.stage==TradeBook.Stage.Report ? "回报" :
                job.stage==TradeBook.Stage.Delivery ? "交付" : "继续工序";
            return $"{job.Title} · {location}   V {action}";
        }

        void DrawJourney(Camera cam,Vector2 size)
        {
            var trip=game.Quest;
            rank.text=$"行者  ·  {trip.Level} 级";
            chapter.text=trip.HasEmber ? "冷炉余光     /     火种 × 1" : trip.Rebuilt ? "冷炉余光     /     炉火重燃" : "冷炉余光";
            quest.text=trip.Objective(game.Elite.Alive,game.Bag);
            region.text=trip.InVillage ? "栖火村   ·   F 主线    V 百业手册" : trip.InVault ?
                "沉炉地牢   ·   击杀守军恢复生命" : "林间哨所   ·   右侧林缘可绕行";
            var mission=trip.Mission;
            if (mission.Away)
                region.text=trip.InVillage ? mission.supported ? "支援已送达   ·   可找使者休息" : "交付补给可支援远征   ·   可找使者休息" :
                    $"远征中   ·   预计归队  {mission.Arrival}";
            if (trip.Progress==Journey.Stage.AtGuild) chapter.text="冷炉余光     /     公会保管";
            if (trip.Progress==Journey.Stage.Complete)
            {
                var guild=trip.Guild;
                var job=guild.Active;
                rank.text=$"{guild.Title}  ·  {trip.Level} 级";
                chapter.text=job==null ? $"公会悬赏    /    已交付 {guild.Rank}/2" : $"{job.Title}    /    {job.Count}";
                region.text=job==null ? "冷炉余光已完成   ·   Esc 查看记录" :
                    job.Ready ? "待交付   ·   "+job.Reward : "追踪中   ·   "+job.Reward;
                if (job==null && trip.CanRepairBridge)
                {
                    chapter.text="断桥重连   /   待修复";
                    quest.text=trip.InVillage ? "从北门前往哨所西侧" : trip.InVault ?
                        "从南门返回哨所，找西侧断桥" : "沿石道左侧林缘找断桥";
                    region.text=trip.InVillage ? "栖火村   ·   使者处可接悬赏" : trip.InVault ? "沉炉地牢" : "林间哨所";
                }
                else if (job==null && trip.Region==Journey.Area.Woods && trip.Bridge.Open)
                    region.text="林间哨所   ·   西侧桥面已通行";
            }
            if (trip.InVillage && trip.Progress!=Journey.Stage.AtGuild && game.GuideCareer is { } career)
                region.text=CareerDirections(career);
            void Sign(int index,Transform spot,string label,float height)
            {
                var text=landmarks[index];
                var panel=(RectTransform)text.transform.parent;
                var p=cam.WorldToViewportPoint(spot.position+Vector3.up*height);
                var point=new Vector2(p.x*size.x,p.y*size.y);
                bool visible=p.z>0 && point.x>68 && point.x<size.x-68 && point.y>162 &&
                    point.y<size.y-22 && (point.y<size.y-146 || point.x>380 && point.x<size.x-400 &&
                    (!noticePanel.gameObject.activeSelf || point.y<size.y-87));
                panel.gameObject.SetActive(visible);
                if (!visible) return;
                panel.anchoredPosition=point;
                text.text=label;
            }
            var drill=game.Trades.adventurer;
            if (trip.InVillage && drill.Practicing)
                Sign(3,game.Post,drill.steps==drill.Goal ? "空格   闪避" : $"木靶  ·  {drill.steps}/{drill.Goal}",2.12f);
            else landmarks[3].transform.parent.gameObject.SetActive(false);
            if (trip.InVillage)
            {
                Sign(0,trip.envoy,trip.Progress==Journey.Stage.Offer ? "公会使者  ·  委托" :
                    trip.Progress==Journey.Stage.AtGuild ? "公会使者  ·  火种" :
                    trip.CanDispatch ? "公会使者  ·  远征" :
                    trip.Progress==Journey.Stage.Complete ? "公会使者  ·  悬赏" : "公会使者",2.46f);
                Sign(1,trip.smith,trip.Rebuilt ? "铁匠  ·  开炉" : trip.HasEmber ? "铁匠  ·  修复" : "铁匠  ·  冷炉",2.27f);
                Sign(2,trip.departure,"林间哨所",2.12f);
                Sign(4,trip.merchant,"行商  ·  寄售",2.32f);
            }
            else
            {
                Sign(0,trip.InVault ? trip.retreat : trip.campExit,trip.InVault ? "返回哨所" : "栖火村",1.86f);
                if (trip.InVault ? trip.king.Unit.Alive : game.Elite.Alive)
                    landmarks[1].transform.parent.gameObject.SetActive(false);
                else Sign(1,trip.InVault ? trip.homeGate : trip.vaultGate,trip.InVault ? "回到栖火村" : "沉炉地牢",2.3f);
                landmarks[2].transform.parent.gameObject.SetActive(false);
                landmarks[4].transform.parent.gameObject.SetActive(false);
            }
            var spot=trip.Nearby(game.player.Position);
            int bridgeSign=landmarks.Length-1;
            if (trip.Region==Journey.Area.Woods)
            {
                var bridge=trip.Bridge;
                var bank=game.player.Position.z<bridge.transform.position.z ? bridge.southBank : bridge.northBank;
                Sign(bridgeSign,bank,bridge.Open ? "西侧近路" : "西侧断桥",1.42f);
            }
            else landmarks[bridgeSign].transform.parent.gameObject.SetActive(false);
            for (int i=0;i<trip.Worksites.Length;i++)
            {
                var site=i==0 && trip.Region==Journey.Area.Woods ? trip.HunterBranch : trip.Worksites[i];
                var job=game.Trades.gathering[i];
                if ((trip.InVillage || site==trip.HunterBranch) && (spot==site || job.Practicing))
                {
                    string label=i==0 && job.Practicing ? $"猎径标记  {job.steps}/{job.Goal}" : site.name;
                    if (job.Farms && game.Trades.cropReadyMs!=0)
                        label=trip.Mission.elapsedMs>=game.Trades.cropReadyMs ? "苗圃  ·  可收获" : "苗圃  ·  生长中";
                    if (job.Trains && game.Trades.haulReadyMs!=0)
                        label=trip.Mission.elapsedMs>=game.Trades.haulReadyMs ? "驮队场  ·  可接收" : "驮队场  ·  在途";
                    Sign(i+5,site,label,1.55f);
                }
                else landmarks[i+5].transform.parent.gameObject.SetActive(false);
            }
            var drop=game.Bag.Nearby;
            interaction.gameObject.SetActive(game.player.Alive && (drop!=null || spot || game.CloseToFire));
            prompt.text=drop!=null ? "[ F ]   拾取 "+drop.Name : spot ? "[ F ]   "+trip.Prompt(spot,game.Elite.Alive) :
                game.CloseToFire ? "[ R ]   篝火重燃   ·   刷新本区敌人" : "";
            if (trip.InVillage && (spot==trip.envoy || spot==trip.smith))
                prompt.text+=spot==trip.envoy ? "      [ V ] 职业委托" : "      [ V ] 铁匠";
            if (spot==trip.merchant) prompt.text+="      [ V ] 商人";
        }

        void LateUpdate()
        {
            if (!root) return;
            world.alpha=game.Browsing || game.Paused || game.AtBoard || game.AtTrades || game.AtCommission || game.AtBridge ? 0 : 1;
            DrawCommission();
            DrawBridge();
            DrawTrades();
            DrawBoard();
            DrawPack();
            var hero = game.player;
            float hp=(float)hero.HP/hero.MaxHP;
            health.rectTransform.localScale=new Vector3(hp,1,1);
            health.color=hp <= .3f ? red : sea;
            vital.SetText("{0} / {1}",hero.HP,hero.MaxHP);
            menu.transform.parent.gameObject.SetActive(game.Paused);
            warning.enabled=game.Save.Warning!=null;
            if (warning.enabled) warning.text=game.Save.Warning;
            if (game.Paused)
            {
                var record=game.Record;
                var mission=game.Quest.Mission;
                string ending=game.Quest.Progress!=Journey.Stage.Complete ? "尚未结章" :
                    mission.smithEnding ? "热锻交货" : "实战试用";
                string expedition=mission.Away ? $"远征还需 {mission.Remaining} 分" :
                    mission.Earned>0 ? $"远征收入 {mission.Earned} 铜币" : "未派遣远征";
                string status=game.Quest.Progress==Journey.Stage.Offer && !game.Trades.Started ? "尚未接取委托" :
                    game.Save.Warning!=null ? "请检查存档提示" : "已保存   /   下次从本区域安全点继续";
                menu.text=$"<size=30><color=#FFD17C>旅途暂停</color></size>\n\n冷炉余光     {record.Duration}     败退 {record.defeats} 次\n"+
                    $"最近败退    {record.lastDefeat}\n{record.Longest}\n\n{mission.Clock}     {expedition}\n"+
                    $"{ending}     ·     灰烬王个人首胜    {(mission.kingSlain ? "已达成" : "未达成")}\n\n"+
                    $"<color=#50DCCA>{status}</color>\n\nEsc   继续冒险          Q   退出游戏";
            }
            defeat.enabled=!hero.Alive;
            noticePanel.gameObject.SetActive(game.Now < toastUntil && hero.Alive);
            for (int i=0;i<2;i++)
            {
                float amount = i < game.Blade.Charges ? 1 : i == game.Blade.Charges ? game.Blade.Recharge/game.rules.recharge : 0;
                pips[i].rectTransform.localScale = new Vector3(amount,1,1);
            }
            var cam=game.cameraRig.view;
            var scale=root.rect.size;
            DrawJourney(cam,scale);
            var foes=game.Foes;
            var king=game.Quest.king;
            bool duel=game.Quest.InVault && king.Engaged && hero.Alive;
            playerMark.gameObject.SetActive(duel);
            if (duel)
            {
                var point=cam.WorldToViewportPoint(hero.Position+Vector3.up*2.19f);
                playerMark.rectTransform.anchoredPosition=new Vector2(point.x*scale.x,point.y*scale.y);
            }
            for (int i=0;i<bars.Length;i++)
            {
                if (i>=foes.Length)
                {
                    bars[i].gameObject.SetActive(false);
                    continue;
                }
                var e=foes[i];
                var u=e.Unit;
                bool boss=duel && e==king;
                float width=boss ? 354 : u.elite ? 136 : 53;
                bars[i].rectTransform.sizeDelta=new Vector2(width+4,9);
                fills[i].rectTransform.sizeDelta=new Vector2(width,5);
                fills[i].rectTransform.anchoredPosition=Vector2.left*width*.5f;
                var p=cam.WorldToViewportPoint(u.Position+Vector3.up*(e.role==Raider.Role.King?3.88f:u.elite?3.37f:2.25f));
                bars[i].gameObject.SetActive(boss || u.Alive && p.z>0 && p.x>0 && p.x<1 && p.y<1 && p.y>0);
                float x=Mathf.Clamp(p.x*scale.x,52,scale.x-52);
                float margin=x<355 || x>scale.x-375 ? 166 : noticePanel.gameObject.activeSelf ? 107 : 48;
                bars[i].rectTransform.anchoredPosition=boss ? new Vector2(scale.x*.5f,scale.y-(noticePanel.gameObject.activeSelf ? 122 : 62)) :
                    new Vector2(x,Mathf.Min(p.y*scale.y,scale.y-margin));
                fills[i].rectTransform.localScale=new Vector3((float)u.HP/u.MaxHP,1,1);
                bool wanted=game.Quest.Guild.Wanted(e) && !e.Winding && !e.Frozen;
                tellPlates[i].gameObject.SetActive(wanted || e.Tell.Length>0);
                tellPlates[i].rectTransform.sizeDelta=new Vector2(boss ? width+4 : wanted && e.Blocking ? 124 : 91,27);
                tellPlates[i].color=e.Frozen ? Hex("1a6371") : e.Winding ? danger : ink;
                tells[i].color=wanted ? amber : ivory;
                tells[i].text=wanted ? e.role switch {
                    Raider.Role.Archer => "悬赏·射手", Raider.Role.Shield => e.Blocking ? "悬赏·正面格挡" : "悬赏·盾卫",
                    Raider.Role.King => "悬赏·灰烬王", _ => "悬赏·斥候"
                } :
                    boss && (e.Winding || e.Frozen) ? "灰烬王     /     "+e.Tell : e.Tell;
            }
            for (int i=0;i<hits.Length;i++)
            {
                float remaining=expiry[i]-game.Now;
                hits[i].enabled=remaining>0;
                if (remaining<=0) continue;
                var p=cam.WorldToViewportPoint(positions[i]);
                float x=p.x*scale.x;
                if (bountyHits[i]) x+=x>scale.x-138 ? -94 : 94;
                hits[i].rectTransform.anchoredPosition=new Vector2(x,p.y*scale.y+(.58f-remaining)*94);
                hits[i].alpha=Mathf.Clamp01(remaining*6);
            }
        }
    }

    static class HudAnchor
    {
        public static void SetPivotAndGrowFromLeft(this RectTransform rect)
        {
            rect.pivot=new Vector2(0,.5f);
            rect.anchoredPosition-=Vector2.right*rect.sizeDelta.x*.5f;
        }
    }
}
