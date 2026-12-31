using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Ember.Editor
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class Outpost
    {
        const string Art = "Assets/Ember/Generated/";
        const string SceneFile = "Assets/Ember/Scenes/Outpost.unity";
        static readonly Dictionary<string,Material> palette = new();
        static readonly List<BoxCollider> walls = new();
        static Transform level;
        static Vector3 P(float x,float z,float y=0) => new Vector3(x,y,z);
        static Color Tint(string hex)
        {
            if (!ColorUtility.TryParseHtmlString("#"+hex,out var color)) throw new ArgumentException(hex);
            return color;
        }

        static void Palette()
        {
            palette.Clear();
            foreach (string row in File.ReadAllLines(RigImport.Folder+"Palette.csv"))
            {
                var parts=row.Split(',');
                string key=parts[0];
                var path=Art+key+".mat";
                var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!mat)
                {
                    mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    AssetDatabase.CreateAsset(mat,path);
                }
                Color c=Tint(parts[1]);
                mat.SetColor("_BaseColor",c);
                mat.SetFloat("_Smoothness",key=="Silver" || key=="Gold" ? .37f : .08f);
                mat.EnableKeyword("_EMISSION");
                float power=key=="Fire" || key=="Rune" || key=="Hot" ? 1.25f : key=="Sun" ? .36f : .028f;
                mat.SetColor("_EmissionColor",c*power);
                EditorUtility.SetDirty(mat);
                palette.Add(key,mat);
            }
        }

        static GameObject Empty(string name,Transform parent)
        {
            var go=new GameObject(name);
            go.transform.SetParent(parent,false);
            return go;
        }

        static Transform Model(string key,Transform parent,Vector3 pos,float yaw=0,float size=1)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(RigImport.Folder+key+".fbx");
            // Keep the FBX's import-axis rotation on the mesh, separate from world placement.
            var placement=RigImport.Heroes.Contains(key) ? null : Empty(key,parent).transform;
            var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab,placement ? placement : parent);
            if (!placement) placement=obj.transform;
            placement.localPosition=pos;
            placement.localRotation=Quaternion.Euler(0,yaw,0);
            placement.localScale=Vector3.one*size;
            foreach (var renderer in obj.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>palette[m.name]).ToArray();
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
            if (parent==level)
            {
                foreach (Transform tr in obj.GetComponentsInChildren<Transform>())
                    GameObjectUtility.SetStaticEditorFlags(tr.gameObject,StaticEditorFlags.BatchingStatic);
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(obj.transform);
            return placement;
        }

        static BoxCollider Block(Vector3 center,Vector3 size,float rotation=0)
        {
            var go=Empty("Wall",level);
            go.layer=8;
            go.transform.position=center;
            go.transform.rotation=Quaternion.Euler(0,rotation,0);
            var box=go.AddComponent<BoxCollider>();
            box.size=size;
            walls.Add(box);
            return box;
        }

        static void Place(string name,float x,float z,float yaw,float scale,float w,float d)
        {
            Model(name,level,P(x,z),yaw,scale);
            Block(P(x,z,.86f),new Vector3(w*scale,1.9f,d*scale),yaw);
        }

        static ParticleSystem Motes(Transform parent,Vector3 local,string color,bool fire)
        {
            var go=Empty("Embers",parent);
            go.transform.localPosition=local;
            go.transform.localRotation=Quaternion.Euler(-90,0,0);
            var ps=go.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;
            main.startSpeed=fire ? new ParticleSystem.MinMaxCurve(.7f,2.2f) : new ParticleSystem.MinMaxCurve(1.9f,4.8f);
            main.startSize=new ParticleSystem.MinMaxCurve(.027f,.082f);
            main.startLifetime=fire ? 1.07f : .23f;
            main.gravityModifier=fire ? -.04f : .55f;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.playOnAwake=fire;
            var shape=ps.shape;
            shape.shapeType=fire?ParticleSystemShapeType.Cone:ParticleSystemShapeType.Sphere;
            shape.radius=fire?.27f:.16f;
            var emission=ps.emission;
            emission.rateOverTime=fire?21:0;
            var scale=ps.sizeOverLifetime;
            scale.enabled=true;
            scale.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,0));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial=palette[color];
            return ps;
        }

        static void Map(Field map)
        {
            Random.InitState(612);
            walls.Clear();
            level=Empty("Autumn pass",null).transform;
            Model("Island",level,Vector3.zero);
            map.floor=level.gameObject.AddComponent<BoxCollider>();
            map.floor.center=P(0,0,-.25f);
            map.floor.size=new Vector3(23.5f,.50f,35.6f);
            foreach(int s in new[]{-1,1})
            {
                Block(P(11.31f*s,0,.8f),new Vector3(.84f,2,36));
                Block(P(0,17.23f*s,.8f),new Vector3(24,2,.84f));
                for(int i=-18;i<=18;i+=2)
                {
                    Model("Outcrop",level,P(s*Random.Range(11.4f,12.2f),i,-.46f),i*32,Random.Range(1.86f,3.14f));
                    if (i%4==0) Model(i%8==0?"Rowan":"Oak",level,P(12.8f*s,i),i*15,Random.Range(.96f,1.69f));
                }
                for (int i=-12;i<=12;i+=2)
                {
                    Model("Outcrop",level,P(i,s*18,-.32f),i*53,2.2f);
                    if (i%4==0) Model(i%8==0?"Oak":"Rowan",level,P(i,s*19),i*25,1.28f);
                }
                for (int i=0;i<4;i++)
                {
                    float x=s*(3.46f+2.31f*i);
                    Place("Barricade",x,6.4f,0,.96f,2.45f,.74f);
                }
                Place("Pillar",s*2.15f,6.4f,0,1.22f,.96f,.96f);
                Model("Waymark",level,P(2.24f*s,5.75f),s<0?178:0,1.13f);
                Place("Pillar",s*3.8f,-8.4f,0,1,.95f,.95f);
                Model("Waymark",level,P(3.9f*s,-9.06f),s<0?180:0,.91f);
                Place("Pillar",s*5.85f,14.2f,14,1.48f,.97f,.97f);
                Place("Pillar",s*8.37f,9.26f,0,1,.97f,.97f);
                Place("Oak",s*8.67f,-12.8f,33,1.11f,.88f,.88f);
                Place("Rowan",s*7.4f,-6.43f,56,.95f,.82f,.82f);
                Place("Oak",s*8.59f,4.35f,0,1.28f,.78f,.78f);
                Place("Rowan",s*8.45f,15,0,1.08f,.78f,.78f);
            }
            for(int i=0;i<37;i++)
            {
                float z=-15.38f+i*.839f, x=Mathf.Sin(z*.71f)*.366f;
                Model("Path",level,P(x,z,-.002f),i*41,1.72f+Random.value*.29f);
                for(int j=-1;j<=1;j++)
                    if (Random.value>.18f) Model("Causeway",level,P(x+j*.97f,z+Random.Range(-.13f,.13f),Random.Range(0,.01f)),Random.Range(-16f,16f),Random.Range(.55f,.91f));
            }
            for(int i=0;i<22;i++)
            {
                float t=i/21f;
                float x=8.9f*Mathf.Sin(t*Mathf.PI);
                float z=-11.36f+16.72f*t;
                Model("Path",level,P(x,z,-.005f),i*61,1.11f);
                Model("Causeway",level,P(x,z,.004f),i*72,.49f);
            }
            for(int i=0;i<435;i++)
            {
                var p=P(Random.Range(-11f,11f),Random.Range(-17f,17f));
                if (Mathf.Abs(p.x)<1.67f || (p-P(0,12)).sqrMagnitude<20) continue;
                Model(i%4==0?"Wildflower":"Tuft",level,p,i*41,Random.Range(.43f,1.19f));
            }
            for(int i=0;i<39;i++)
            {
                float a=i*2*Mathf.PI/39;
                Model("Causeway",level,P(4.26f*Mathf.Sin(a),12+4.26f*Mathf.Cos(a),.01f),a*Mathf.Rad2Deg,.64f);
            }
            Place("Barricade",-4.81f,-2.1f,19,1.06f,2.45f,.769f);
            Place("Barricade",4.18f,-2.6f,-31,1.1f,2.45f,.769f);
            Place("Outcrop",-6.12f,-9.53f,74,1.72f,1.71f,.97f);
            Place("Outcrop",6.37f,-10.47f,163,1.73f,1.73f,1.14f);
            Place("Supplies",4.97f,-8.81f,-8,1,.922f,.922f);
            Place("Supplies",5.39f,-7.73f,8,.81f,.922f,.922f);
            Place("Supplies",-4.19f,-3.2f,21,1,.86f,.86f);
            Place("Oak",-8.48f,-.74f,19,1.26f,.91f,.91f);
            Place("Rowan",-5.1f,3.42f,0,.98f,.86f,.86f);
            map.fire=Model("Hearth",level,P(-2.17f,-12.9f));
            Block(P(-2.17f,-12.9f,.58f),new Vector3(1.32f,1.26f,1.32f));
            map.arrival=Empty("Checkpoint",level).transform;
            map.arrival.position=P(0,-12.36f);
            Motes(map.fire,Vector3.up*.67f,"Hot",true);
            var light=Empty("Watch fire",level).AddComponent<Light>();
            light.type=LightType.Point;
            light.color=Tint("ff832b");
            light.intensity=7;
            light.range=5.51f;
            light.transform.position=map.fire.position+Vector3.up*1.32f;
            map.barriers=walls.ToArray();
            InstallBridge(map);
        }
        static AnimatorController AnimatorFor(string id)
        {
            var path=Art+id+".controller";
            var ctrl=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            var clips=AssetDatabase.LoadAllAssetsAtPath(RigImport.Folder+id+".fbx").OfType<AnimationClip>().ToList();
            if (!ctrl)
            {
                ctrl=AnimatorController.CreateAnimatorControllerAtPath(path);
                foreach (var state in RigImport.Clips)
                    ctrl.AddMotion(clips.Single(c=>c.name==state));
            }
            return ctrl;
        }

        static Fighter Unit(string name,string kind,Vector3 pos,float size,bool player=false,string weapon=null)
        {
            var go=Empty(name,null);
            var f=go.AddComponent<Fighter>();
            go.transform.position=pos;
            if (!player) go.transform.rotation=Quaternion.Euler(0,180,0);
            f.elite=kind=="Sentinel" || kind=="CinderKing";
            var body=Model(kind,go.transform,Vector3.zero,0,size);
            f.body=body.GetComponent<Animator>();
            f.body.runtimeAnimatorController=AnimatorFor(kind);
            f.body.applyRootMotion=false;
            f.body.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            PrefabUtility.RecordPrefabInstancePropertyModifications(f.body);
            float weaponScale=kind=="Hollow" && weapon==null ? .78f : 1;
            f.weapon=Model(weapon ?? (f.elite?"Maul":"Starblade"),go.transform,Vector3.zero,0,size*weaponScale);
            var bones=body.GetComponentsInChildren<Transform>();
            var palm=bones.Single(t=>t.name=="PalmR");
            var blade=(bones.Single(t=>t.name=="SwordAim").position-palm.position).normalized;
            var up=bones.Single(t=>t.name=="SwordUp").position-palm.position;
            f.weapon.SetPositionAndRotation(palm.position,Quaternion.LookRotation(Vector3.Cross(blade,up),blade));
            PrefabUtility.RecordPrefabInstancePropertyModifications(f.weapon);
            var tip=Empty("Trail",f.weapon);
            tip.transform.localPosition=Vector3.up*1.13f;
            var trail=tip.AddComponent<TrailRenderer>();
            trail.emitting=false;
            trail.time=.125f;
            trail.startWidth=.185f*size;
            trail.endWidth=0;
            trail.minVertexDistance=.037f;
            trail.sharedMaterial=palette[player ? "Rune" : "Fire"];
            trail.shadowCastingMode=ShadowCastingMode.Off;
            f.trail=trail;
            f.sparks=Motes(go.transform,Vector3.up*size,"Hot",false);
            if (player)
            {
                var cc=go.AddComponent<CharacterController>();
                cc.radius=.37f;
                cc.height=1.81f;
                cc.center=Vector3.up*.915f;
                cc.stepOffset=.21f;
                cc.skinWidth=.039f;
            }
            else
            {
                var e=go.AddComponent<Raider>();
                e.warning=Model("StoneRing",null,pos);
                var renderer=e.warning.GetComponentInChildren<Renderer>();
                renderer.sharedMaterial=palette["Fire"];
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                e.warning.gameObject.SetActive(false);
            }
            return f;
        }

        static Lookout View(Transform player)
        {
            var go=Empty("Main Camera",null);
            go.tag="MainCamera";
            var cam=go.AddComponent<Camera>();
            cam.fieldOfView=44;
            cam.farClipPlane=96;
            cam.backgroundColor=Tint("789ea8");
            cam.clearFlags=CameraClearFlags.SolidColor;
            go.AddComponent<AudioListener>();
            var look=go.AddComponent<Lookout>();
            look.view=cam;
            look.target=player;
            look.brain=go.AddComponent<CinemachineBrain>();
            look.brain.UpdateMethod=CinemachineBrain.UpdateMethods.ManualUpdate;
            var rig=Empty("Orbit",null).AddComponent<CinemachineCamera>();
            rig.Lens.FieldOfView=44;
            rig.Lens.FarClipPlane=96;
            rig.Lens.NearClipPlane=.13f;
            look.rig=rig;
            go.transform.rotation=Quaternion.Euler(49,0,0);
            go.transform.position=player.position+Vector3.forward*1.2f+Vector3.up*.65f-go.transform.forward*13.2f;
            rig.transform.SetPositionAndRotation(go.transform.position,go.transform.rotation);
            var sun=Empty("Golden hour",null).AddComponent<Light>();
            sun.type=LightType.Directional;
            sun.color=Tint("ffe5be");
            sun.intensity=1.62f;
            sun.shadows=LightShadows.Soft;
            sun.shadowStrength=.77f;
            sun.transform.rotation=Quaternion.Euler(46,-36,0);
            RenderSettings.sun=sun;
            RenderSettings.skybox=null;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=Tint("bfdaff")*.84f;
            RenderSettings.ambientEquatorColor=Tint("9baec6")*.79f;
            RenderSettings.ambientGroundColor=Tint("a69894")*.71f;
            RenderSettings.fog=true;
            RenderSettings.fogColor=Tint("83a9af");
            RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogStartDistance=17f;
            RenderSettings.fogEndDistance=39;
            return look;
        }

        public static void Assemble()
        {
            Directory.CreateDirectory(Art);
            AssetDatabase.Refresh();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            Palette();
            var system=Empty("Ember Realm",null);
            var game=system.AddComponent<Encounter>();
            game.rules=AssetDatabase.LoadAssetAtPath<BattleRules>(Art+"Outpost.asset");
            if (!game.rules)
            {
                game.rules=ScriptableObject.CreateInstance<BattleRules>();
                AssetDatabase.CreateAsset(game.rules,Art+"Outpost.asset");
            }
            game.field=system.AddComponent<Field>();
            Map(game.field);
            game.player=Unit("Ember Warden","Warden",game.field.arrival.position,1,true);
            var locations=new[]{P(-1,-5.54f),P(1.12f,-4.15f),P(-2.71f,-.46f),P(.08f,1.55f)};
            var enemies=locations.Select((p,i)=>Unit("Scout "+(i+1),"Hollow",p,.94f).GetComponent<Raider>()).ToList();
            enemies.Add(Unit("Outpost Sentinel","Sentinel",P(0,12),1.52f).GetComponent<Raider>());
            game.enemies=enemies.ToArray();
            game.cameraRig=View(game.player.transform);
            game.hud=system.AddComponent<Hud>();
            if (!EditorSceneManager.SaveScene(scene,SceneFile)) throw new IOException(SceneFile);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(SceneFile,true)};
            PlayerSettings.companyName="Ember Workshop";
            PlayerSettings.productName="EmberRealm";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone,"com.emberworkshop.emberrealm");
            AssetDatabase.SaveAssets();
            Debug.Log("OUTPOST scene saved");
            Verify();
        }

        public static void AssembleAndBuild()
        {
            Assemble();
            Package();
        }

        public static void Verify()
        {
            if (EditorSceneManager.GetActiveScene().path!=SceneFile) EditorSceneManager.OpenScene(SceneFile);
            var game=Object.FindAnyObjectByType<Encounter>();
            VerifyJourney(game.rules);
            var ids=game.enemies.Concat(AssetDatabase.LoadAssetAtPath<Journey>(JourneyPath).guards).Select(e=>e.name);
            Require(ids.Distinct().Count()==9,"unique enemy save ids");
            Require(game.enemies.Length==5 && game.enemies.Count(e=>e.GetComponent<Fighter>().elite)==1,"enemy layout");
            var guards=AssetDatabase.LoadAssetAtPath<Journey>(JourneyPath).guards;
            Require(game.enemies.Count(e=>e.role==Raider.Role.Scout && !e.GetComponent<Fighter>().elite)==4 &&
                guards.Length==4 && guards.Select(e=>e.role).Distinct().Count()==4 &&
                game.rules.guildHealth>0 && game.rules.guildAttack>0,"guild bounty targets and rewards");
            foreach (var u in Object.FindObjectsByType<Fighter>())
            {
                Require(u.body.avatar && u.body.runtimeAnimatorController.animationClips.Length==9,"clips "+u.name);
                Require(u.weapon && u.weapon.GetComponentInChildren<Renderer>() && u.trail,"weapon "+u.name);
                Require(u.GetComponentsInChildren<Renderer>().All(r=>r.sharedMaterials.All(m=>m && m.shader)),"materials "+u.name);
                var bones=u.body.GetComponentsInChildren<Transform>();
                Require(bones.Any(t=>t.name=="FootL") && bones.Any(t=>t.name=="FootR"),"feet "+u.name);
                var hand=bones.Single(t=>t.name=="PalmR");
                Require(Vector3.Distance(hand.position,u.weapon.position)<.002f,"grip "+u.name);
            }
            foreach (string name in new[]{"Longbow","Staff","Crown","Visor","Mantle","Cuirass","Greave","Ember","Dew","Loot"})
            {
                var model=AssetDatabase.LoadAssetAtPath<GameObject>(RigImport.Folder+"Resources/"+name+".fbx");
                Require(model && !model.GetComponentInChildren<Collider>(),"gear "+name);
                var mesh=model.GetComponentInChildren<MeshFilter>().sharedMesh;
                Require(mesh.normals.Length==mesh.vertexCount && mesh.bounds.size.magnitude<2.5f,"mesh "+name);
                Require(model.GetComponentInChildren<Renderer>().sharedMaterials.All(m=>m &&
                    AssetDatabase.GetAssetPath(m).StartsWith(Art)),"gear palette "+name);
            }
            Require(game.field.barriers.Length>20 && game.field.fire,"level");
            VerifyBridge(game.field);
            var ground=game.field.floor.transform.Find("Island").GetComponentInChildren<Renderer>().bounds;
            var tree=game.field.floor.transform.Find("Oak").GetComponentInChildren<Renderer>().bounds;
            var sword=game.player.weapon.GetComponentInChildren<Renderer>().bounds;
            Debug.Log($"DIMENSIONS island={ground.size} oak={tree.size} sword={sword.size}");
            Require(ground.size.z>35 && ground.size.x>23 && ground.size.y<4.3f,"ground axes");
            Require(tree.max.y>3 && tree.min.y>-.7f,"tree upright");
            var bladeMesh=game.player.weapon.GetComponentInChildren<MeshFilter>();
            var extent=bladeMesh.sharedMesh.bounds.size;
            var axis=extent.z>extent.y ? Vector3.forward : Vector3.up;
            float alignment=Vector3.Dot(bladeMesh.transform.TransformDirection(axis),game.player.weapon.up);
            Debug.Log($"BLADE mesh={extent} dot={alignment}");
            Require(sword.size.z>1.3f && Mathf.Abs(alignment)>.99f,"blade forward");
            Require(ground.min.z < -17 && ground.max.z > 17,"arena coverage");
            StateTests(game.rules);
            Debug.Log("OUTPOST VERIFIED "+game.enemies.Length+" forest and 4 vault enemies, all rigs, mounts and combat rules");
        }

        static void Require(bool ok,string label)
        {
            if (!ok) throw new InvalidOperationException("FAIL "+label);
        }

        static void StateTests(BattleRules r)
        {
            foreach (float dt in new[]{1/30f,1/60f,1/144f})
            {
                var b=new BladeState(r);
                b.Tick(dt,true,false);
                b.Tick(dt,true,true);
                Require(b.Action==BladeState.Phase.Strike,"startup lock");
                int hits=0;
                for(float t=0;t<.3f;t+=dt)
                {
                    b.Tick(dt,false,false);
                    if(b.HitNow) hits++;
                }
                Require(hits==1,"single hit");
                b.Tick(dt,false,true);
                Require(b.Invulnerable && b.Charges==1,"cancel on recovery");
                for(float t=0;t<.43f;t+=dt) b.Tick(dt,false,false);
                Require(b.Action==BladeState.Phase.Free,"no auto combo");
                b.Tick(dt,true,false);
                Require(b.Cut==1,"manual combo");
                b=new BladeState(r);
                for(int i=0;i<2;i++)
                {
                    b.Tick(dt,false,true);
                    for(float t=0;t<.41f;t+=dt) b.Tick(dt,false,false);
                }
                b.Tick(dt,false,true);
                Require(b.Charges==0 && !b.Invulnerable,"third dodge rejected");
                for(float t=0;t<1.8f;t+=dt) b.Tick(dt,false,false);
                Require(b.Charges==1,"one refill");
            }
        }

        public static void PlayTest()
        {
            Verify();
            EditorApplication.delayCall += () => EditorApplication.delayCall += () => EditorApplication.EnterPlaymode();
        }

        public static void Package()
        {
            Verify();
            var result=BuildPipeline.BuildPlayer(new[]{SceneFile},"Builds/EmberRealm/EmberRealm.exe",
                BuildTarget.StandaloneWindows64,BuildOptions.None);
            if(result.summary.result!=BuildResult.Succeeded)
                throw new Exception(result.summary.result+": "+result.summary.totalErrors+" errors");
            Debug.Log("WINDOWS BUILD PASSED "+result.summary.totalSize+" bytes");
        }
    }
}
