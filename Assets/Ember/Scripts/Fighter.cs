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
        Transform aim, up;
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
            aim = bones.Single(t => t.name == "SwordAim");
            up = bones.Single(t => t.name == "SwordUp");
            skins = body.GetComponentsInChildren<Renderer>();
            ResetBody();
        }

        public void ResetBody()
        {
            gameObject.SetActive(true);
            transform.SetPositionAndRotation(Home, facing);
            HP = MaxHP;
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

        void LateUpdate()
        {
            if (Palm == null) return;
            Vector3 blade = (aim.position - Palm.position).normalized;
            Vector3 spine = (up.position - Palm.position).normalized;
            weapon.SetPositionAndRotation(Palm.position, Quaternion.LookRotation(Vector3.Cross(blade, spine), blade));
            if (flash > 0 && (flash -= Time.deltaTime) <= 0)
                foreach (var r in skins) r.SetPropertyBlock(null);
        }
    }
}
