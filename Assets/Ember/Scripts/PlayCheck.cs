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
            else if (Time.realtimeSinceStartup-start>75)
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

        void Frame(Vector3 direction = default, bool attack=false, bool roll=false, bool reset=false, Fighter aim=null)
        {
            game.Step(direction,aim ? (aim.Position-hero.Position).normalized : hero.Forward,true,attack,roll,reset,Time.deltaTime);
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
            var hud=game.hud.GetComponentInChildren<Canvas>();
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

        IEnumerator Trial()
        {
            yield return null;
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
            if (Environment.GetCommandLineArgs().Contains("-clearRoad"))
            {
                until=game.Now+22;
                while (hero.Alive && game.Living>1 && game.Now<until)
                {
                    var foe=game.enemies.Where(e=>e.Unit.Alive && !e.Unit.elite)
                        .OrderBy(e=>(e.Unit.Position-hero.Position).sqrMagnitude).First().Unit;
                    var gap=foe.Position-hero.Position;
                    Frame(gap.magnitude>1.53f ? gap.normalized : Vector3.zero,gap.magnitude<2.14f,aim:foe);
                    yield return null;
                }
                Check(hero.Alive && game.Living==1 && game.Elite.Alive,"all soldiers cleared");
                var guard=game.enemies.Single(e=>e.Unit.elite);
                Check(!guard.Engaged,"elite waits for approach");
                yield return Walk(0,5.11f);
                yield return Walk(0,9.62f);
                Check(guard.Engaged,"main road reaches elite");
                Exit(errors==0?0:1);
                yield break;
            }
            yield return Walk(6.2f,-12.5f);
            yield return Walk(9.78f,-11.1f);
            yield return Walk(9.78f,2.54f);
            yield return Walk(5.34f,4.88f);
            yield return Walk(0,5.11f);
            yield return Walk(0,9.62f);
            Check(game.Living==5 && hero.Alive && game.enemies.All(e=>e.Unit.elite || !e.Engaged),"bypass to sentinel");
            var elite=game.enemies.Single(e=>e.Unit.elite);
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
            until=game.Now+18;
            while (game.Elite.Alive && hero.Alive && game.Now<until)
            {
                var delta=game.Elite.Position-hero.Position;
                Frame(delta.magnitude>1.93f ? delta.normalized : Vector3.zero,delta.magnitude<2.36f,aim:game.Elite);
                yield return null;
            }
            Check(!game.Elite.Alive && hero.Alive && game.Living==4,"elite won without clearing ordinary enemies");
            for (int i=0;i<18;i++) { Frame(); yield return null; }
            Shot("04-victory");
            for (int i=0;i<24;i++) { Frame(); yield return null; }
            Exit(errors==0?0:1);
        }
    }
}
