using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Ember
{
    public sealed class Field : MonoBehaviour
    {
        public const int Walls = 1 << 8;
        public BoxCollider floor;
        public BoxCollider[] barriers;
        public Transform fire, arrival;
        public BrokenBridge bridge;
        NavMeshDataInstance instance;
        NavMeshData data;

        public void Bake()
        {
            var sources = new List<NavMeshBuildSource>();
            void Source(BoxCollider box, int area)
            {
                sources.Add(new NavMeshBuildSource {
                    shape = NavMeshBuildSourceShape.Box,
                    transform = box.transform.localToWorldMatrix * Matrix4x4.Translate(box.center),
                    size = box.size, area = area
                });
            }
            Source(floor,0);
            foreach (var wall in barriers) Source(wall,1);
            var settings = NavMesh.GetSettingsByIndex(0);
            settings.agentRadius = .45f;
            settings.agentHeight = 1.75f;
            settings.agentClimb = .26f;
            data = NavMeshBuilder.BuildNavMeshData(settings,sources,new Bounds(floor.bounds.center,new Vector3(34,10,46)),
                Vector3.zero,Quaternion.identity);
            instance = NavMesh.AddNavMeshData(data);
            if (!instance.valid) throw new System.InvalidOperationException("NavMesh bake failed");
        }

        void OnDestroy()
        {
            if (instance.valid) instance.Remove();
            if (data) Destroy(data);
        }

        public static bool Clear(Vector3 a, Vector3 b) =>
            !Physics.Linecast(a+Vector3.up*.72f,b+Vector3.up*.72f,Walls);
    }
}
