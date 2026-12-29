using System.Linq;
using UnityEngine;

namespace Ember
{
    public sealed class Fighter : MonoBehaviour
    {
        public Animator body;
        public Transform weapon;
        public TrailRenderer trail;
        public ParticleSystem sparks;
        public bool elite;
        public int HP { get; private set; }
        public int MaxHP { get; private set; }
        public bool Alive => HP > 0;
        public Vector3 Position => transform.position;
        public Vector3 Forward => transform.forward;
        public Vector3 Home { get; private set; }
        public string Motion { get; private set; }
        public Transform Palm { get; private set; }
        Transform aim, up, arm, elbow, offArm, offElbow, offPalm;
        public float Draw { get; set; }
        public int WeaponType { get; set; }
        Renderer[] skins;
        Quaternion facing;
        MaterialPropertyBlock pulse;
        float flash;

        public void Bind(int hp)
        {
            pulse = new MaterialPropertyBlock();
            Home = Position;
            facing = transform.rotation;
            MaxHP = hp;
            var bones = body.GetComponentsInChildren<Transform>();
            Palm = bones.Single(t => t.name == "PalmR");
            arm = bones.Single(t=>t.name=="ArmR");
            elbow = bones.Single(t=>t.name=="ElbowR");
            offPalm = bones.Single(t=>t.name=="PalmL");
            offArm = bones.Single(t=>t.name=="ArmL");
            offElbow = bones.Single(t=>t.name=="ElbowL");
            aim = bones.Single(t => t.name == "SwordAim");
            up = bones.Single(t => t.name == "SwordUp");
            skins = body.GetComponentsInChildren<Renderer>();
            ResetBody();
        }

        int missingHealth;

        public void SetHealthLimit(int value)
        {
            MaxHP = value;
            HP = Mathf.Max(1,value-missingHealth);
        }

        public void Heal(int amount)
        {
            if (!Alive) return;
            missingHealth = Mathf.Max(0, missingHealth-amount);
            HP = Mathf.Max(1, MaxHP-missingHealth);
        }

        public void ResetBody()
        {
            gameObject.SetActive(true);
            transform.SetPositionAndRotation(Home, facing);
            missingHealth = 0;
            HP = MaxHP;
            Draw = 0;
            trail.emitting = false;
            trail.Clear();
            flash = 0;
            foreach (var r in skins) r.SetPropertyBlock(null);
            Play("Idle", 1, true);
        }

        public void Face(Vector3 direction)
        {
            direction.y = 0;
            if (direction.sqrMagnitude > .0001f) transform.rotation = Quaternion.LookRotation(direction);
        }

        public void Play(string state, float rate = 1f, bool restart = false)
        {
            body.speed = rate;
            if (!restart && Motion == state) return;
            Motion = state;
            body.CrossFadeInFixedTime(state, state == "Idle" ? .095f : .046f, 0, 0);
        }

        public void Hurt(int amount)
        {
            if (!Alive) return;
            missingHealth += amount;
            HP = Mathf.Max(0, HP - amount);
            pulse.SetColor("_EmissionColor", new Color(1.75f,.51f,.12f));
            foreach (var r in skins) r.SetPropertyBlock(pulse);
            sparks.Emit(16);
            flash = .095f;
            if (!Alive)
            {
                trail.emitting = false;
                Play("Fall");
            }
        }

        internal void RestoreDefeat() => HP=0;

        void LateUpdate()
        {
            if (Palm == null) return;
            if (WeaponType==1 && Draw>0 && Alive && Time.timeScale>0)
            {
                void Point(Transform joint,Transform tip,Vector3 direction)
                {
                    var rotation=Quaternion.FromToRotation(tip.position-joint.position,transform.TransformDirection(direction));
                    joint.rotation=Quaternion.Slerp(Quaternion.identity,rotation,Draw)*joint.rotation;
                }
                Point(arm,elbow,new Vector3(-.46f,.12f,1));
                Point(elbow,Palm,new Vector3(-.73f,.08f,1));
                Point(offArm,offElbow,new Vector3(.45f,.18f,-.24f));
                Point(offElbow,offPalm,new Vector3(1,0,.55f));
            }
            Vector3 blade = (aim.position - Palm.position).normalized;
            Vector3 spine = (up.position - Palm.position).normalized;
            var grip=WeaponType==1 ? transform.rotation*Quaternion.Euler(19*(1-Draw),0,-12*(1-Draw)) :
                WeaponType==2 ? transform.rotation*Quaternion.Euler(12+Draw*48,0,-12) :
                Quaternion.LookRotation(Vector3.Cross(blade,spine),blade);
            weapon.SetPositionAndRotation(Palm.position,grip);
            if (flash > 0 && (flash -= Time.deltaTime) <= 0)
                foreach (var r in skins) r.SetPropertyBlock(null);
        }
    }
}
