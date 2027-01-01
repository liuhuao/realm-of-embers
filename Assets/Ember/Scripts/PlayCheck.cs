using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ember
{
    // Opt-in test run. Inputs go through the same movement, combat and AI steps as manual play.
    public sealed partial class PlayCheck : MonoBehaviour
    {
        Encounter game;
        Fighter hero;
        float start;
        int samples, errors;
        float sampleSeconds;
        bool done;
        static readonly string[] args=Environment.GetCommandLineArgs();
        readonly bool measure=args.Contains("-measure");
        readonly bool guildCheck=args.Contains("-guildCheck");
        int initialQuality;
        readonly System.Collections.Generic.List<float> times=new();
        readonly System.Collections.Generic.List<float> villageTimes=new();

        internal static string SaveFolder() => Path.Combine(Directory.GetCurrentDirectory(),Application.isEditor ? "Logs/PlayChecks" : "PlayChecks",
            args.Contains("-resumeCheck") ? "Resume" : Guid.NewGuid().ToString("N"));

        public void Begin(Encounter owner)
        {
            game=owner;
            hero=game.player;
            initialQuality=QualitySettings.GetQualityLevel();
            if (args.Contains("-lowCheck"))
            {
                QualitySettings.SetQualityLevel(0);
                Debug.Log($"TRIAL QUALITY {initialQuality} -> {QualitySettings.GetQualityLevel()}");
            }
            start=Time.realtimeSinceStartup;
            Application.logMessageReceived+=CountError;
            StartCoroutine(args.Contains("-resumeCheck") ? Resume() :
                args.Contains("-specialtyCheck") ? SpecialtyTrial() :
                args.Contains("-gatherCheck") ? GatheringTrial() :
                args.Contains("-expeditionCheck") ? ExpeditionTrial() :
                args.Contains("-merchantCheck") ? MerchantTrial() :
                args.Contains("-merchantFocusCheck") ? MerchantFocusTrial() :
                args.Contains("-tradeCheck") ? CareerTrial() : Trial());
        }

        void CountError(string message,string stack,LogType kind)
        {
            if (kind==LogType.Error || kind==LogType.Exception || kind==LogType.Assert) errors++;
        }

        void OnDestroy() => Application.logMessageReceived-=CountError;

        void Update()
        {
            if (done) return;
            if (measure && game.Quest.Progress!=Journey.Stage.Offer && !game.Browsing && !game.Paused && !game.AtBoard)
            {
                float ms=Time.unscaledDeltaTime*1000;
                times.Add(ms);
                if (game.Quest.InVillage && !game.AtTrades && !game.AtCommission) villageTimes.Add(ms);
            }
            if (errors>0) Exit(1);
            else if (Time.realtimeSinceStartup-start>(guildCheck || args.Contains("-naturalReturn") ? 240 : 150))
            {
                Debug.LogError($"TRIAL failed: timed out at {hero.Position}, hp={hero.HP}, enemies={game.Living}");
                Exit(1);
            }
        }

        void Exit(int code)
        {
            done=true;
            StopAllCoroutines();
            if (args.Contains("-lowCheck"))
            {
                QualitySettings.SetQualityLevel(initialQuality);
                Debug.Log("TRIAL QUALITY restored "+QualitySettings.GetQualityLevel());
            }
            if (measure)
            {
                ReportTiming("TIMING",times);
                ReportTiming("TIMING VILLAGE",villageTimes);
            }
            Debug.Log($"TRIAL EXIT {code} errors={errors} frames={samples} meanFps={samples/Mathf.Max(.001f,sampleSeconds):F1}");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
#else
            Application.Quit(code);
#endif
        }

        static void ReportTiming(string label,System.Collections.Generic.List<float> frames)
        {
            if (frames.Count==0) return;
            frames.Sort();
            float Percentile(float p) => frames[Mathf.CeilToInt(frames.Count*p)-1];
            Debug.Log($"{label} {Screen.width}x{Screen.height} quality={QualitySettings.GetQualityLevel()} vsync={QualitySettings.vSyncCount} cap={Application.targetFrameRate} n={frames.Count} mean={frames.Average():F3} p50={Percentile(.5f):F3} p95={Percentile(.95f):F3} p99={Percentile(.99f):F3} max={frames.Last():F3} over33={frames.Count(t=>t>33.333f)} ms");
        }

        void Check(bool ok,string text)
        {
            if (!ok) throw new InvalidOperationException($"TRIAL failed: {text} pos={hero.Position} hp={hero.HP} enemies={game.Living}");
            Debug.Log($"TRIAL OK {text} hero {hero.Position} hp={hero.HP}");
        }

        void Frame(Vector3 direction = default, bool attack=false, bool roll=false, bool reset=false, Fighter aim=null,int skill=0)
        {
            game.Step(direction,aim ? (aim.Position-hero.Position).normalized : hero.Forward,true,attack,roll,reset,Time.deltaTime,skill);
            samples++;
            sampleSeconds+=Time.unscaledDeltaTime;
        }

        void Shot(string title)
        {
#if !UNITY_EDITOR
            if (Application.isBatchMode || measure) return;
            var folder=Path.Combine(Directory.GetCurrentDirectory(),"PlayChecks");
            Directory.CreateDirectory(folder);
            var path=Path.Combine(folder,title+".png");
            var cam=game.cameraRig.view;
            bool close=title.StartsWith("detail");
            cam.transform.GetPositionAndRotation(out var position,out var rotation);
            if (close)
            {
                cam.transform.position=hero.Position+hero.transform.TransformDirection(new Vector3(1.9f,1.62f,3.1f));
                cam.transform.LookAt(hero.Position+Vector3.up);
            }
            var hud=game.hud.GetComponentInChildren<Canvas>();
            hud.enabled=!close;
            hud.renderMode=RenderMode.ScreenSpaceCamera;
            hud.worldCamera=cam;
            hud.planeDistance=1;
            Canvas.ForceUpdateCanvases();
            var dest=RenderTexture.GetTemporary(Screen.width,Screen.height,24);
            var previous=RenderTexture.active;
            RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest { destination=dest });
            RenderTexture.active=dest;
            var tex=new Texture2D(dest.width,dest.height,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,dest.width,dest.height),0,0);
            File.WriteAllBytes(path,tex.EncodeToPNG());
            Destroy(tex);
            RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(dest);
            hud.renderMode=RenderMode.ScreenSpaceOverlay;
            hud.enabled=true;
            cam.transform.SetPositionAndRotation(position,rotation);
            Debug.Log("SHOT "+path);
#endif
        }

        IEnumerator Walk(float x,float z)
        {
            float until=game.Now+4;
            var target=new Vector3(x,0,z);
            while (game.Now<until)
            {
                var d=target-hero.Position;
                d.y=0;
                if (d.magnitude<.26f) yield break;
                Frame(d.normalized);
                yield return null;
            }
            Check(false,"blocked on route to "+target);
        }

        IEnumerator Use(Transform spot,float offset=-1.15f)
        {
            yield return Walk(spot.position.x,spot.position.z+offset);
            while (game.Blade.Action!=BladeState.Phase.Free) { Frame(); yield return null; }
            Check(game.Quest.Nearby(hero.Position)==spot,"in reach of "+spot.name);
            game.Interact();
            yield return null;
        }

        IEnumerator Village()
        {
            var trip=game.Quest;
            Check(trip.InVillage && trip.Progress==Journey.Stage.Offer && !trip.HasEmber && game.Living==0,"new commission");
            for (int i=0;i<14;i++) { Frame(); yield return null; }
            Shot("00-village");
            yield return Use(trip.departure);
            Check(trip.InVillage,"departure locked without commission");
            yield return Use(trip.envoy);
            game.Interact();
            Check(trip.Progress==Journey.Stage.Smith && !game.AtBoard,"accepted once, guild locked");
            yield return Use(trip.departure);
            Check(trip.InVillage,"departure needs smith");
            yield return Use(trip.smith);
            Check(trip.Progress==Journey.Stage.Ready,"smith briefing");
            if (heroFirst || guildFirst) yield return Dispatch(heroFirst);
            Shot("00-smith");
            yield return Use(trip.departure);
            Check(trip.Region==Journey.Area.Woods && trip.Progress==Journey.Stage.Seeking,"departed from village");
        }

        IEnumerator Mentor(Transform npc)
        {
            yield return Walk(npc.position.x,npc.position.z-1.15f);
            game.OpenTrades();
            Check(game.AtTrades && game.BesideMentor && game.Page.Smith==(npc==game.Quest.smith),
                "reachable mentor "+npc.name);
            yield return null;
        }

        IEnumerator Train(int hits)
        {
            var post=game.Post.position;
            yield return Walk(post.x+1.56f,post.z);
            var job=game.Trades.adventurer;
            // Face away once to make sure proximity alone never counts as a hit.
            for (int attempt=0;attempt<=hits;attempt++)
            {
                game.Step(Vector3.zero,attempt==0 ? Vector3.right : Vector3.left,false,true,false,false,Time.deltaTime);
                yield return null;
                while (game.Blade.Action!=BladeState.Phase.Free) { Frame(); yield return null; }
                Check(job.steps==attempt && job.Practicing,"practice hits "+attempt);
            }
            Shot("career-target"+hits);
            Frame(Vector3.right,roll:true);
            yield return null;
            while (game.Blade.Action!=BladeState.Phase.Free) { Frame(); yield return null; }
            Check(!job.Practicing && !game.Trades.Drill(true),"dodge completes exactly once");
        }

        IEnumerator CareerTrial()
        {
            yield return null;
            Debug.Log("TRIAL SAVE "+game.Save.PathName);
            var trip=game.Quest;
            var book=game.Trades;
            var smith=book.smith;
            var scout=book.adventurer;
            var model=game.Post.GetComponentInChildren<MeshRenderer>();
            Check(!book.Started && trip.Progress==Journey.Stage.Offer && game.Coins==0,"untrained village start");
            Check(model && model.bounds.size.y>1.7f && model.bounds.size.y<2.1f &&
                Mathf.Abs(model.bounds.min.y)<.06f && game.Post.GetComponent<CapsuleCollider>(),
                "training post collision and bounds "+model.bounds);
            Check(model.sharedMaterials.Length>=5 && model.sharedMaterials.All(m=>m && m.shader &&
                (SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null || m.shader.isSupported)),
                "training post palette "+string.Join(",",model.sharedMaterials.Select(m=>m.name)));
            for (int i=0;i<10;i++) { Frame(); yield return null; }
            Shot("career-village");
            game.OpenTrades();
            game.TradeInput(confirm:true);
            game.TradeInput(equip:true);
            float time=game.Now;
            Frame(Vector3.right);
            game.Interact();
            Check(!game.BesideMentor && !book.Started && game.Now==time && Time.timeScale==0 &&
                book.active==TradeBook.Trade.None,"handbook pauses and blocks remote training");
            game.TradeInput(close:true);
            yield return Mentor(trip.smith);
            Shot("career-mentor");
            game.TradeInput(confirm:true);
            yield return null;
            Snapshot(Journey.Stage.Offer,"Lesson");
            game.TradeInput(confirm:true);
            Check(smith.steps==0 && smith.Remaining==2 && smith.Practicing,"wrong cut consumes nothing");
            game.TradeInput(cut:1);
            yield return null;
            Shot("career-leather");
            game.TradeInput(confirm:true);
            game.TradeInput(confirm:true);
            Check(smith.Learned && smith.Skill==10 && book.active==TradeBook.Trade.Smith && !trip.Rebuilt,
                "smith qualifies at cold forge");
            game.TradeInput(confirm:true);
            yield return null;
            Snapshot(Journey.Stage.Offer,"Order");
            game.TradeInput(close:true);
            yield return Mentor(trip.envoy);
            game.TradeInput(confirm:true);
            Check(!game.AtTrades && scout.Practicing && !book.Drill(true),"drill requires hit before dodge");
            yield return Train(1);
            yield return Mentor(trip.envoy);
            game.TradeInput(confirm:true);
            Check(scout.Learned && smith.Practicing && book.active==TradeBook.Trade.Smith,
                "second apprenticeship preserves active order and specialty");
            game.TradeInput(close:true);
            yield return Mentor(trip.smith);
            foreach (var size in new[]{2,3,1})
            {
                if (size!=1) game.TradeInput(cut:size==3 ? -1 : 1);
                game.TradeInput(confirm:true);
                yield return null;
                if (size==2) Snapshot(Journey.Stage.Offer,"FirstCut");
            }
            Check(smith.stage==TradeBook.Stage.Delivery && smith.used==TradeBook.Trade.Smith &&
                game.Coins==0,"completed work awaits handover");
            game.TradeInput(step:-1);
            game.TradeInput(equip:true);
            game.TradeInput(step:1);
            yield return null;
            Check(book.active==TradeBook.Trade.Adventurer && smith.Extra(book.active)==6,
                "reserved leather blocks second bonus");
            Snapshot(Journey.Stage.Offer,"Finished");
            Shot("career-finished");
            game.TradeInput(confirm:true);
            yield return null;
            Check(game.Coins==30 && smith.Skill==25 && scout.Skill==10 && smith.paid==1,
                "first payout and independent skills");
            Snapshot(Journey.Stage.Offer,"HandedIn");
            Shot("career-paid");
            game.TradeInput(confirm:true);
            Check(game.Coins==30 && smith.steps==0 && smith.Practicing && smith.Cut==3,
                "repeat visit starts new work without duplicate payout");
            game.TradeInput(close:true);
            yield return Mentor(trip.envoy);
            game.TradeInput(confirm:true);
            yield return Train(3);
            yield return Mentor(trip.envoy);
            game.TradeInput(confirm:true);
            yield return null;
            Check(game.Coins==52 && scout.Skill==25 && smith.Skill==25 && !trip.HasEmber &&
                !trip.Rebuilt && trip.Guild.Rank==0 && game.Record.Seconds==0,"escort payout independent of story");
            Snapshot(Journey.Stage.Offer,"BothPaid");
            game.TradeInput(close:true);
            yield return Mentor(trip.smith);
            foreach (var size in new[]{3,1,2})
            {
                if (size!=1) game.TradeInput(cut:size==3 ? -1 : 1);
                game.TradeInput(confirm:true);
            }
            Check(smith.used==TradeBook.Trade.None && smith.Extra(book.active)==4,"new order can use escort");
            game.TradeInput(confirm:true);
            yield return null;
            Check(game.Coins==80 && smith.Skill==40 && scout.Skill==25 && smith.paid==2,
                "second order upgrades smith alone");
            Shot("career-rank");
            game.TradeInput(close:true);
            yield return Mentor(trip.envoy);
            game.TradeInput(close:true);
            game.TogglePause();
            yield return null;
            game.TogglePause();
            game.Interact();
            yield return null;
            Check(trip.Progress==Journey.Stage.Smith && game.Save.Warning==null && game.Coins==80,
                "original commission still available");
            Exit(errors==0 ? 0 : 1);
        }

        IEnumerator Trial()
        {
            yield return null;
            Debug.Log("TRIAL SAVE "+game.Save.PathName);
            if (args.Contains("-bridgeAdventurer"))
            {
                yield return BridgeAdventurer();
                Check(BrokenBridge.Plans(game.Trades).SequenceEqual(new[]{TradeBook.Trade.Adventurer}),"adventurer alone learned before chapter one");
            }
            yield return Village();
            Check(hero.HP==game.rules.health && game.Living==5 && game.CloseToFire,"fresh session");
            for (int i=0;i<14;i++) { Frame(); yield return null; }
            Shot("01-watchfire");
            game.cameraRig.Orbit(45,2);
            Frame();
            yield return null;
            Check(game.cameraRig.Heading==45 && game.cameraRig.Distance<12,"camera rotate and zoom");
            game.cameraRig.Orbit(-45,-2);
            yield return Walk(0,-5.4f);
            float until=game.Now+5;
            int startingEnemyHP=game.enemies.Sum(e=>e.Unit.HP);
            bool landedHit=false;
            while(game.Living==5 && game.Now<until && hero.Alive)
            {
                var e=game.enemies.OrderBy(u=>(u.Unit.Position-hero.Position).sqrMagnitude).First();
                Frame(attack:true,aim:e.Unit);
                if (!landedHit && game.Blade.HitNow && game.enemies.Sum(u=>u.Unit.HP)<startingEnemyHP)
                {
                    landedHit=true;
                    Shot("02-crossing");
                }
                yield return null;
            }
            Check(landedHit,"attack hit reduced enemy health");
            Check(game.Living>1 && game.Living<5,"partial group cleared");
            int left=game.Living;
            until=game.Now+19;
            while (hero.Alive && game.Now<until)
            {
                var e=game.enemies.First(u=>!u.Unit.elite && u.Unit.Alive);
                var d=e.Unit.Position-hero.Position;
                Frame(d.magnitude>1.39f?d.normalized:Vector3.zero);
                yield return null;
            }
            Check(!hero.Alive,"defeat by enemies");
            while (!hero.Alive) { Frame(); yield return null; }
            Check(game.CloseToFire && game.Living==left && game.Blade.Charges==2,"checkpoint preserves kills");
            Snapshot(Journey.Stage.Seeking,"Ground");
            Frame(reset:true);
            yield return null;
            Check(game.Living==5,"manual refresh");
            int weapon=args.Contains("-bow") ? 1 : args.Contains("-staff") ? 2 : 0;
            var bag=game.Bag;
            game.Interact();
            game.Interact();
            bag.Equip(bag.Items[weapon]);
            Check(bag.Items[1].Owned && bag.Items[2].Owned && bag.Weapon==weapon,"camp loot and weapon "+weapon);
            for (int i=0;i<15;i++) { Frame(); yield return null; }
            Check(Vector3.Distance(hero.weapon.position,hero.Palm.position)<.002f,"equipped grip");
            game.TogglePack();
            yield return null;
            Shot("05-pack");
            game.TogglePack();
            Shot("detail-weapon");
            bool clearRoad = args.Contains("-clearRoad") || guildCheck;
            if (clearRoad)
            {
                bool primary=false, posed=false;
                until=game.Now+22;
                while (hero.Alive && game.Living>1 && game.Now<until)
                {
                    var foe=game.enemies.Where(e=>e.Unit.Alive && !e.Unit.elite)
                        .OrderBy(e=>(e.Unit.Position-hero.Position).sqrMagnitude).First().Unit;
                    var gap=foe.Position-hero.Position;
                    float range=weapon==0 ? 2.14f : 5.2f;
                    int skill=game.Remaining(1)<=0 ? 1 : 0;
                    bool attack=gap.magnitude<range && Field.Clear(hero.Position,foe.Position);
                    int hp=foe.HP;
                    Frame(attack ? Vector3.zero : gap.normalized,attack,aim:foe,skill:attack ? skill : 0);
                    if (game.Blade.HitNow && game.Blade.Skill==1 && foe.HP<hp) primary=true;
                    if (!posed && game.Blade.Progress>.35f)
                    {
                        Shot("detail-action");
                        posed=true;
                    }
                    yield return null;
                }
                Check(primary,"primary skill hit");
                Check(hero.Alive && game.Living==1 && game.Elite.Alive,"all soldiers cleared");
                while (game.Blade.Action!=BladeState.Phase.Free) { Frame(); yield return null; }
                foreach (var item in bag.Items.Where(i=>i.Drop).ToArray())
                {
                    if (item.Owned) continue;
                    if (bag.Nearby!=item)
                    {
                        var point=item.Drop.transform.position;
                        yield return Walk(point.x,point.z);
                    }
                    while (bag.Nearby!=null) bag.Collect();
                }
                Check(bag.Items.Count(i=>i.Owned)==7 && !bag.Ember.Owned && !bag.Ember.Drop,"soldier drops exclude forged charm");
                for (int i=3;i<=6;i++) bag.Equip(bag.Items[i]);
                for (int i=0;i<14;i++) { Frame(); yield return null; }
                Shot("detail-armour");
                for (int i=0;i<6;i++) bag.Equip(bag.Items[4]);
                Check(hero.MaxHP==game.rules.health+53 && bag.Attack==0,"swap and remove without stacking");
                bag.Equip(bag.Items[4]);
                bag.Equip(bag.Items[6]);
                Check(hero.MaxHP==game.rules.health && bag.Attack==0,"base stats restored");
                var guard=game.enemies.Single(e=>e.Unit.elite);
                Check(!guard.Engaged,"elite waits for approach");
            }
            else
            {
                yield return Walk(6.2f,-12.5f);
                yield return Walk(9.78f,-11.1f);
                yield return Walk(9.78f,2.54f);
                yield return Walk(5.34f,4.88f);
            }
            yield return Walk(0,5.11f);
            yield return Walk(0,9.62f);
            var elite=game.enemies.Single(e=>e.Unit.elite);
            if (clearRoad)
                Check(elite.Engaged,"main road reaches elite");
            else
                Check(game.Living==5 && hero.Alive && game.enemies.All(e=>e.Unit.elite || !e.Engaged),"bypass to sentinel");
            until=game.Now+4;
            while (!elite.Winding && game.Now<until) { Frame(); yield return null; }
            Check(elite.Winding,"sentinel telegraph");
            int before=hero.HP;

            float evadeAt=game.Now+.16f;
            while (game.Now<evadeAt) { Frame(); yield return null; }
            Shot("03-sentinel");
            Frame(Vector3.right,roll:true);
            Check(game.Blade.Action==BladeState.Phase.Dodge && game.Blade.Invulnerable && game.Blade.Charges==1,"dodge started with invulnerability");
            yield return null;
            while(elite.Winding) { Frame(); yield return null; }
            Check(before==hero.HP && game.Blade.Charges==1,"dodge incoming smash");
            if (clearRoad)
            {
                until=game.Now+5;
                while (!elite.Winding && game.Now<until) { Frame(); yield return null; }
                Check(elite.Winding,"second telegraph");
                float respond=game.Now+.24f;
                while (game.Now<respond) { Frame(); yield return null; }
                var origin=hero.Position;
                int hp=game.Elite.HP;
                Frame(aim:game.Elite,skill:2);
                yield return null;
                until=game.Now+1;
                while (game.Now<until) { Frame(); yield return null; }
                Check(game.Elite.HP<hp && hero.HP==before,"secondary skill hit and defended");
                if (weapon==1) Check(Vector3.Distance(origin,hero.Position)>2,"retreat moved player");
                if (weapon==2) Check(elite.Winding && game.Elite.body.speed==0,"ice delayed smash");
            }
            until=game.Now+18;
            while (game.Elite.Alive && hero.Alive && game.Now<until)
            {
                var delta=game.Elite.Position-hero.Position;
                float range=weapon==0 ? 2.36f : game.Reach-.25f;
                int skill=clearRoad && game.Remaining(1)<=0 ? 1 : 0;
                Frame(delta.magnitude>range-.4f ? delta.normalized : Vector3.zero,delta.magnitude<range,
                    aim:game.Elite,skill:delta.magnitude<range ? skill : 0);
                yield return null;
            }
            int remaining = clearRoad ? 0 : 4;
            Check(!game.Elite.Alive && hero.Alive && game.Living==remaining,
                clearRoad ? "elite defeated after clearing all soldiers" : "elite won without clearing ordinary enemies");
            for (int i=0;i<18;i++) { Frame(); yield return null; }
            if (clearRoad)
            {
                while (game.Blade.Action!=BladeState.Phase.Free) { Frame(); yield return null; }
                var point=bag.Items[7].Drop.transform.position;
                yield return Walk(point.x,point.z);
                bag.Collect();
                bag.Collect();
                bag.Equip(bag.Items[3]);
                bag.Equip(bag.Items[5]);
                bag.Equip(bag.Items[7]);
                bag.Equip(bag.Items[9]);
                Check(bag.Items.Count(i=>i.Owned)==9 && Mathf.Abs(bag.Speed-1.3f)<.001f &&
                    hero.MaxHP==game.rules.health+20 && bag.Attack==9,"nine field items and post combat stats");
                yield return null;
                Shot("detail-kit");
                Shot("04-victory");
            }
            else Shot("04-victory");
            yield return Dungeon(clearRoad);
            if (clearRoad)
            {
                yield return Use(game.Quest.departure);
                Frame(reset:true);
                Check(game.Living==5 && bag.Items.Count(i=>i.Owned)==9 && !bag.Ember.Owned &&
                    bag.Attack==9 && hero.MaxHP==game.rules.health+20 && bag.Weapon==weapon,
                    "refresh preserves gear without duplicate loot");
                yield return Use(game.Quest.campExit,1);
                Check(game.Quest.InVillage && game.Quest.Progress==Journey.Stage.Returned,
                    "returned ember survives outpost refresh and revisit");
            }
            yield return Rebuild(weapon);
            if (guildCheck) yield return Bounties();
            for (int i=0;i<24;i++) { Frame(); yield return null; }
            Exit(errors==0?0:1);
        }

        IEnumerator Dungeon(bool rematch)
        {
            var trip=game.Quest;
            var boss=trip.king;
            float x=trip.vault.arrival.position.x;
            yield return Use(trip.vaultGate);
            Check(trip.InVault && game.Living==4 && game.CloseToFire && !trip.ClaimEmber(),"vault loaded without reward");
            Snapshot(Journey.Stage.Seeking);
            if (rematch)
            {
                yield return Use(trip.retreat,1);
                Check(!game.Elite.Alive && game.CloseToFire && !trip.InVault,"retreat preserves outpost");
                yield return Walk(0,5.2f);
                yield return Use(trip.vaultGate);
            }
            var archer=trip.guards.Single(e=>e.role==Raider.Role.Archer);
            var guard=trip.guards.Single(e=>e.role==Raider.Role.Shield);
            Check(guard.Blocks(guard.Unit.Position+guard.Unit.Forward) &&
                !guard.Blocks(guard.Unit.Position-guard.Unit.Forward),"shield protects front only");
            for (int round=0;round<(rematch ? 2 : 1);round++)
            {
                float until=game.Now+26;
                bool aimed=false, blocked=false;
                while (hero.Alive && game.Living>1 && game.Now<until)
                {
                    var foe=trip.guards.Where(e=>e.Unit.Alive && e!=boss)
                        .OrderBy(e=>(e.Unit.Position-hero.Position).sqrMagnitude).First();
                    if (foe.Blocking && !blocked)
                    {
                        blocked=true;
                        Shot("06-shield");
                    }
                    if (archer.Winding && !aimed)
                    {
                        var center=archer.Unit.Position+archer.Unit.Forward*2;
                        Check(archer.InStrike(center) && !archer.InStrike(center+archer.transform.right),"archer lane can be sidestepped");
                        aimed=true;
                        Shot("06-vault");
                    }
                    float range=game.Bag.Weapon==0 ? 1.98f : 4.3f;
                    var gap=foe.Unit.Position-hero.Position;
                    bool attack=gap.magnitude<range && Field.Clear(hero.Position,foe.Unit.Position);
                    Frame(attack ? Vector3.zero : gap.normalized,attack,aim:foe.Unit,skill:attack && game.Remaining(1)<=0 ? 1 : 0);
                    yield return null;
                }
                Check(game.Living==1 && hero.Alive && !boss.Engaged && boss.Unit.Alive,"vault trio defeated before king");
                Check(blocked && aimed,"shield guard and locked archer shot");
                while (game.Blade.Action!=BladeState.Phase.Free) { Frame(); yield return null; }
                yield return Walk(x,5.23f);
                yield return Walk(x,9.36f);
                until=game.Now+32;
                bool sweep=false, fire=false, dodged=false;
                while (hero.Alive && boss.Unit.Alive && game.Now<until)
                {
                    var gap=boss.Unit.Position-hero.Position;
                    if (boss.Winding)
                    {
                        if (boss.Sweeping && !sweep)
                        {
                            if (guildFirst && round==0)
                            {
                                Check(trip.Mission.Away && !trip.Mission.kingSlain,"expedition pending at boss");
                                trip.TickClock((trip.Mission.DueMs-trip.Mission.elapsedMs+1)/1000f);
                                Check(trip.Progress==Journey.Stage.AtGuild && !trip.HasEmber &&
                                    boss.Unit.Alive && boss.Engaged && game.Coins==54,"guild reserves ember during combat");
                                Check(trip.Objective(game.Elite.Alive,game.Bag).Contains("地牢南门"),"arrival points to the exit while the throne gate is blocked");
                            }
                            Check(boss.InStrike(hero.Position) && !boss.InStrike(boss.Unit.Position-boss.Unit.Forward),
                                "sweep leaves back safe");
                            sweep=true;
                            Shot("07-sweep");
                        }
                        if (!boss.Sweeping && !fire)
                        {
                            Check(boss.InStrike(boss.Mark) && !boss.InStrike(boss.Mark+Vector3.right*(game.rules.eruptionRadius+.1f)),
                                "eruption matches warning");
                            fire=true;
                            Shot("08-eruption");
                        }
                        var direction=boss.Sweeping ? gap.normalized : hero.Position.x>x ? Vector3.left : Vector3.right;
                        Frame(dodged ? Vector3.zero : direction,roll:!dodged);
                        dodged|=game.Blade.Action==BladeState.Phase.Dodge;
                    }
                    else
                    {
                        dodged=false;
                        bool attack=gap.magnitude<(game.Bag.Weapon==0 ? 2.32f : game.Reach-.3f);
                        Frame(attack ? Vector3.zero : gap.normalized,attack,aim:boss.Unit,skill:attack && game.Remaining(1)<=0 ? 1 : 0);
                    }
                    yield return null;
                }
                Check(sweep && fire && hero.Alive && !boss.Unit.Alive,"king sweep, eruption and defeat");
                Check(trip.Progress==(guildFirst ? Journey.Stage.AtGuild : Journey.Stage.Carrying) &&
                    trip.Mission.kingSlain && !trip.ClaimEmber(),"exactly one ember after victory "+(round+1));
                yield return null;
                if (guildFirst)
                {
                    Check(!trip.HasEmber && game.Coins==54,"personal victory leaves guild custody intact");
                    Check(trip.Objective(game.Elite.Alive,game.Bag).Contains("王座后"),"arrival points to the throne gate once it opens");
                    Snapshot(Journey.Stage.AtGuild,"Reserved");
                }
                else if (round==0) Snapshot(Journey.Stage.Carrying);
                if (heroFirst) Check(trip.Mission.state==Expedition.State.HeroFirst &&
                    game.Coins==96 && trip.Mission.Earned==36,"personal victory pays outstanding support");
                Shot(round==0 ? "09-ember" : "09-rematch");
                if (rematch && round==0)
                {
                    yield return Walk(x,5.28f);
                    yield return Walk(x,-12.36f);
                    Frame(reset:true);
                    Check(game.Living==4 && !game.Elite.Alive && trip.HasEmber,"vault refresh preserves ember and outpost");
                    yield return Walk(x,-5.36f);
                    until=game.Now+24;
                    while (hero.Alive && game.Now<until) { Frame(); yield return null; }
                    Check(!hero.Alive,"defeat while carrying ember");
                    while (!hero.Alive) { Frame(); yield return null; }
                    Check(game.CloseToFire && trip.InVault && trip.HasEmber && game.Living==4,
                        "vault checkpoint preserves ember");
                }
            }
            yield return Use(trip.homeGate);
            if (guildFirst)
            {
                yield return Use(trip.envoy);
                game.CommissionInput(confirm:true);
                yield return null;
                Check(!game.AtCommission && game.Coins==54,"collect reserved ember without second pay");
            }
            Check(trip.InVillage && trip.HasEmber && trip.Progress==Journey.Stage.Returned,"returned to village with ember");
            for (int i=0;i<15;i++) { Frame(); yield return null; }
            Shot("10-return");
            Snapshot(Journey.Stage.Returned);
        }

        void Snapshot(Journey.Stage stage,string label=null)
        {
            Check(game.Save.Warning==null && game.Quest.Progress==stage && File.Exists(game.Save.PathName),"checkpoint "+stage);
            if (!Application.isBatchMode && !measure)
                File.Copy(game.Save.PathName,Path.Combine(Path.GetDirectoryName(game.Save.PathName),(label ?? stage.ToString())+".json"));
        }

        IEnumerator Rebuild(int weapon)
        {
            var trip=game.Quest;
            var bag=game.Bag;
            int defeats=game.Record.defeats;
            Check(!trip.Workshop.activeSelf && !bag.Ember.Owned && trip.HasEmber,"cold forge and one ember");
            yield return Use(trip.smith);
            Check(trip.Rebuilt && trip.Workshop.activeSelf && !trip.HasEmber && !bag.Ember.Owned,"fire lit with one ember");
            Snapshot(Journey.Stage.Repaired);
            for (int i=0;i<15;i++) { Frame(); yield return null; }
            Shot("11-rebuilt");
            game.Interact();
            yield return null;
            Snapshot(Journey.Stage.Forged);
            game.Interact();
            if (trip.CanInspect)
            {
                game.TogglePack();
                Check(game.AtCommission && !game.Browsing,"inspection blocks inventory until closed");
                game.CommissionInput(cancel:true);
            }
            Check(bag.Ember.Owned && !bag.WearingEmber && !bag.Ember.Drop && !trip.HasEmber,"forge once without auto equip");
            int attack=bag.Attack;
            game.TogglePack();
            yield return null;
            Shot("12-forged");
            Check(game.Selected==Pack.EmberIndex,"forged charm selected");
            bag.Equip(bag.Items[game.Selected]);
            yield return null;
            Shot("13-equipped");
            game.TogglePack();
            Check(bag.WearingEmber && bag.Attack==attack+Pack.EmberPower && bag.Weapon==weapon,"equipped forge bonus");
            int hp=hero.MaxHP;
            yield return Use(trip.departure);
            Frame(reset:true);
            yield return null;
            Check(game.Living==5 && trip.Rebuilt && !trip.HasEmber && !bag.Ember.Drop,"refresh keeps repaired forge");
            float until=game.Now+7;
            while (hero.Alive && game.Now<until && trip.Progress!=Journey.Stage.Complete)
            {
                var foe=game.Foes.OrderBy(e=>(e.Unit.Position-hero.Position).sqrMagnitude).First().Unit;
                var gap=foe.Position-hero.Position;
                bool attackNow=gap.magnitude<(weapon==0 ? 1.97f : 4.6f);
                Frame(attackNow ? Vector3.zero : gap.normalized,attack:attackNow,aim:foe);
                yield return null;
            }
            int basic=weapon==0 ? game.rules.damage[game.Blade.Cut] : weapon==1 ? game.rules.arrow : game.rules.bolt;
            Check(game.Foes.Any(e=>e.Unit.MaxHP-e.Unit.HP==Mathf.Min(e.Unit.MaxHP,basic+attack+Pack.EmberPower)),
                "rematch applied forged damage "+(basic+attack+Pack.EmberPower));
            Snapshot(Journey.Stage.Complete);
            Check(hero.MaxHP==hp+game.rules.levelHealth &&
                trip.Level==2 && !trip.HasEmber && game.Record.defeats==defeats,"single level reward preserves the defeat record");
            Shot("14-trial");
            var record=game.Record;
            float elapsed=record.Seconds;
            Debug.Log("ROUTE seconds="+elapsed+" "+JsonUtility.ToJson(record));
            game.TogglePause();
            yield return null;
            Shot("15-summary");
            game.TogglePause();
            Frame();
            Check(record.Seconds==elapsed && game.Save.Warning==null,"time frozen on completion");
        }

        IEnumerator FightUntil(int remaining)
        {
            float until=game.Now+26;
            while (hero.Alive && game.Living>remaining && game.Now<until)
            {
                var foe=game.Foes.Where(e=>e.Unit.Alive && e.Unit.elite==(remaining==0))
                    .OrderBy(e=>(e.Unit.Position-hero.Position).sqrMagnitude).First().Unit;
                var gap=foe.Position-hero.Position;
                bool attack=gap.magnitude<(game.Bag.Weapon==0 ? 2.05f : 4.5f) && Field.Clear(hero.Position,foe.Position);
                Frame(attack ? Vector3.zero : gap.normalized,attack,aim:foe,skill:attack && remaining<4 && game.Remaining(1)<=0 ? 1 : 0);
                yield return null;
            }
            Check(hero.Alive && game.Living<=remaining,"guild combat remaining "+remaining);
            while (game.Blade.Action!=BladeState.Phase.Free) { Frame(); yield return null; }
        }

        IEnumerator Bounties()
        {
            var trip=game.Quest;
            var guild=trip.Guild;
            var bag=game.Bag;
            var road=guild.Jobs[0];
            var throne=guild.Jobs[1];
            int hp=hero.MaxHP, attack=bag.Attack;
            string record=JsonUtility.ToJson(game.Record);
            Check(trip.Progress==Journey.Stage.Complete && guild.Rank==0 && guild.Marks.Length==0,
                "main quest kills grant no marks");
            yield return Use(trip.campExit,1);
            yield return Use(trip.envoy);
            float now=game.Now;
            game.Step(Vector3.forward,hero.Forward,false,true,false,false,.5f);
            Check(game.AtBoard && game.Now==now && Time.timeScale==0,"board pauses game");
            Shot("16-board");
            game.BoardInput(1,false,false);
            game.BoardInput(0,false,true);
            Check(!game.AtBoard && guild.Active==null && Time.timeScale==1,"cancel without commitment");
            game.Interact();
            game.BoardInput(0,true,false);
            yield return null;
            Check(guild.Active==road && road.Marks.Count==0,"accepted road contract");
            Snapshot(Journey.Stage.Complete,"Accepted");
            yield return Use(trip.departure);
            Frame(reset:true);
            yield return null;
            yield return FightUntil(4);
            int partial=road.Marks.Count;
            Check(partial>0 && partial<4 && !road.Ready,"partial credit");
            Shot("17-marks");
            Snapshot(Journey.Stage.Complete,"Partial");
            yield return Walk(0,-3);
            float until=game.Now+26;
            while (hero.Alive && game.Now<until) { Frame(); yield return null; }
            Check(!hero.Alive,"defeat on bounty");
            while (!hero.Alive) { Frame(); yield return null; }
            Check(game.CloseToFire && road.Marks.Count==partial,"marks survive defeat");
            Frame(reset:true);
            yield return null;
            Check(game.Living==5 && game.enemies.Count(guild.Wanted)==4-partial,"no repeat credit on refresh");
            yield return Use(trip.campExit,1);
            yield return Use(trip.envoy);
            game.BoardInput(1,true,false);
            yield return null;
            Check(guild.Active==throne && road.Marks.Count==partial && guild.Rank==0,"switch preserves marks");
            Snapshot(Journey.Stage.Complete,"Switched");
            bool throneFirst=bag.Weapon==2;
            if (!throneFirst)
            {
                game.Interact();
                game.BoardInput(-1,true,false);
                yield return null;
            }
            for (int round=1;round<=2;round++)
            {
                var job=guild.Active;
                Check(job==(throneFirst==(round==1) ? throne : road),"selected "+job.Id);
                yield return Use(trip.departure);
                if (job==road)
                {
                    Frame(reset:true);
                    yield return null;
                    yield return FightUntil(1);
                    Check(road.Ready && road.Marks.Count==4 && game.Elite.Alive,"four distinct scouts");
                    yield return Use(trip.campExit,1);
                }
                else
                {
                    yield return FightUntil(1);
                    yield return Walk(0,5.2f);
                    yield return Walk(0,9.5f);
                    yield return FightUntil(0);
                    yield return Use(trip.vaultGate);
                    Check(trip.InVault && game.Living==0 && throne.Marks.Count==0 && trip.Objective(false,bag).Contains("刷新") &&
                        road.Marks.Count==(throneFirst ? partial : 4),"no retroactive or wrong-area credit");
                    Shot("17-refresh");
                    Frame(reset:true);
                    yield return null;
                    yield return FightUntil(1);
                    Check(throne.Marks.Count==2 && !throne.Ready,"archer and shield only");
                    float x=trip.vault.arrival.position.x;
                    yield return Walk(x,5.2f);
                    yield return Walk(x,9.4f);
                    yield return FightUntil(0);
                    Check(throne.Ready && !trip.ClaimEmber(),"king credited without another ember");
                    yield return Use(trip.homeGate);
                }
                Check(trip.InVillage && job.Ready && guild.Rank==round-1,"return before payment");
                Snapshot(Journey.Stage.Complete,"Ready"+round);
                yield return Use(trip.envoy);
                Shot("18-ready"+round);
                game.BoardInput(1,true,false);
                Check(game.AtBoard && guild.Active==job && guild.Rank==round-1,"cannot replace pending payment");
                game.BoardInput(-1,true,false);
                yield return null;
                if (job==road) hp+=game.rules.guildHealth;
                else attack+=game.rules.guildAttack;
                Check(guild.Rank==round && guild.Active==null && job.Delivered && hero.MaxHP==hp && bag.Attack==attack,
                    $"promotion {guild.Title} hp={hp} attack={attack}");
                Snapshot(Journey.Stage.Complete,"Paid"+round);
                Shot("19-rank"+round);
                game.Interact();
                game.BoardInput(System.Array.IndexOf(guild.Jobs,job)-game.Selected,true,false);
                Check(game.AtBoard && guild.Rank==round && guild.Active==null,"duplicate payment blocked");
                yield return null;
                Shot("20-board"+round);
                game.BoardInput(0,false,true);
                if (round==1)
                {
                    game.Interact();
                    game.BoardInput(0,true,false);
                    yield return null;
                }
            }
            bag.Equip(bag.Ember);
            bag.Equip(bag.Ember);
            Check(hero.MaxHP==hp && bag.Attack==attack && trip.Rebuilt && !trip.HasEmber && trip.Level==2 &&
                JsonUtility.ToJson(game.Record)==record,"guild preserves gear, level, forge and trial record");
            yield return Use(trip.departure);
            Frame(reset:true);
            yield return null;
            while (game.Blade.Action!=BladeState.Phase.Free) { Frame(); yield return null; }
            var target=game.enemies.First(e=>!e.Unit.elite).Unit;
            until=game.Now+8;
            while (target.HP==target.MaxHP && game.Now<until)
            {
                var gap=target.Position-hero.Position;
                bool strike=gap.magnitude<(bag.Weapon==0 ? 1.97f : 4.6f);
                Frame(strike ? Vector3.zero : gap.normalized,strike,aim:target);
                yield return null;
            }
            int basic=bag.Weapon==0 ? game.rules.damage[game.Blade.Cut] : bag.Weapon==1 ? game.rules.arrow : game.rules.bolt;
            Check(target.HP==Mathf.Max(0,target.MaxHP-basic-attack) && guild.Rank==2,"guild damage after refresh "+(basic+attack));
        }

        IEnumerator Resume()
        {
            yield return null;
            var trip=game.Quest;
            var bag=game.Bag;
            if (args.Contains("-invalidSave"))
            {
                Check(!game.Save.Loaded && game.Save.Warning!=null && trip.Progress==Journey.Stage.Offer,"unsafe save rejected");
                game.Save.Write();
                Exit(0);
                yield break;
            }
            Check(game.Save.Loaded && (game.Save.Warning!=null)==args.Contains("-backup"),"restored from expected file");
            Check(trip.InVillage || game.CloseToFire,"safe checkpoint");
            Check(trip.Workshop.activeSelf==trip.Rebuilt && bag.Ember.Owned==(trip.Progress>=Journey.Stage.Forged) &&
                bag.Items.All(i=>!i.Owned || !i.Drop),"consistent workshop and drops");
            Check(trip.HasEmber==(trip.Progress==Journey.Stage.Carrying || trip.Progress==Journey.Stage.Returned) &&
                !trip.ClaimEmber(),"no duplicate grant on load");
            Check(trip.Guild.Attack+bag.Items.Where(i=>bag.Equipped(i)==i).Sum(i=>i.Attack)==bag.Attack &&
                hero.MaxHP==game.rules.health+(trip.Level-1)*game.rules.levelHealth+trip.Guild.Health+
                bag.Items.Where(i=>bag.Equipped(i)==i).Sum(i=>i.Health),"recomputed stats");
            Debug.Log($"RESUME {trip.Progress} {trip.Region} weapon={bag.Weapon} attack={bag.Attack} alive={game.Living} time={game.Record.Seconds} rank={trip.Guild.Rank} active={trip.Guild.Current} marks={trip.Guild.Marks.Length}");
            game.Save.Write();
            if (args.Contains("-blockedSave"))
            {
                Check(game.Save.Warning!=null,"write failure shown");
                Exit(0);
                yield break;
            }
            Check(game.Save.Warning==null,"save after reload");
            if (args.Contains("-rebuildCheck"))
            {
                Check(trip.InVillage && trip.Progress==Journey.Stage.Returned,"returned legacy journey is ready for both rebuilds");
                if (BrokenBridge.Plans(game.Trades).Length==0) yield return BridgeAdventurer();
                yield return Rebuild(bag.Weapon);
                Exit(0);
                yield break;
            }
            if (args.Contains("-specialtyCheck"))
            {
                yield return ContractResume();
                Exit(0);
                yield break;
            }
            if (args.Contains("-bridgeCheck"))
            {
                yield return BridgeTrial();
                Exit(0);
                yield break;
            }
            if (args.Contains("-workshopResume"))
            {
                yield return ResumeWorkshop();
                Exit(0);
                yield break;
            }
            if (args.Contains("-haulResume"))
            {
                yield return ResumeHaul();
                Exit(0);
                yield break;
            }
            if (args.Contains("-cropResume"))
            {
                yield return ResumeCrop();
                Exit(0);
                yield break;
            }
            if (args.Contains("-gatherRedeem"))
            {
                yield return RedeemGathering();
                Exit(0);
                yield break;
            }
            if (args.Contains("-missionRedeem"))
            {
                yield return RedeemExpedition();
                Exit(0);
                yield break;
            }
            if (args.Contains("-missionRest"))
            {
                int remaining=game.Living;
                Check(trip.Region==Journey.Area.Woods && remaining>0 && remaining<game.enemies.Length &&
                    trip.Mission.Away,"partial clear before rest");
                game.Interact();
                game.Interact();
                yield return Use(trip.campExit,1);
                yield return Use(trip.envoy);
                game.CommissionInput(rest:true);
                game.CommissionInput(cancel:true);
                yield return Use(trip.departure);
                Check(game.Living==remaining && trip.Progress==Journey.Stage.AtGuild &&
                    game.Save.Warning==null && !trip.HasEmber,"rest preserves defeated enemies and reserved ember");
                Exit(0);
                yield break;
            }
            if (args.Contains("-merchantRedeem"))
            {
                Check(game.Coins==0 && game.Trades.leather==1 &&
                    game.Trades.merchant.stage==TradeBook.Stage.Delivery,"packed order and wallet survive restart");
                yield return DeliverMerchantOrder();
                Check(game.Coins==24 && game.Trades.merchant.paid==1,"merchant payment after reload");
                Exit(0);
                yield break;
            }
            if (args.Contains("-merchantFocusRedeem"))
            {
                var book=game.Trades;
                Check(book.active==TradeBook.Trade.Merchant && book.smith.used==TradeBook.Trade.Smith &&
                    book.smith.Extra(book.active)==6,"material recovery reserves the benefit after reload");
                yield return Mentor(trip.smith);
                game.TradeInput(confirm:true);
                yield return RepairArmor();
                Check(game.Coins==66 && book.smith.bonusCoins==10,"next order uses shipping discount after reload");
                Exit(0);
                yield break;
            }
            if (args.Contains("-tradeRedeem"))
            {
                var book=game.Trades;
                Check(trip.Progress==Journey.Stage.Offer && book.smith.used==TradeBook.Trade.Smith &&
                    book.active==TradeBook.Trade.Adventurer && game.Coins==0,"trade reservation survives restart");
                yield return Mentor(trip.smith);
                game.TradeInput(confirm:true);
                yield return null;
                Check(game.Coins==30 && book.smith.Skill==25 && book.adventurer.Skill==10 &&
                    book.smith.stage==TradeBook.Stage.Qualified,"trade payment after reload");
                game.TradeInput(close:true);
            }
            if (trip.Progress==Journey.Stage.Complete)
            {
                Check(trip.Level==2 && (trip.Mission.smithEnding ? game.Trades.WorkshopQualified :
                    bag.WearingEmber && trip.Mission.kingSlain),"completed kit persists");
                Frame(reset:true);
                yield return null;
                Check((trip.InVillage || game.Living==game.Foes.Length) && trip.Level==2 && trip.Rebuilt && !trip.HasEmber,"post-load refresh");
                if (trip.Guild.Active?.Ready==true)
                {
                    var job=trip.Guild.Active;
                    int rank=trip.Guild.Rank;
                    yield return Use(trip.envoy);
                    game.BoardInput(0,true,false);
                    yield return null;
                    Check(job.Delivered && trip.Guild.Rank==rank+1 && !game.AtBoard && game.Save.Warning==null,
                        "payment after reload");
                }
                if (guildCheck) yield return Bounties();
            }
            Exit(errors==0?0:1);
        }
    }
}
