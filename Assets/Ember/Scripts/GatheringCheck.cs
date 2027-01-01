using System.Collections;
using System.Linq;
using UnityEngine;
using Stage = Ember.TradeBook.Stage;

namespace Ember
{
    public sealed partial class PlayCheck
    {
        TradeBook.Career GatheringCareer => game.Trades.gathering[
            args.Contains("-miner") ? 1 : args.Contains("-woodcutter") ? 2 : args.Contains("-fisher") ? 3 :
            args.Contains("-farmer") ? 4 : args.Contains("-cook") ? 5 : args.Contains("-alchemist") ? 6 :
            args.Contains("-tailor") ? 7 : args.Contains("-jeweler") ? 8 : args.Contains("-architect") ? 9 : args.Contains("-trainer") ? 10 : 0];

        IEnumerator GatheringSite(TradeBook.Career job)
        {
            var trip=game.Quest;
            var site=trip.Worksites[Gathering.Index(job.trade)];
            if (job.trade==TradeBook.Trade.Tailor || job.trade==TradeBook.Trade.Jeweler)
            {
                yield return Walk(trip.villageSpawn.position.x,-1.2f);
                yield return Walk(site.position.x,-1.2f);
                yield return Use(site,-.65f);
            }
            else if (job.Produces)
            {
                yield return Walk(trip.villageSpawn.position.x,site.position.z-.65f);
                yield return Use(site,-.65f);
            }
            else
            {
                yield return Walk(trip.villageSpawn.position.x,-5.95f);
                yield return Use(site,.65f);
            }
            Check(game.AtTrades && game.BesideWork && game.Page==job && trip.InVillage && game.Living==0 && hero.HP==hero.MaxHP,
                job.Title+" reachable on foot in the village without combat");
        }

        IEnumerator GatheringEnvoy(TradeBook.Career job)
        {
            var trip=game.Quest;
            if (job.trade==TradeBook.Trade.Tailor || job.trade==TradeBook.Trade.Jeweler)
            {
                yield return Walk(hero.Position.x,-1.2f);
                yield return Walk(trip.villageSpawn.position.x,-1.2f);
            }
            else if (job.Produces) yield return Walk(trip.villageSpawn.position.x,hero.Position.z);
            else yield return Walk(trip.villageSpawn.position.x,-5.95f);
            yield return Walk(trip.envoy.position.x,trip.envoy.position.z-1.15f);
            game.OpenTrades();
            for (int i=0;i<TradeBook.Count && game.Page!=job;i++) game.TradeInput(step:1);
            yield return null;
            Check(game.AtTrades && game.Page==job && game.BesideMentor,"guild accepts "+job.Title+" training and orders");
        }

        void SelectGatheringSign(TradeBook.Career job,bool correct)
        {
            for (int i=0;i<3;i++)
            {
                if ((job.Work.Sign(job,game.CutLength)==job.Work.Current(job).Signs[1])==correct)
                {
                    game.TradeInput(confirm:true);
                    return;
                }
                game.TradeInput(cut:1);
            }
            Check(false,"could not find gathering option");
        }

        IEnumerator CompleteWorkUnit(TradeBook.Career job,bool firstOrderUnit=false)
        {
            int steps=job.steps;
            var book=game.Trades;
            var trip=game.Quest;
            if (job.Produces)
            {
                int stock=job.Materials(book.cropReadyMs);
                SelectGatheringSign(job,false);
                Check(job.steps==steps && job.Materials(book.cropReadyMs)==stock,"wrong choice keeps all supplied materials");
            }
            SelectGatheringSign(job,true);
            if (job.Work.Staged)
            {
                Check(job.operation==1 && job.steps==steps,"first operation prepares one unit without completing it");
                yield return null;
                if (firstOrderUnit)
                {
                    Snapshot(trip.Progress,"WorkshopHalf");
                    Shot("workshop-second-operation");
                }
                SelectGatheringSign(job,false);
                Check(job.operation==1 && job.steps==steps,"wrong treatment preserves the unfinished unit");
                SelectGatheringSign(job,true);
                if (job.Trains)
                {
                    long ready=book.haulReadyMs;
                    Check(ready==trip.Mission.elapsedMs+job.HaulDuration && job.steps==steps && job.operation==1,
                        "dispatch sets the route duration and waits for the pack team to return");
                    game.TradeInput(confirm:true);
                    Check(book.haulReadyMs==ready && job.steps==steps,"early receipt preserves the dispatched cargo");
                    yield return null;
                    if (firstOrderUnit)
                    {
                        Snapshot(trip.Progress,"HaulAway");
                        Shot("trainer-haul-away");
                    }
                    if (job.stage==Stage.Training)
                    {
                        game.TradeInput(close:true);
                        trip.TickClock(job.HaulDuration/1000f);
                        game.Interact();
                        Check(book.haulReadyMs==ready && trip.Mission.elapsedMs>=ready,"ordinary operating time brings the pack team home");
                    }
                    else
                    {
                        game.TradeInput(cancelOrder:true);
                        game.TradeInput(cancelOrder:true);
                        Check(trip.Mission.elapsedMs==ready && book.haulReadyMs==ready && job.steps==steps,
                            "rest reaches the pack team's return without collecting the cargo");
                        yield return null;
                        if (firstOrderUnit) Snapshot(trip.Progress,"HaulReady");
                    }
                    game.TradeInput(confirm:true);
                    Check(book.haulReadyMs==0 && job.steps==steps+1,"returned cargo is received exactly once");
                }
                Check(job.operation==0,"finished unit clears the operation");
            }
            if (job.Farms)
            {
                long ready=book.cropReadyMs;
                Check(ready==trip.Mission.elapsedMs+TradeBook.GrowthMs && job.steps==steps &&
                    job.Materials(ready)==job.Goal-steps-1,"planting consumes one seed and schedules growth");
                game.TradeInput(confirm:true);
                Check(book.cropReadyMs==ready && job.steps==steps,"early harvest preserves the planted crop");
                yield return null;
                if (firstOrderUnit)
                {
                    Snapshot(trip.Progress,"CropGrowing");
                    Shot("farmer-growing");
                }
                if (job.stage==Stage.Training)
                {
                    game.TradeInput(close:true);
                    trip.TickClock(TradeBook.GrowthMs/1000f);
                    game.Interact();
                    Check(book.cropReadyMs==ready && trip.Mission.elapsedMs>=ready,"ordinary operating time matures the crop");
                }
                else
                {
                    game.TradeInput(cancelOrder:true);
                    game.TradeInput(cancelOrder:true);
                    Check(trip.Mission.elapsedMs==ready && book.cropReadyMs==ready && job.steps==steps,
                        "rest reaches maturity once without harvesting");
                    yield return null;
                    if (firstOrderUnit) Snapshot(trip.Progress,"CropReady");
                }
                game.TradeInput(confirm:true);
                Check(book.cropReadyMs==0 && job.steps==steps+1,"harvest yields exactly one unit and clears the bed");
            }
            else if (job.Produces)
                Check(job.steps==steps+1 && job.Materials(0)==job.Goal-steps-1,"recipe consumes one supplied kit and yields one item");
        }

        IEnumerator GatheringOrder(TradeBook.Career job,bool snapshot=false,bool branch=false)
        {
            int paid=job.paid;
            long wallet=game.Coins;
            game.TradeInput(confirm:true);
            Check(!game.AtTrades && job.stage==Stage.Working && game.Coins==wallet,
                "repeat gathering order starts with borrowed gear");
            if (branch)
            {
                yield return Use(game.Quest.departure);
                yield return Use(game.Quest.HunterBranch,-.65f);
                Check(game.AtTrades && game.BesideWork && game.Page==job && hero.HP==hero.MaxHP && game.Foes.All(e=>!e.Engaged),
                    "hunter can reach the outpost branch without fighting");
                Shot("gathering-outpost-branch");
            }
            else yield return GatheringSite(job);
            yield return CompleteWorkUnit(job,snapshot);
            yield return null;
            Check(job.stage==Stage.Working && job.steps==1,"one of two supplies collected");
            var trip=game.Quest;
            bool building=job.trade==TradeBook.Trade.Architect && paid==0;
            if (building) Check(trip.SupplyCampFrame.activeSelf && !trip.SupplyCampStores.activeSelf,
                "camp support in place before loading the stores");
            if (snapshot) Snapshot(game.Quest.Progress,"GatherHalf");
            yield return CompleteWorkUnit(job);
            game.TradeInput(confirm:true);
            yield return null;
            Check(job.stage==Stage.Delivery && job.paid==paid && game.Coins==wallet,"no payout at the worksite");
            if (snapshot) Snapshot(game.Quest.Progress,"GatherPacked");
            game.TradeInput(close:true);
            if (building)
            {
                yield return WalkCampLane();
                Shot("architect-completed-camp");
            }
            game.Interact();
            game.TradeInput(confirm:true);
            Check(game.AtTrades && game.BesideWork && job.stage==Stage.Delivery && job.steps==job.Goal && game.Coins==wallet,
                "revisiting the exhausted batch yields no additional resources");
            game.TradeInput(close:true);
            if (branch) yield return Use(game.Quest.campExit,1);
            yield return GatheringEnvoy(job);
            game.TradeInput(confirm:true);
            yield return null;
            Check(job.paid==paid+1 && game.Coins==wallet+24 && job.stage==Stage.Qualified,"guild settles only one order");
            game.TradeInput(close:true);
        }

        IEnumerator WalkCampLane()
        {
            var trip=game.Quest;
            var camp=trip.Worksites[Gathering.Index(TradeBook.Trade.Architect)].position;
            Check(trip.SupplyCampFrame.activeSelf && trip.SupplyCampStores.activeSelf &&
                Field.Clear(camp-Vector3.forward,camp+Vector3.forward),"stocked supply camp leaves its center lane clear");
            yield return Walk(camp.x,camp.z+.88f);
            yield return Walk(camp.x,camp.z-.65f);
        }

        IEnumerator ResumeWorkshop()
        {
            var job=GatheringCareer;
            Check(job.stage==Stage.Working && job.operation==1 && job.steps==0,"unfinished procedure restored");
            yield return GatheringSite(job);
            SelectGatheringSign(job,true);
            if (job.Trains)
            {
                game.TradeInput(cancelOrder:true);
                game.TradeInput(confirm:true);
            }
            yield return null;
            Check(job.steps==1 && job.operation==0 && game.Coins==0,"one work unit from restored procedure");
        }

        IEnumerator ResumeHaul()
        {
            var job=GatheringCareer;
            var book=game.Trades;
            long due=book.haulReadyMs;
            Check(job.Trains && job.stage==Stage.Working && job.operation==1 && job.steps==0 && due>0 &&
                (game.Quest.Mission.elapsedMs>=due)==args.Contains("-haulReady"),"pack team schedule restored");
            yield return GatheringSite(job);
            game.TradeInput(cancelOrder:true);
            game.TradeInput(confirm:true);
            yield return null;
            Check(book.haulReadyMs==0 && job.steps==1 && game.Coins==0,"one cargo unit from restored pack team");
        }

        IEnumerator RedeemGathering()
        {
            var job=GatheringCareer;
            Check(job.stage==Stage.Delivery && job.paid==0 && game.Trades.active==job.trade &&
                game.Coins==0 && game.Trades.Supplies==0,"gathering progress and focus restored before delivery");
            if (job.trade==TradeBook.Trade.Architect)
            {
                yield return GatheringSite(job);
                game.TradeInput(close:true);
                yield return WalkCampLane();
            }
            yield return GatheringEnvoy(job);
            game.TradeInput(confirm:true);
            yield return null;
            Check(job.paid==1 && game.Coins==24 && game.Trades.Supplies==1,"gathering payment after reload");
        }

        IEnumerator ResumeCrop()
        {
            var job=GatheringCareer;
            var book=game.Trades;
            var mission=game.Quest.Mission;
            long ready=book.cropReadyMs;
            Check(job.Farms && job.stage==Stage.Working && job.steps==0 && ready>0 &&
                (mission.elapsedMs>=ready)==args.Contains("-cropRipe"),"crop maturity restored from operating time");
            yield return GatheringSite(job);
            game.TradeInput(cancelOrder:true);
            game.TradeInput(confirm:true);
            yield return null;
            Check(book.cropReadyMs==0 && job.steps==1 && job.Materials(0)==1 && game.Coins==0,
                "one harvest from restored crop");
        }

        IEnumerator GatheringTrial()
        {
            yield return null;
            Debug.Log("TRIAL SAVE "+game.Save.PathName);
            var trip=game.Quest;
            var job=GatheringCareer;
            yield return GatheringEnvoy(job);
            Shot("gathering-handbook");
            Check(game.Coins==0 && trip.Progress==Journey.Stage.Offer && job.stage==Stage.New,
                "new career accessible before accepting the story");
            game.TradeInput(confirm:true);
            game.OpenTrades();
            for (int i=0;i<TradeBook.Count && game.Page!=job;i++) game.TradeInput(step:1);
            game.TradeInput(confirm:true);
            Check(job.stage==Stage.Training && job.steps==0,"cannot gather at the guild");
            game.TradeInput(close:true);
            yield return null;
            Check(game.GuideCareer==job,"village guide points to the active lesson before any specialty is equipped");
            Shot("gathering-route");
            yield return GatheringSite(job);
            Shot("gathering-worksite");
            SelectGatheringSign(job,false);
            Check(job.steps==0 && job.stage==Stage.Training,"wrong sign preserves the practice");
            yield return CompleteWorkUnit(job);
            Check(job.stage==Stage.Report && game.Trades.Supplies==0,"practice needs a guild report and grants no supplies");
            game.TradeInput(close:true);
            yield return GatheringEnvoy(job);
            game.TradeInput(confirm:true);
            Check(job.Learned && game.Trades.active==job.trade && job.Skill==10 && game.Coins==0,"career and focus unlocked independently");
            yield return GatheringOrder(job,true);
            if (job.trade==TradeBook.Trade.Tailor || job.trade==TradeBook.Trade.Jeweler)
            {
                var item=game.Bag.Items.Single(i=>i.Model==(job.trade==TradeBook.Trade.Tailor ? "Mantle" : "Dew"));
                var mount=hero.body.GetComponentsInChildren<Transform>(true).Single(b=>b.name==item.Model);
                int hp=hero.MaxHP, attack=game.Bag.Attack;
                float speed=game.Bag.Speed;
                Check(item.Owned && game.Bag.Equipped(item)==null && !mount.gameObject.activeSelf &&
                    !game.Bag.Ember.Owned,"first order grants its gear without auto-equip or the Ember Stone");
                for (int i=0;i<2;i++)
                {
                    game.Bag.Equip(item);
                    Check(game.Bag.Equipped(item)==item && mount.gameObject.activeSelf && hero.MaxHP==hp+item.Health &&
                        game.Bag.Attack==attack+item.Attack && game.Bag.Speed==speed+item.Speed,"workshop gear equip applies its model and stats once");
                    if (i==1) break;
                    game.Bag.Equip(item);
                    Check(game.Bag.Equipped(item)==null && !mount.gameObject.activeSelf && hero.MaxHP==hp &&
                        game.Bag.Attack==attack && game.Bag.Speed==speed,"workshop gear unequip restores base stats");
                }
                yield return null;
                Snapshot(trip.Progress,"WorkshopGear");
                Shot("detail-workshop-gear");
            }
            Check(trip.Progress==Journey.Stage.Offer && game.Trades.Supplies==1,"gathering order readies dispatch before the story");
            game.Interact();
            yield return Use(trip.smith);
            yield return Use(trip.envoy);
            game.CommissionInput(confirm:true);
            game.CommissionInput(cancel:true);
            Check(trip.Mission.Away && trip.Mission.Supplies==3,"gathering alone launches the expedition");
            long due=trip.Mission.DueMs;
            yield return GatheringEnvoy(job);
            yield return GatheringOrder(job);
            if (job.trade==TradeBook.Trade.Tailor || job.trade==TradeBook.Trade.Jeweler)
                Check(!game.TradeMessage.Contains("获得"),"repeat order does not grant the equipment again");
            Check(trip.Mission.supported && trip.Mission.Supplies==2 && trip.Mission.DueMs==due-60000,
                "second gathering order supports the expedition");
            Snapshot(Journey.Stage.Ready,"GatherAway");
            yield return Use(trip.envoy);
            game.CommissionInput(rest:true);
            game.CommissionInput(confirm:true);
            yield return null;
            Check(trip.HasEmber && game.Coins==84 && !trip.Mission.kingSlain,"one ember and one supported payout");
            yield return Use(trip.smith);
            game.Interact();
            game.Interact();
            game.CommissionInput(adjust:1,confirm:true);
            game.CommissionInput(adjust:1,confirm:true);
            game.CommissionInput(adjust:1,confirm:true);
            game.CommissionInput(confirm:true);
            yield return null;
            Check(trip.Progress==Journey.Stage.Complete && trip.Rebuilt && trip.Level==2 && !trip.HasEmber &&
                !game.Trades.smith.Learned && !game.Trades.merchant.Learned && !game.Trades.adventurer.Learned &&
                game.Trades.gathering.Count(j=>j.Learned)==1 && game.enemies.Concat(trip.guards).All(e=>e.Unit.HP==e.Unit.MaxHP),
                "gatherer rebuilds and completes the chapter without combat or a second trade");
            yield return GatheringEnvoy(job);
            yield return GatheringOrder(job,branch:job.trade==TradeBook.Trade.Hunter);
            Check(game.Coins==108 && trip.Mission.Pay==36 && game.Save.Warning==null,"gathering continues after chapter end");
            Snapshot(Journey.Stage.Complete,"GatherEnd");
            Exit(0);
        }
    }
}
