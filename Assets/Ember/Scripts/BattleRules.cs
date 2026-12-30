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
        public int levelHealth = 10;
        public int guildHealth = 12, guildAttack = 4;
        public int[] damage = { 20, 23, 37 };
        public float[] length = { .47f, .46f, .66f };
        public float[] hitAt = { .21f, .205f, .303f };
        public float[] halfAngle = { 61, 66, 54 };
        public float bladeReach = 2.26f, assistDegrees = 11f;
        [Header("Equipment")]
        public float bowReach = 9f;
        public float staffReach = 7f;
        public float bowTime = 0.55f;
        public float staffTime = 0.84f;
        public float bowRelease = 0.24f;
        public float staffRelease = 0.48f;
        public float spinRadius = 3.6f;
        public float counterWindow = 0.85f;
        public float retreat = 2.8f;
        public float blastRadius = 2.6f;
        public float frostRadius = 4f;
        public float freezeTime = 1.6f;
        public float skillDelay = 4f;
        public float defenseDelay = 6f;
        public int arrow = 32;
        public int bolt = 52;
        public int spin = 46;
        public int counter = 76;
        public int pierce = 61;
        public int retreatShot = 36;
        public int fireball = 78;
        public int frost = 38;
        [Header("Hollow")]
        public int soldierHP = 55, soldierDamage = 13;
        public float notice = 5.45f, pursuit = 2.65f, attackDelay = .66f;
        [Header("Sentinel")]
        public int eliteHP = 325, eliteDamage = 28;
        public float arenaZ = 6.7f, approach = 3.3f, smashDelay = 1.04f;
        [Header("Vault")]
        public int archerHP = 48, shotDamage = 15, shieldHP = 95, bashDamage = 19, killHeal = 16;
        public float shotDelay = 1.12f, shotRange = 8, bashDelay = .9f, blockFactor = .4f;
        [Header("Cinder King")]
        public int kingHP = 440, sweepDamage = 25, eruptionDamage = 32;
        public float kingSpeed = 3.65f, sweepDelay = .88f, sweepRange = 3.35f, sweepAngle = 76;
        public float eruptionDelay = 1.34f, eruptionRadius = 2.25f, eruptionReach = 8, kingRecovery = 1.15f;
    }
}
