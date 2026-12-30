using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ember.Editor
{
    public static partial class Outpost
    {
        const string JourneyPath=Art+"Resources/ColdEmber.prefab";
        const float Town=-56, Crypt=56;

        // Assemble only the additional areas. The hand-editable Outpost scene stays closed.
        public static void BuildJourney()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            if (!AssetDatabase.IsValidFolder(Art+"Resources"))
                AssetDatabase.CreateFolder(Art.TrimEnd('/'),"Resources");
            palette.Clear();
            foreach (string row in File.ReadAllLines(RigImport.Folder+"Palette.csv"))
            {
                string key=row.Split(',')[0];
                palette.Add(key,AssetDatabase.LoadAssetAtPath<Material>(Art+key+".mat"));
            }
            var trip=Empty("ColdEmber",null).AddComponent<Journey>();
            level=Empty("Outpost gates",trip.transform).transform;
            trip.campExit=Model("RuneGate",level,P(0,-15.86f),0,.66f);
            trip.vaultGate=Model("RuneGate",level,P(0,15.64f),180,.86f);
            Village(trip);
            Dungeon(trip);
            if (!PrefabUtility.SaveAsPrefabAsset(trip.gameObject,JourneyPath)) throw new IOException(JourneyPath);
            AssetDatabase.SaveAssets();
            Verify();
        }

        static BoxCollider Ground(Transform parent,string name,float x,float width,float depth)
        {
            walls.Clear();
            level=Empty(name,parent).transform;
            var floor=level.gameObject.AddComponent<BoxCollider>();
            floor.center=P(x,0,-.25f);
            floor.size=new Vector3(width,.5f,depth);
            foreach (int s in new[]{-1,1})
            {
                Block(P(x+s*(width/2-.38f),0,.8f),new Vector3(.86f,2,depth));
                Block(P(x,s*(depth/2-.38f),.8f),new Vector3(width,2,.86f));
            }
            return floor;
        }

        static void Village(Journey trip)
        {
            Ground(trip.transform,"Hearthvale",Town,19,16);
            Model("Island",level,P(Town,0));
            for (int j=-6;j<=6;j++)
            {
                Model("Path",level,P(Town,j,-.001f),j*37,1.95f);
                for (int i=-1;i<=1;i++)
                    Model("Causeway",level,P(Town+i*.93f,j,.006f),j*31+i*4,.87f);
            }
            foreach (int side in new[]{-1,1})
            {
                for (int i=-8;i<=8;i+=2)
                {
                    Model("Outcrop",level,P(Town+i,side*8.05f,-.27f),i*13,1.82f);
                    if (i%4==0 && i!=0) Model("Rowan",level,P(Town+i,side*8.52f),i*37,1.27f);
                    Model("Oak",level,P(Town+side*9.1f,i),i*23,1.13f);
                }
                Place("Lodge",Town+side*6.75f,-3.2f,side*124,1,4,3);
                Place("Rowan",Town+side*6.71f,1.29f,28,1.06f,.97f,.97f);
                Place("Supplies",Town+side*4.43f,-1.67f,side*16,.83f,.91f,.91f);
                Model("Waymark",level,P(Town+side*2.22f,4.9f),side<0?180:0);
                for (int i=0;i<58;i++)
                {
                    float x=2.16f+i%7*.83f, z=-6.1f+i*2.72f%12;
                    Model(i%3==0?"Wildflower":"Tuft",level,P(Town+x*side,z),i*73,.77f);
                }
            }
            Place("Lodge",Town-4.07f,3.24f,159,1.09f,4,3);
            Place("ColdForge",Town+3.88f,2.45f,197,1.08f,2.89f,2.95f);
            Place("Supplies",Town+5.12f,.47f,-15,.9f,.92f,.92f);
            trip.envoy=Model("Envoy",level,P(Town-2.16f,-.15f),151);
            trip.smith=Model("Smith",level,P(Town+2.32f,-.15f),209);
            foreach (var npc in new[]{trip.envoy,trip.smith})
            {
                var body=npc.gameObject.AddComponent<CapsuleCollider>();
                body.center=Vector3.up*.87f;
                body.height=1.74f;
                body.radius=.39f;
            }
            trip.villageSpawn=Empty("Village well",level).transform;
            trip.villageSpawn.position=P(Town,-3.5f);
            trip.departure=Model("RuneGate",level,P(Town,5.45f),180,.88f);
        }

        static void Dungeon(Journey trip)
        {
            var vault=trip.vault=trip.gameObject.AddComponent<Field>();
            vault.floor=Ground(trip.transform,"Sunken kiln",Crypt,19,35.6f);
            Model("Vault",level,P(Crypt,0));
            foreach (int side in new[]{-1,1})
            {
                for (int j=-16;j<=16;j+=2)
                {
                    Model("Barricade",level,P(Crypt+side*9.24f,j),90,1.34f);
                    if (j%6==0) Model("Pillar",level,P(Crypt+side*9.24f,j),0,1.68f);
                }
                for (int i=-8;i<=8;i+=2)
                    Model("Barricade",level,P(Crypt+i,side*17.63f),0,1.32f);
                foreach (int z in new[]{-9,-2,5,13})
                {
                    float x=Crypt+side*5.72f;
                    Place("Pillar",x,z,0,1.32f,1,1);
                    Model("Hearth",level,P(x,z,2.93f),0,.56f);
                    Motes(level,P(x,z,3.2f),"Fire",true);
                }
                for (int i=0;i<3;i++) Place("Barricade",Crypt+side*(3.76f+i*2.1f),6.35f,0,.96f,2.45f,.74f);
                Place("Pillar",Crypt+side*2.29f,6.35f,0,1.31f,1,1);
                Place("Barricade",Crypt+side*3.98f,-4.26f,side*21,1,2.45f,.78f);
                Place("Outcrop",Crypt+side*4.26f,1.26f,-27,1.33f,1.78f,.98f);
            }
            vault.arrival=Empty("Vault checkpoint",level).transform;
            vault.arrival.position=P(Crypt,-12.36f);
            vault.fire=Model("Hearth",level,P(Crypt-2.17f,-12.9f));
            Block(P(Crypt-2.17f,-12.9f,.58f),new Vector3(1.32f,1.26f,1.32f));
            Motes(vault.fire,Vector3.up*.67f,"Hot",true);
            trip.retreat=Model("RuneGate",level,P(Crypt,-15.86f),0,.66f);
            trip.homeGate=Model("RuneGate",level,P(Crypt,15.64f),180,.86f);
            vault.barriers=walls.ToArray();
            var squad=new List<Raider>();
            Raider Spawn(Raider.Role role,float x,float z,float scale,string weapon=null)
            {
                var f=Unit(role.ToString(),role==Raider.Role.King?"CinderKing":"Hollow",P(Crypt+x,z),scale,false,weapon);
                f.transform.SetParent(level,true);
                var foe=f.GetComponent<Raider>();
                foe.warning.SetParent(level,true);
                foe.role=role;
                squad.Add(foe);
                return foe;
            }
            Spawn(Raider.Role.Scout,-.52f,-5.55f,.94f);
            Spawn(Raider.Role.Archer,1.36f,-.55f,.98f,"Resources/Longbow");
            var shield=Spawn(Raider.Role.Shield,-.92f,2.27f,1.12f);
            var palm=shield.GetComponentsInChildren<Transform>().Single(t=>t.name=="PalmL");
            var guard=Model("TowerShield",palm,Vector3.zero);
            guard.rotation=shield.transform.rotation;
            guard.localScale=Vector3.one*1.12f/palm.lossyScale.x;
            trip.king=Spawn(Raider.Role.King,0,11.64f,1.65f,"SunAxe");
            trip.guards=squad.ToArray();
        }

        static void VerifyJourney(BattleRules rules)
        {
            var trip=AssetDatabase.LoadAssetAtPath<Journey>(JourneyPath);
            Require(trip && trip.departure && trip.villageSpawn && trip.envoy && trip.smith &&
                trip.vaultGate && trip.campExit && trip.retreat && trip.homeGate,"ColdEmber areas and gates");
            var forge=trip.transform.Find("Hearthvale/ColdForge");
            var kit=AssetDatabase.LoadAssetAtPath<GameObject>(RigImport.Folder+"Resources/Forgework.fbx");
            Require(forge && kit && !kit.GetComponentInChildren<Collider>() && rules.levelHealth>0,"repair kit");
            var repair=Object.Instantiate(kit);
            var meshKit=repair.GetComponentInChildren<MeshFilter>().sharedMesh;
            var renderer=repair.GetComponentInChildren<MeshRenderer>();
            var bounds=renderer.bounds;
            Require(meshKit.uv.Length==meshKit.vertexCount && meshKit.normals.All(n=>n.sqrMagnitude>.9f) &&
                meshKit.normals.Length==meshKit.vertexCount && bounds.max.y>3.5f && bounds.max.y<4 &&
                bounds.min.y>0 && bounds.max.z>1.5f,"forge dimensions and normals");
            Require(renderer.sharedMaterials.All(m=>m && AssetDatabase.GetAssetPath(m).StartsWith(Art)) &&
                renderer.sharedMaterials.Any(m=>m.name=="Fire"),"forge palette");
            Debug.Log($"FORGE VERIFIED {bounds} triangles={meshKit.triangles.Length/3}");
            Object.DestroyImmediate(repair);
            Require(trip.guards.Length==4 && trip.guards.Select(e=>e.role).Distinct().Count()==4 &&
                trip.king.role==Raider.Role.King && trip.guards.Count(e=>e.GetComponent<Fighter>().elite)==1,"vault roster");
            Require(trip.vault.fire && trip.vault.arrival && trip.vault.barriers.Length>20,"vault navigation");
            Require(rules.kingHP>0 && rules.shotDelay>0 && rules.eruptionDelay>0 && rules.sweepDelay>0 &&
                rules.blockFactor>0 && rules.blockFactor<1,"vault tuning");
            foreach (var u in trip.GetComponentsInChildren<Fighter>())
            {
                Require(u.body.avatar && u.body.runtimeAnimatorController.animationClips.Length==9,"vault clips "+u.name);
                var hand=u.body.GetComponentsInChildren<Transform>().Single(t=>t.name=="PalmR");
                Require(Vector3.Distance(hand.position,u.weapon.position)<.002f,"vault grip "+u.name);
            }
            foreach (var mesh in trip.GetComponentsInChildren<MeshFilter>(true).Select(m=>m.sharedMesh).Distinct())
                Require(mesh.normals.Length==mesh.vertexCount && mesh.uv.Length==mesh.vertexCount,"vault mesh "+mesh.name);
            Require(trip.GetComponentsInChildren<Renderer>(true).All(r=>r.sharedMaterials.All(m=>m &&
                AssetDatabase.GetAssetPath(m).StartsWith(Art))),"journey palette");
        }
    }
}
