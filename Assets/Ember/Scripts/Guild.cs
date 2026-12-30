using System.Collections.Generic;
using System.Linq;

namespace Ember
{
    public sealed class Guild
    {
        public sealed class Bounty
        {
            public readonly string Id, Title, Goal, Reward;
            internal readonly Raider[] Targets;
            internal readonly HashSet<Raider> Marks=new();
            public bool Delivered { get; internal set; }
            public bool Ready => Marks.Count==Targets.Length && !Delivered;
            public string Count => $"{Marks.Count}/{Targets.Length}";

            internal Bounty(string id,string title,string goal,string reward,Raider[] targets)
            {
                Id=id;
                Title=title;
                Goal=goal;
                Reward=reward;
                Targets=targets;
            }
        }

        public readonly Bounty[] Jobs;
        public Bounty Active { get; private set; }
        public int Rank => (Jobs[0].Delivered ? 1 : 0)+(Jobs[1].Delivered ? 1 : 0);
        public string Title => Rank switch { 2 => "银章", 1 => "铜章", _ => "见习" };
        public int Health => Jobs[0].Delivered ? rules.guildHealth : 0;
        public int Attack => Jobs[1].Delivered ? rules.guildAttack : 0;
        readonly BattleRules rules;

        internal Guild(Encounter game)
        {
            rules=game.rules;
            Jobs=new[] {
                new Bounty("Road","石道清剿","林间哨所  ·  击败四名不同的斥候",$"生命上限 +{rules.guildHealth}",
                    game.enemies.Where(e=>!e.Unit.elite).ToArray()),
                new Bounty("Throne","王座追猎","沉炉地牢  ·  击败射手、盾卫和灰烬王",$"攻击 +{rules.guildAttack}",
                    game.Quest.guards.Where(e=>e.role!=Raider.Role.Scout).ToArray())
            };
        }

        public int Suggested => Active!=null ? System.Array.IndexOf(Jobs,Active) : Jobs[0].Delivered ? 1 : 0;
        public bool CanSelect(Bounty job) => !job.Delivered && (Active?.Ready!=true || Active==job);

        internal string Confirm(Bounty job)
        {
            if (job.Ready)
            {
                job.Delivered=true;
                Active=null;
                return $"晋升{Title}行者   /   {job.Reward}";
            }
            Active=job;
            return job.Title+"   /   "+(job.Marks.Count>0 ? "继续追踪   "+job.Count : "已接取，篝火旁按 R 可刷新目标");
        }

        public bool Wanted(Raider enemy) => Active!=null && !Active.Ready &&
            System.Array.IndexOf(Active.Targets,enemy)>=0 && !Active.Marks.Contains(enemy);

        internal bool Credit(Raider enemy) => Wanted(enemy) && Active.Marks.Add(enemy);

        public string Objective(Journey trip,bool sentinelAlive)
        {
            if (Rank==Jobs.Length) return "悬赏全部交付  ·  自由探索";
            if (Active==null || Active.Ready)
            {
                if (trip.InVillage) return Active==null ? "找公会使者查看悬赏" : "找公会使者交付悬赏";
                if (trip.InVault) return trip.king.Unit.Alive ? "从南门退回哨所，再回村" : "从王座后回村找公会使者";
                return "从篝火南门回村找公会使者";
            }
            if (trip.InVillage) return "从村口出发，前往林间哨所";
            if (Active==Jobs[0] && trip.InVault) return "从南门退回哨所清剿斥候";
            if (Active==Jobs[1] && !trip.InVault) return sentinelAlive ? "击败余烬卫士，进入地牢" : "从祭坛后进入沉炉地牢";
            Raider next=null;
            foreach (var foe in Active.Targets)
            {
                if (Active.Marks.Contains(foe)) continue;
                if (!foe.Unit.Alive) return "回本区篝火按 R 刷新目标";
                if (!next) next=foe;
            }
            return next.role switch {
                Raider.Role.Archer => "击败地牢射手",
                Raider.Role.Shield => "击败地牢盾卫",
                Raider.Role.King => "击败王座前的灰烬王",
                _ => "击败石道上标记的斥候"
            };
        }

        internal string Current => Active==null ? "None" : Active.Id;
        internal string[] Marks => Jobs.SelectMany(b=>b.Targets.Where(b.Marks.Contains)).Select(e=>e.name).ToArray();
        internal string[] Delivered => Jobs.Where(b=>b.Delivered).Select(b=>b.Id).ToArray();

        internal bool Valid(bool unlocked,string current,string[] marks,string[] delivered)
        {
            if (marks==null || delivered==null || current!="None" && !Jobs.Any(b=>b.Id==current) ||
                !unlocked && (current!="None" || marks.Length!=0 || delivered.Length!=0) ||
                delivered.Length!=Jobs.Count(b=>delivered.Contains(b.Id)) || delivered.Contains(current) ||
                marks.Length!=Jobs.Sum(b=>b.Targets.Count(e=>marks.Contains(e.name)))) return false;
            foreach (var job in Jobs)
            {
                bool complete=job.Targets.All(e=>marks.Contains(e.name));
                if (delivered.Contains(job.Id) && !complete ||
                    complete && !delivered.Contains(job.Id) && current!=job.Id) return false;
            }
            return true;
        }

        internal void Restore(string current,string[] marks,string[] delivered)
        {
            Active=Jobs.SingleOrDefault(b=>b.Id==current);
            foreach (var job in Jobs)
            {
                job.Delivered=delivered.Contains(job.Id);
                foreach (var target in job.Targets)
                    if (marks.Contains(target.name)) job.Marks.Add(target);
            }
        }
    }
}
