using UnityEngine;

namespace Ember
{
    public sealed partial class Encounter
    {
        readonly float[] ready = new float[3];
        float guardUntil;
        public float Remaining(int slot) => Mathf.Max(0,ready[slot]-Now);
        public float Reach => Bag.Weapon==1 ? rules.bowReach : Bag.Weapon==2 ? rules.staffReach : rules.bladeReach;

        bool Target(Raider e) => e.Unit.Alive && e.Unit.elite==(player.Position.z>=rules.arenaZ) &&
            Field.Clear(player.Position,e.Unit.Position);

        void Hit(Raider e,int power)
        {
            int damage=e.Wound(power+Bag.Attack,player.Position);
            Quest.TryFinish();
            hud.Damage(e.Unit,damage,Quest.Guild.Wanted(e));
            cameraRig.Impact(Blade.Cut==2 ? .107f : .054f);
            if (e.Unit.Alive) return;
            Changed();
            if (Quest.InVault)
            {
                if (!e.Unit.elite) player.Heal(rules.killHeal);
                else
                {
                    var mission=Quest.Mission;
                    bool first=!mission.kingSlain;
                    bool claimed=Quest.ClaimEmber();
                    string result=claimed ? mission.state==Expedition.State.HeroFirst ?
                        $"取得火种   ·   远征报酬 +{mission.Pay}" : "获得任务火种" :
                        Quest.Progress==Journey.Stage.AtGuild ? "火种由公会保管" :
                        Quest.Rebuilt ? "村庄炉火长明" : "火种仍在身上";
                    hud.Notice((first ? "灰烬王首胜" : "灰烬王已倒下")+"   /   "+result,5);
                }
            }
            else
            {
                Bag.Reward(e);
                if (e.Unit.elite) hud.Notice("哨所夺回   /   精英已击败",4f);
            }
            if (Quest.Guild.Credit(e))
            {
                var job=Quest.Guild.Active;
                hud.Notice(job.Ready ? job.Title+"达成   /   回村找公会使者交付" : job.Title+"   /   "+job.Count,4);
            }
        }

        LineRenderer Trace(int count,bool fire)
        {
            var line=new GameObject("Strike").AddComponent<LineRenderer>();
            line.sharedMaterial=fire ? Elite.trail.sharedMaterial : player.trail.sharedMaterial;
            line.positionCount=count;
            line.startWidth=fire ? .14f : .052f;
            line.endWidth=.028f;
            Destroy(line.gameObject,.16f);
            return line;
        }

        void Burst(Vector3 center,float radius,int power,bool frost=false)
        {
            var ring=Trace(40,Bag.Weapon==2 && !frost);
            ring.loop=true;
            for (int i=0;i<40;i++)
                ring.SetPosition(i,center+Vector3.up*.16f+Quaternion.Euler(0,i*9,0)*Vector3.forward*radius);
            foreach (var e in Foes)
            {
                if (!Target(e) || Vector3.Distance(center,e.Unit.Position)>radius || !Field.Clear(center,e.Unit.Position)) continue;
                Hit(e,power);
                if (frost && e.Unit.Alive) e.Freeze(rules.freezeTime);
            }
        }

        void Swing()
        {
            int skill=Blade.Skill;
            if (Quest.InVillage && skill==0 && Trades.adventurer.Practicing)
                PracticeHit();
            if (Bag.Weapon==0)
            {
                if (skill==1) Burst(player.Position,rules.spinRadius,rules.spin);
                else if (skill==2)
                {
                    guardUntil=Now+rules.counterWindow;
                    hud.Notice("架势反击",rules.counterWindow);
                }
                else foreach (var e in Foes)
                {
                    if (!Target(e)) continue;
                    var delta=Vector3.ProjectOnPlane(e.Unit.Position-player.Position,Vector3.up);
                    if (delta.magnitude<=Reach+(e.Unit.elite ? .43f : 0) &&
                        Vector3.Angle(player.Forward,delta)<=rules.halfAngle[Blade.Cut])
                        Hit(e,rules.damage[Blade.Cut]);
                }
                return;
            }
            bool staff=Bag.Weapon==2;
            if (staff && skill==2)
            {
                Burst(player.Position,rules.frostRadius,rules.frost,true);
                return;
            }
            bool pierce=!staff && skill==1;
            Raider nearest=null;
            float distance=Reach;
            if (Physics.Raycast(player.Position+Vector3.up*.72f,player.Forward,out var wall,Reach,Field.Walls))
                distance=wall.distance;
            foreach (var e in Foes)
            {
                if (!Target(e)) continue;
                var delta=e.Unit.Position-player.Position;
                float depth=Vector3.Dot(delta,player.Forward);
                if (depth<0 || depth>distance || Mathf.Abs(Vector3.Dot(delta,player.transform.right))>
                    (e.Unit.elite ? .92f : .57f)) continue;
                if (pierce) Hit(e,rules.pierce);
                else
                {
                    nearest=e;
                    distance=depth;
                }
            }
            var end=player.Position+player.Forward*distance;
            var ray=Trace(2,staff);
            ray.SetPosition(0,player.Palm.position);
            ray.SetPosition(1,end+Vector3.up*.86f);
            if (staff && skill==1) Burst(nearest ? nearest.Unit.Position : end,rules.blastRadius,rules.fireball);
            else if (nearest) Hit(nearest,staff ? rules.bolt : skill==2 ? rules.retreatShot : rules.arrow);
        }
    }
}
