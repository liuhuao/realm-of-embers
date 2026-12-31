using System.Collections;
using System.Linq;
using UnityEngine;

namespace Ember
{
    public sealed partial class PlayCheck
    {
        readonly bool heroFirst=args.Contains("-heroFirst"), guildFirst=args.Contains("-guildFirst");

        IEnumerator RepairArmor()
        {
            var smith=game.Trades.smith;
            int before=smith.paid;
            game.TradeInput(confirm:true);
            for (int i=0;i<3;i++)
            {
                game.TradeInput(cut:smith.Cut-1);
                game.TradeInput(confirm:true);
            }
            Check(smith.stage==TradeBook.Stage.Delivery,"three straps fitted");
            game.TradeInput(confirm:true);
            yield return null;
            Check(smith.paid==before+1 && smith.stage==TradeBook.Stage.Qualified,"armor delivered "+smith.paid);
        }

        IEnumerator Dispatch(bool support)
        {
            var trip=game.Quest;
            var m=trip.Mission;
            yield return Use(trip.envoy);
            game.CommissionInput(confirm:true);
            Check(game.AtCommission && !m.Away && game.Coins==0,"no departure before equipment");
            Shot("dispatch-locked");
            game.CommissionInput(cancel:true);
            yield return Mentor(trip.smith);
            game.TradeInput(confirm:true);
            game.TradeInput(cut:1);
            game.TradeInput(confirm:true);
            game.TradeInput(confirm:true);
            yield return RepairArmor();
            game.TradeInput(close:true);
            yield return Use(trip.envoy);
            Shot("dispatch-ready");
            game.CommissionInput(confirm:true);
            game.CommissionInput(confirm:true);
            yield return null;
            Check(m.Away && m.Remaining==180 && game.Coins==30 && m.Supplies==3,"single dispatch with guaranteed base pay");
            Snapshot(Journey.Stage.Ready,"Away");
            Shot("dispatch-away");
            long startTime=m.elapsedMs;
            game.Step(Vector3.zero,hero.Forward,false,false,false,false,200);
            game.CommissionInput(cancel:true);
            game.TogglePack();
            game.Step(Vector3.zero,hero.Forward,false,false,false,false,200);
            game.TogglePack();
            game.TogglePause();
            game.Step(Vector3.zero,hero.Forward,false,false,false,false,200);
            game.TogglePause();
            game.OpenTrades();
            game.Step(Vector3.zero,hero.Forward,false,false,false,false,200);
            game.TradeInput(close:true);
            Check(m.elapsedMs==startTime && m.Away,"commission, inventory, pause and handbook stop the clock");
            if (!support) yield break;
            yield return Mentor(trip.smith);
            long oldDue=m.DueMs;
            yield return RepairArmor();
            Check(m.elapsedMs>startTime && m.supported && m.Supplies==2 && m.DueMs==oldDue-60000 &&
                game.Coins==60 && m.Earned==0,"one hour and one crate saved, payout deferred");
            Snapshot(Journey.Stage.Ready,"Supported");
            Shot("dispatch-support");
            game.TradeInput(close:true);
        }

        IEnumerator ExpeditionTrial()
        {
            yield return null;
            Debug.Log("TRIAL SAVE "+game.Save.PathName);
            var trip=game.Quest;
            var m=trip.Mission;
            bool support=!args.Contains("-noSupport");
            yield return Use(trip.envoy);
            yield return Use(trip.smith);
            yield return Dispatch(support);
            if (support)
            {
                yield return Mentor(trip.smith);
                var due=m.DueMs;
                yield return RepairArmor();
                Check(m.DueMs==due && m.Pay==36,"further work does not stack support");
                game.TradeInput(close:true);
            }
            bool natural=args.Contains("-naturalReturn");
            long arrival=m.DueMs;
            if (natural)
            {
                int previous=-1;
                while (m.Away)
                {
                    if (m.Leg!=previous)
                    {
                        previous=m.Leg;
                        Shot("dispatch-leg"+previous);
                    }
                    Frame();
                    yield return null;
                }
                Check(m.elapsedMs>=arrival && m.elapsedMs<arrival+1000 && previous==2,"natural return after all three legs");
                Shot("dispatch-arrival");
            }
            yield return Use(trip.envoy);
            if (!natural) Shot("dispatch-rest");
            float elapsed=game.Record.Seconds;
            game.CommissionInput(rest:true);
            game.CommissionInput(rest:true);
            yield return null;
            int total=support ? 126 : 54;
            Check((natural || m.elapsedMs==arrival) && game.Record.Seconds==elapsed && game.Coins==total &&
                trip.Progress==Journey.Stage.AtGuild && !trip.HasEmber,"return settles once and rest does not advance trial timer");
            Snapshot(Journey.Stage.AtGuild,"Home");
            Shot("dispatch-report");
            game.CommissionInput(confirm:true);
            game.CommissionInput(confirm:true);
            yield return null;
            Check(!game.AtCommission && trip.HasEmber && game.Coins==total,"collect one guild ember");
            Snapshot(Journey.Stage.Returned,"Pickup");
            yield return Use(trip.smith);
            Check(trip.Workshop.activeSelf && trip.Rebuilt && !trip.HasEmber,"repair without a kill");
            game.Interact();
            game.Interact();
            game.CommissionInput(confirm:true);
            yield return null;
            Check(game.WrongHeat && m.inspection==0 && !game.Bag.WearingEmber,"wrong heat costs nothing");
            Shot("forge-retry");
            game.CommissionInput(adjust:1);
            game.CommissionInput(confirm:true);
            game.CommissionInput(cancel:true);
            yield return null;
            Snapshot(Journey.Stage.Forged,"Heated");
            game.Interact();
            yield return null;
            Check(game.AtCommission && m.inspection==1,"resume inspection");
            Shot("forge-inspect");
            game.CommissionInput(adjust:-1);
            game.CommissionInput(confirm:true);
            game.CommissionInput(adjust:1);
            game.CommissionInput(confirm:true);
            yield return null;
            Check(m.inspection==3 && trip.Level==1,"delivery required after inspection");
            Snapshot(Journey.Stage.Forged,"Inspected");
            Shot("forge-deliver");
            game.CommissionInput(confirm:true);
            game.CommissionInput(confirm:true);
            yield return null;
            Check(trip.Progress==Journey.Stage.Complete && m.smithEnding && trip.Level==2 &&
                hero.MaxHP==game.rules.health+game.rules.levelHealth && game.Bag.Ember.Owned &&
                !game.Bag.WearingEmber && game.Coins==total && !game.AtCommission,"single smith chapter reward");
            Snapshot(Journey.Stage.Complete,"SmithEnd");
            for (int i=0;i<8;i++) { Frame(); yield return null; }
            Shot("forge-complete");
            game.TogglePause();
            yield return null;
            Shot("forge-record");
            game.TogglePause();
            yield return Use(trip.envoy);
            Check(game.AtBoard && trip.Guild.Marks.Length==0 && trip.Guild.Rank==0,"bounty board opens without free marks");
            game.BoardInput(0,true,false);
            yield return Mentor(trip.smith);
            yield return RepairArmor();
            game.TradeInput(close:true);
            Check(!m.kingSlain && trip.InVillage && game.Record.defeats==0 && game.Record.woods==0 &&
                game.Record.vault==0 && !game.Trades.adventurer.Learned && trip.Guild.Marks.Length==0 &&
                game.enemies.Concat(trip.guards).All(e=>e.Unit.Alive && e.Unit.HP==e.Unit.MaxHP) &&
                game.Coins==total+30 && game.Save.Warning==null,"smith alone completes and keeps working without combat");
            Exit(errors==0 ? 0 : 1);
        }

        IEnumerator RedeemExpedition()
        {
            var trip=game.Quest;
            var m=trip.Mission;
            Check(m.Away && m.supported && game.Coins==60,"saved contribution pending");
            yield return Use(trip.envoy);
            game.CommissionInput(rest:true);
            game.CommissionInput(confirm:true);
            yield return null;
            Check(trip.HasEmber && m.Earned==36 && game.Coins==96 && game.Save.Warning==null,"support paid once after reload");
        }
    }
}
