using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Ember
{
    [Serializable]
    public sealed class TrialRecord
    {
        public float village, woods, vault, king, returnTrip, rebuilding, trial;
        public int defeats;
        public string lastDefeat="无";
        public float Seconds => village+woods+vault+king+returnTrip+rebuilding+trial;
        public string Duration => $"{(int)Seconds/60:00}:{(int)Seconds%60:00}";
        public string Longest
        {
            get
            {
                if (Seconds<1) return "";
                string name="村内准备";
                float time=village;
                void Compare(string label,float value)
                {
                    if (value<=time) return;
                    name=label;
                    time=value;
                }
                Compare("林间哨所",woods);
                Compare("沉炉地牢",vault);
                Compare("灰烬王",king);
                Compare("携火种回村",returnTrip);
                Compare("修复与锻造",rebuilding);
                Compare("试用装备",trial);
                return $"用时最长    {name}   {(int)time/60:00}:{(int)time%60:00}";
            }
        }

        internal void Tick(Journey trip,float dt)
        {
            switch (trip.Progress)
            {
                case Journey.Stage.Smith:
                case Journey.Stage.Ready: village+=dt; break;
                case Journey.Stage.Seeking:
                case Journey.Stage.AtGuild:
                    if (trip.InVillage) village+=dt;
                    else if (!trip.InVault) woods+=dt;
                    else if (trip.king.Engaged) king+=dt;
                    else vault+=dt;
                    break;
                case Journey.Stage.Carrying: returnTrip+=dt; break;
                case Journey.Stage.Returned:
                case Journey.Stage.Repaired: rebuilding+=dt; break;
                case Journey.Stage.Forged: trial+=dt; break;
            }
        }

        internal bool Valid => defeats>=0 && !string.IsNullOrEmpty(lastDefeat) && lastDefeat.Length<=16 &&
            new[]{village,woods,vault,king,returnTrip,rebuilding,trial}.All(t=>t>=0 && float.IsFinite(t)) &&
            Seconds<int.MaxValue;
    }

    // Only stable content names cross the file boundary. Combat resumes at a safe spawn.
    internal sealed class AdventureSave
    {
        const int Version=11;
        [Serializable]
        sealed class Loot
        {
            public string id;
            public Vector3 position;
        }

        [Serializable]
        sealed class Data
        {
            public int version, level;
            public string area, stage, ember, forge;
            public string bridge;
            public string activeBounty;
            public string[] marked, delivered;
            public string[] owned, equipped, defeated;
            public Loot[] loot;
            public TrialRecord record;
            public TradeBook trades;
            public Expedition mission;
        }

        readonly Encounter game;
        readonly Raider[] roster;
        readonly string path;
        bool locked, recovered;
        internal string Warning { get; private set; }
        internal bool Loaded { get; private set; }
        internal string PathName => path;

        internal AdventureSave(Encounter owner,string folder)
        {
            game=owner;
            roster=game.enemies.Concat(game.Quest.guards).ToArray();
            path=Path.Combine(folder,"journey.json");
        }

        static string EmberState(Journey.Stage stage) => stage>=Journey.Stage.Repaired ? "spent" :
            stage>=Journey.Stage.Carrying ? "held" : stage==Journey.Stage.AtGuild ? "guild" : "unclaimed";

        Data Capture()
        {
            var trip=game.Quest;
            var bag=game.Bag;
            return new Data {
                version=Version, trades=game.Trades, mission=trip.Mission, area=trip.Region.ToString(), stage=trip.Progress.ToString(),
                activeBounty=trip.Guild.Current, marked=trip.Guild.Marks, delivered=trip.Guild.Delivered,
                ember=EmberState(trip.Progress), forge=trip.Rebuilt ? "lit" : "cold", level=trip.Level,
                bridge=trip.Bridge.RepairedBy.ToString(),
                owned=bag.Items.Where(i=>i.Owned).Select(i=>i.Model).ToArray(),
                equipped=bag.Items.Where(i=>bag.Equipped(i)==i).Select(i=>i.Model).ToArray(),
                loot=bag.Items.Where(i=>i.Drop).Select(i=>new Loot{id=i.Model,position=i.Drop.transform.position}).ToArray(),
                defeated=roster.Where(e=>!e.Unit.Alive).Select(e=>e.name).ToArray(),
                record=game.Record
            };
        }

        bool Valid(Data data)
        {
            if (data==null || data.version!=Version || data.trades==null || !data.trades.Valid || data.mission==null ||
                data.record==null || !data.record.Valid ||
                data.owned==null || data.equipped==null || data.defeated==null || data.loot==null ||
                !Enum.TryParse(data.stage,out Journey.Stage stage) || stage.ToString()!=data.stage || !Enum.IsDefined(typeof(Journey.Stage),stage) ||
                !Enum.TryParse(data.area,out Journey.Area area) || area.ToString()!=data.area || !Enum.IsDefined(typeof(Journey.Area),area))
                return false;
            long ready=data.trades.cropReadyMs;
            if (ready<0 || ready!=0 && (!data.trades.Page((int)TradeBook.Trade.Farmer-1).Practicing ||
                ready<TradeBook.GrowthMs || ready-TradeBook.GrowthMs>data.mission.elapsedMs) ||
                !BrokenBridge.Valid(data.bridge,stage,data.trades) ||
                !data.trades.ValidContracts(stage==Journey.Stage.Complete) ||
                data.trades.marketCost>data.trades.Income+data.mission.Earned+(data.bridge=="None" ? 0 : BrokenBridge.Reward) ||
                data.trades.merchant.toolsOrder && stage<Journey.Stage.Repaired ||
                !data.mission.Valid(stage,data.trades,data.defeated.Contains(game.Quest.king.name)) ||
                !game.Quest.Guild.Valid(stage==Journey.Stage.Complete,data.activeBounty,data.marked,data.delivered) ||
                data.ember!=EmberState(stage) || data.forge!=(stage>=Journey.Stage.Repaired ? "lit" : "cold") ||
                data.level!=(stage==Journey.Stage.Complete ? 2 : 1) ||
                data.owned.Contains(game.Bag.Ember.Model)!=(stage>=Journey.Stage.Forged) ||
                stage<Journey.Stage.Seeking && (area!=Journey.Area.Village || data.defeated.Length!=0) ||
                stage==Journey.Stage.Carrying && area==Journey.Area.Village) return false;
            long haul=data.trades.haulReadyMs;
            var trainer=data.trades.Page((int)TradeBook.Trade.Trainer-1);
            if (haul<0 || haul!=0 && (!trainer.Practicing || trainer.operation!=1 ||
                haul<trainer.HaulDuration || haul-trainer.HaulDuration>data.mission.elapsedMs)) return false;

            var items=game.Bag.Items;
            var worn=items.Where(i=>data.equipped.Contains(i.Model)).ToArray();
            if (!data.owned.Contains(items[0].Model) || data.owned.Length!=items.Count(i=>data.owned.Contains(i.Model)) ||
                worn.Length!=data.equipped.Length || worn.Any(i=>!data.owned.Contains(i.Model)) ||
                worn.Select(i=>i.Place).Distinct().Count()!=worn.Length || !worn.Any(i=>i.Place==Pack.Slot.Weapon) ||
                data.defeated.Length!=roster.Count(e=>data.defeated.Contains(e.name))) return false;
            foreach (var drop in data.loot)
            {
                if (drop==null || !items.Any(i=>i.Model==drop.id) || drop.id==game.Bag.Ember.Model ||
                    data.owned.Contains(drop.id) || !(Mathf.Abs(drop.position.x)<13 && Mathf.Abs(drop.position.z)<19 &&
                    Mathf.Abs(drop.position.y)<2)) return false;
            }
            return data.loot.Select(d=>d.id).Distinct().Count()==data.loot.Length &&
                items.Take(3).All(i=>data.owned.Contains(i.Model) || data.loot.Any(d=>d.id==i.Model));
        }

        Data Read(string file)
        {
            string json=File.ReadAllText(file);
            Data data;
            try { data=JsonUtility.FromJson<Data>(json); }
            catch (ArgumentException) { return null; }
            if (data!=null && data.version>Version) throw new InvalidDataException("Newer save version");
            if (data!=null && data.version==1)
            {
                data.version=2;
                data.activeBounty="None";
                data.marked=Array.Empty<string>();
                data.delivered=Array.Empty<string>();
            }
            if (data!=null && data.version==2)
            {
                data.version=3;
                data.trades=new TradeBook();
            }
            if (data!=null && data.version==3)
            {
                data.version=4;
                data.mission=new Expedition { kingSlain=data.ember=="held" || data.ember=="spent" };
            }
            if (data!=null && data.version==4 && data.trades!=null)
            {
                // Merchant enum values had no meaning in v4.
                if (data.trades.active>=TradeBook.Trade.Merchant) return null;
                data.version=5;
                data.trades.merchant=new TradeBook.Career { trade=TradeBook.Trade.Merchant };
                data.trades.leather=0;
                data.trades.marketCost=0;
            }
            if (data!=null && data.version==5 && data.trades!=null)
            {
                if (data.trades.active>=TradeBook.Trade.Hunter) return null;
                data.version=6;
                data.trades.gathering=TradeBook.NewGatheringCareers().Take(4).ToArray();
            }
            if (data!=null && data.version==6 && data.trades!=null)
            {
                if (data.trades.active>TradeBook.Trade.Fisher || data.trades.gathering?.Length!=4) return null;
                data.version=7;
                data.trades.gathering=data.trades.gathering.Concat(TradeBook.NewGatheringCareers().Skip(4).Take(3)).ToArray();
                data.trades.cropReadyMs=0;
            }
            if (data!=null && data.version==7 && data.trades!=null)
            {
                if (data.trades.active>TradeBook.Trade.Alchemist || data.trades.gathering?.Length!=7) return null;
                data.version=8;
                data.trades.gathering=data.trades.gathering.Concat(TradeBook.NewGatheringCareers().Skip(7).Take(2)).ToArray();
            }
            if (data!=null && data.version==8 && data.trades!=null)
            {
                if (data.trades.active>TradeBook.Trade.Jeweler || data.trades.gathering?.Length!=9) return null;
                data.version=9;
                data.trades.gathering=data.trades.gathering.Concat(TradeBook.NewGatheringCareers().Skip(9)).ToArray();
                data.trades.haulReadyMs=0;
            }
            if (data!=null && data.version==9)
            {
                data.version=10;
                data.bridge="None";
            }
            if (data!=null && data.version==10) data.version=11;
            return Valid(data) ? data : null;
        }

        internal void Load()
        {
            Data data;
            try
            {
                bool primary=File.Exists(path), backup=File.Exists(path+".bak");
                if (!primary && !backup) return;
                data=primary ? Read(path) : null;
                if (data==null && backup)
                {
                    data=Read(path+".bak");
                    recovered=true;
                }
                if (data==null) throw new InvalidDataException("Invalid save or backup");
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is InvalidDataException)
            {
                locked=true;
                Warning="存档异常，本次不保存，原文件已保留";
                Debug.LogWarning("SAVE read failed: "+error.Message);
                return;
            }

            game.Quest.Restore(Enum.Parse<Journey.Area>(data.area),Enum.Parse<Journey.Stage>(data.stage));
            game.Quest.Bridge.Restore(Enum.Parse<TradeBook.Trade>(data.bridge));
            game.Quest.Guild.Restore(data.activeBounty,data.marked,data.delivered);
            game.Record=data.record;
            game.Trades=data.trades;
            game.Quest.Mission=data.mission;
            var bag=game.Bag;
            foreach (var item in bag.Items) item.Owned=data.owned.Contains(item.Model);
            foreach (var item in bag.Items.Where(i=>data.equipped.Contains(i.Model))) bag.Equip(item);
            bag.Recalculate();
            foreach (var drop in data.loot) bag.Drop(bag.Items.Single(i=>i.Model==drop.id),drop.position);
            foreach (var enemy in roster.Where(e=>data.defeated.Contains(e.name))) enemy.RestoreDefeat();
            Loaded=true;
            if (recovered) Warning="主存档异常，已从备份恢复";
        }

        internal void Write()
        {
            if (locked) return;
            var data=Capture();
            if (!Valid(data)) throw new InvalidOperationException("Inconsistent adventure state");
            string json=JsonUtility.ToJson(data,true);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path+".tmp",json);
                if (File.Exists(path)) File.Replace(path+".tmp",path,recovered ? null : path+".bak");
                else File.Move(path+".tmp",path);
                recovered=false;
                Warning=null;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Warning="保存失败，请检查磁盘后按 Esc 重试";
                Debug.LogWarning("SAVE write failed: "+error.Message);
            }
        }
    }
}
