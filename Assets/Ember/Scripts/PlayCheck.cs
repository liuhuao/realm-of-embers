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
    public sealed class PlayCheck : MonoBehaviour
    {
        Encounter game;
        Fighter hero;
        float start;
        int samples, errors;
        float sampleSeconds;
        bool done;
        public void Begin(Encounter owner)
        {
            game=owner;
            hero=game.player;
            start=Time.realtimeSinceStartup;
            Application.logMessageReceived+=CountError;
            StartCoroutine(Trial());
        }

        void CountError(string message,string stack,LogType kind)
        {
            if (kind==LogType.Error || kind==LogType.Exception || kind==LogType.Assert) errors++;
        }

        void OnDestroy() => Application.logMessageReceived-=CountError;

        void Update()
        {
            if (done) return;
            if (errors>0) Exit(1);
            else if (Time.realtimeSinceStartup-start>150)
            {
                Debug.LogError($"TRIAL failed: timed out at {hero.Position}, hp={hero.HP}, enemies={game.Living}");
                Exit(1);
            }
        }

        void Exit(int code)
        {
            done=true;
            StopAllCoroutines();
            Debug.Log($"TRIAL EXIT {code} errors={errors} frames={samples} meanFps={samples/Mathf.Max(.001f,sampleSeconds):F1}");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
#else
            Application.Quit(code);
#endif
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
            if (Application.isBatchMode) return;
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
            Check(trip.Progress==Journey.Stage.Smith,"accepted once");
            yield return Use(trip.departure);
            Check(trip.InVillage,"departure needs smith");
            yield return Use(trip.smith);
            Check(trip.Progress==Journey.Stage.Ready,"smith briefing");
            Shot("00-smith");
            yield return Use(trip.departure);
            Check(trip.Region==Journey.Area.Woods && trip.Progress==Journey.Stage.Seeking,"departed from village");
        }

        IEnumerator Trial()
        {
            yield return null;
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
            Frame(reset:true);
            yield return null;
            Check(game.Living==5,"manual refresh");
            var args=Environment.GetCommandLineArgs();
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
            bool clearRoad = Environment.GetCommandLineArgs().Contains("-clearRoad");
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
                Check(bag.Items.Count(i=>i.Owned)==8,"collected soldier drops");
                for (int i=3;i<=6;i++) bag.Equip(bag.Items[i]);
                for (int i=0;i<14;i++) { Frame(); yield return null; }
                Shot("detail-armour");
                for (int i=0;i<6;i++) bag.Equip(bag.Items[8]);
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
                Check(bag.Items.All(i=>i.Owned) && Mathf.Abs(bag.Speed-1.3f)<.001f &&
                    hero.MaxHP==game.rules.health+20 && bag.Attack==9,"ten items and post combat stats");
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
                Check(game.Living==5 && bag.Items.All(i=>i.Owned && !i.Drop) &&
                    bag.Attack==9 && hero.MaxHP==game.rules.health+20 && bag.Weapon==weapon,
                    "refresh preserves gear without duplicate loot");
                yield return Use(game.Quest.campExit,1);
                Check(game.Quest.InVillage && game.Quest.Progress==Journey.Stage.Returned,
                    "completed quest survives outpost refresh and revisit");
            }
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
                Check(trip.Progress==Journey.Stage.Carrying && !trip.ClaimEmber(),"exactly one ember after victory "+(round+1));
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
            Check(trip.InVillage && trip.HasEmber && trip.Progress==Journey.Stage.Returned,"returned to village with ember");
            for (int i=0;i<15;i++) { Frame(); yield return null; }
            Shot("10-return");
            yield return Use(trip.smith);
            Check(trip.Progress==Journey.Stage.Returned && trip.HasEmber,"smith does not spend ember");
        }
    }
}
