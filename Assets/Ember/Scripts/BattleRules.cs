using UnityEngine;

namespace Ember
{
    [CreateAssetMenu(menuName = "Ember/Battle Rules")]
    public sealed class BattleRules : ScriptableObject
    {
        [Header("Movement")]
        public float walk = 4.8f, sprint = 7.3f, dodgeDistance = 3.25f;
        public float dodgeTime = .35f, iframe = .20f, recharge = 2.5f, chainWindow = 1f;
        [Header("Blade")]
        public int health = 100;
        public int[] damage = { 20, 23, 37 };
        public float[] length = { .47f, .46f, .66f };
        public float[] hitAt = { .21f, .205f, .303f };
        public float[] halfAngle = { 61, 66, 54 };
        public float bladeReach = 2.26f, assistDegrees = 11f;
        [Header("Hollow")]
        public int soldierHP = 55, soldierDamage = 13;
        public float notice = 5.45f, pursuit = 2.65f, attackDelay = .66f;
        [Header("Sentinel")]
        public int eliteHP = 325, eliteDamage = 28;
        public float arenaZ = 6.7f, approach = 3.3f, smashDelay = 1.04f;
    }
}
