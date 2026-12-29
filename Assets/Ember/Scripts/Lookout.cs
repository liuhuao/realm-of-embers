using Unity.Cinemachine;
using UnityEngine.Rendering;
using System.Linq;
using UnityEngine;

namespace Ember
{
    public sealed class Lookout : MonoBehaviour
    {
        public Camera view;
        public CinemachineCamera rig;
        public CinemachineBrain brain;
        public Transform target;
        public float Heading { get; private set; }
        public float Distance { get; private set; } = 13.2f;
        public Quaternion Yaw => Quaternion.Euler(0,Heading,0);
        Vector3 center, velocity;
        float shake;
        Renderer[] occluders;
        Color daylight;

        public void Bind(Encounter game)
        {
            daylight=view.backgroundColor;
            occluders=game.field.floor.GetComponentsInChildren<MeshRenderer>()
                .Concat(game.Quest.GetComponentsInChildren<MeshRenderer>(true))
                .Where(r=>r.name=="Oak" || r.name=="Rowan" || r.name=="Pillar" || r.name=="Waymark" ||
                    r.name=="Lodge" || r.name=="ColdForge" || r.gameObject==game.Quest.Workshop || r.name=="RuneGate").Cast<Renderer>().ToArray();
        }
        public void Snap(bool underground)
        {
            view.backgroundColor=underground ? new Color32(25,33,48,255) : daylight;
            center = target.position;
            velocity = Vector3.zero;
            Place(0);
        }
        public void Impact(float strength) => shake = strength;

        public void Orbit(float turn, float zoom)
        {
            Heading += turn;
            Distance = Mathf.Clamp(Distance - zoom, 8.7f, 19.7f);
        }

        public Vector3 Aim(Vector2 screen)
        {
            var ray = view.ScreenPointToRay(screen);
            var plane = new Plane(Vector3.up, target.position + Vector3.up * .55f);
            if (!plane.Raycast(ray, out float dist)) return target.forward;
            return Vector3.ProjectOnPlane(ray.GetPoint(dist) - target.position, Vector3.up).normalized;
        }

        void LateUpdate() => Place(Time.deltaTime);
        void Place(float dt)
        {
            if (dt > 0) center = Vector3.SmoothDamp(center,target.position,ref velocity,.073f);
            var rotation = Quaternion.Euler(49f,Heading,0);
            var pivot = center + Vector3.up * .65f + Yaw * Vector3.forward * 1.2f;
            var jitter = shake * Mathf.Sin(Time.unscaledTime * 160f) * (rotation * Vector3.right);
            shake = Mathf.MoveTowards(shake,0,dt*1.38f);
            rig.transform.SetPositionAndRotation(pivot - rotation * Vector3.forward * Distance + jitter, rotation);
            brain.ManualUpdate();
            var ray=new Ray(target.position+Vector3.up*1.15f,-rig.transform.forward);
            foreach (var cover in occluders)
                cover.shadowCastingMode=cover.bounds.IntersectRay(ray,out float d) && d<Distance ?
                    ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }
    }
}
