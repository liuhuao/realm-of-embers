using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Ember.Editor
{
    public static partial class Outpost
    {
        public static void BuildBridge()
        {
            var scene=EditorSceneManager.OpenScene(SceneFile);
            var field=Object.FindAnyObjectByType<Encounter>().field;
            if (field.bridge) return;
            Palette();
            InstallBridge(field);
            VerifyBridge(field);
            EditorSceneManager.MarkSceneDirty(scene);
            Require(EditorSceneManager.SaveScene(scene),"save bridge layout");
        }

        static void InstallBridge(Field field)
        {
            var map=field.floor.transform;
            var center=P(-5.77f,6.4f);
            var removedWall=field.barriers.Single(w=>(w.transform.position-center-Vector3.up*.86f).sqrMagnitude<.001f);
            var removedProp=map.Cast<Transform>().Single(t=>t.name=="Barricade" && (t.position-center).sqrMagnitude<.001f);
            var obsolete=map.Cast<Transform>().Where(t=>(t.name=="Wildflower" || t.name=="Tuft") &&
                Mathf.Abs(t.position.x-center.x)<1.25f && Mathf.Abs(t.position.z-center.z)<1.89f).ToArray();

            var bridge=Empty("West bridge",map).AddComponent<BrokenBridge>();
            bridge.transform.position=center;
            Model("BridgeGully",bridge.transform,Vector3.zero);
            bridge.wreckage=Model("BridgeWreckage",bridge.transform,Vector3.zero).gameObject;
            bridge.deck=Model("BridgeDeck",bridge.transform,Vector3.zero).gameObject;
            bridge.southBank=Empty("South bridge bank",bridge.transform).transform;
            bridge.southBank.localPosition=Vector3.back*2.12f;
            bridge.northBank=Empty("North bridge bank",bridge.transform).transform;
            bridge.northBank.localPosition=Vector3.forward*2.12f;

            BoxCollider Collide(Transform parent,string name,Vector3 offset,Vector3 size,bool wall=true)
            {
                var body=Empty(name,parent);
                body.layer=wall ? 8 : 0;
                body.transform.localPosition=offset;
                var collider=body.AddComponent<BoxCollider>();
                collider.size=size;
                return collider;
            }
            var sides=new[]{-1,1}.Select(side=>Collide(bridge.transform,"Gully edge",
                P(side*1.20f,0,.47f),new Vector3(.25f,.95f,3.80f)));
            field.barriers=field.barriers.Where(w=>w!=removedWall).Concat(sides).ToArray();
            foreach (int side in new[]{-1,1})
                Collide(bridge.wreckage.transform,"Broken railing",P(0,side*1.52f,.60f),new Vector3(2.20f,1.24f,.28f));
            var gap=bridge.wreckage.AddComponent<NavMeshObstacle>();
            gap.shape=NavMeshObstacleShape.Box;
            gap.center=P(0,0,.65f);
            gap.size=new Vector3(2.40f,1.30f,3.28f);
            gap.carving=true;
            Collide(bridge.deck.transform,"Deck support",P(0,0,.057f),new Vector3(2.20f,.15f,4.14f),false);

            Object.DestroyImmediate(removedWall.gameObject);
            Object.DestroyImmediate(removedProp.gameObject);
            foreach (var plant in obsolete) Object.DestroyImmediate(plant.gameObject);
            field.bridge=bridge;
            bridge.deck.SetActive(false);
        }

        static void VerifyBridge(Field field)
        {
            var bridge=field.bridge;
            Require(bridge && bridge.southBank && bridge.northBank && bridge.deck && bridge.wreckage &&
                !bridge.deck.activeSelf && bridge.wreckage.activeSelf,"broken west bridge and banks");
            Require(bridge.wreckage.GetComponent<NavMeshObstacle>().carving &&
                bridge.wreckage.GetComponentsInChildren<BoxCollider>().Length==2 &&
                bridge.deck.GetComponentsInChildren<BoxCollider>(true).Length==1,"bridge collision states");
            foreach (var renderer in bridge.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;
                var size=renderer.bounds.size;
                Require(mesh.normals.Length==mesh.vertexCount && Mathf.Abs(renderer.bounds.center.x-bridge.transform.position.x)<.03f &&
                    size.x>1.8f && size.x<3.25f && size.z>3.35f && size.z<5f && size.y<2,"bridge model dimensions and axes");
                Require(renderer.sharedMaterials.All(m=>m && UnityEditor.AssetDatabase.GetAssetPath(m).StartsWith(Art)),"bridge materials");
            }
        }
    }
}
