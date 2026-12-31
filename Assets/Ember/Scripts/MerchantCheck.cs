using System.Collections;
using System.Linq;
using UnityEngine;
using Stage = Ember.TradeBook.Stage;
using Trade = Ember.TradeBook.Trade;

namespace Ember
{
    public sealed partial class PlayCheck
    {
        IEnumerator ApprenticeMerchant()
        {
            var job=game.Trades.merchant;
            var spot=game.Quest.merchant;
            yield return Walk(spot.position.x,spot.position.z-1.15f);
            Check(game.Quest.Nearby(hero.Position)==spot,"merchant has a clear walking route");
            Shot("merchant-stall");
            game.Interact();
            Check(game.AtTrades && game.Page==job && game.BesideMentor && game.Coins==0,"merchant accessible from a blank wallet");
            game.TradeInput(confirm:true);
            game.TradeInput(confirm:true);
            Check(job.stage==Stage.Training && game.Coins==0,"wrong consignment quote preserves the item");
            yield return null;
            Shot("merchant-quote");
            game.TradeInput(cut:1);
            game.TradeInput(confirm:true);
            Check(job.stage==Stage.Report && game.Coins==0,"consignment awaits settlement");
            game.TradeInput(confirm:true);
            Check(job.Learned && job.Skill==10 && game.Coins==8 && game.Trades.active==Trade.Merchant,
                "first consignment pays once and unlocks shipping");
        }

        void ProcessMerchantOrder()
        {
            var job=game.Trades.merchant;
            game.TradeInput(cut:job.Quote-1);
            game.TradeInput(confirm:true);
            Check(job.stage==Stage.Working && job.steps==1,"priced order requires processing");
            game.TradeInput(confirm:true);
            Check(job.stage==Stage.Delivery && !game.BesideMentor,"processed goods must be taken to the guild");
        }

        IEnumerator DeliverMerchantOrder()
        {
            game.TradeInput(close:true);
            var spot=game.Quest.envoy.position;
            yield return Walk(spot.x,spot.z-1.15f);
            game.OpenTrades();
            game.TradeInput(step:1);
            game.TradeInput(step:1);
            var job=game.Trades.merchant;
            Check(game.BesideMentor && game.Page==job,"merchant delivery available at the guild");
            yield return null;
            Shot("merchant-delivery");
            int paid=job.paid;
            game.TradeInput(confirm:true);
            game.TradeInput(confirm:true);
            yield return null;
            Check(job.paid==paid+1 && job.stage==Stage.Qualified,"merchant delivery settles once");
            game.TradeInput(close:true);
        }

        IEnumerator MerchantTrial()
        {
            yield return null;
            Debug.Log("TRIAL SAVE "+game.Save.PathName);
            var trip=game.Quest;
            var book=game.Trades;
            var job=book.merchant;
            yield return ApprenticeMerchant();
            Check(trip.Progress==Journey.Stage.Offer,"merchant does not accept the story automatically");
            game.TradeInput(market:true);
            game.TradeInput(confirm:true);
            game.TradeInput(cut:1);
            game.TradeInput(confirm:true);
            Check(game.Coins==6 && book.leather==0,"immediate resale costs two coins");
            game.TradeInput(cut:-1);
            game.TradeInput(confirm:true);
            game.TradeInput(cut:1);
            game.TradeInput(confirm:true);
            game.TradeInput(cut:-1);
            game.TradeInput(confirm:true);
            game.TradeInput(confirm:true);
            Check(game.Coins==0 && book.leather==1 && book.marketCost==8,"shop spends the last coins and blocks overdraft");
            yield return null;
            Shot("merchant-shop");
            game.TradeInput(market:true);
            game.TradeInput(confirm:true);
            game.TradeInput(confirm:true);
            Check(job.steps==1,"a zero-balance merchant can order supplies on commission");
            game.TradeInput(cancelOrder:true);
            Check(job.stage==Stage.Qualified && job.steps==0 && book.leather==1 && game.Coins==0,
                "cancel returns consigned materials without minting assets");
            game.TradeInput(confirm:true);
            ProcessMerchantOrder();
            game.TradeInput(confirm:true);
            Check(job.paid==0 && game.Coins==0,"merchandise cannot be delivered remotely");
            yield return null;
            Snapshot(Journey.Stage.Offer,"MerchantPacked");
            yield return DeliverMerchantOrder();
            Check(game.Coins==24 && job.Skill==25,"first dispatch order pays net fee with shipping discount");
            Snapshot(Journey.Stage.Offer,"MerchantPaid");
            game.Interact();
            yield return Use(trip.smith);
            yield return Use(trip.envoy);
            game.CommissionInput(confirm:true);
            game.CommissionInput(cancel:true);
            Check(trip.Mission.Away && book.smith.paid==0,"merchant supplies unlock the expedition on their own");
            yield return Use(trip.merchant);
            game.TradeInput(confirm:true);
            ProcessMerchantOrder();
            long due=trip.Mission.DueMs;
            yield return DeliverMerchantOrder();
            Check(trip.Mission.supported && trip.Mission.Supplies==2 && trip.Mission.DueMs==due-60000,
                "merchant resupply reduces travel and consumption once");
            Snapshot(Journey.Stage.Ready,"MerchantAway");
            yield return Use(trip.envoy);
            game.CommissionInput(rest:true);
            game.CommissionInput(confirm:true);
            yield return null;
            Check(trip.HasEmber && game.Coins==84 && !trip.Mission.kingSlain,"merchant expedition pays once and returns one ember");
            yield return Use(trip.smith);
            game.Interact();
            game.Interact();
            game.CommissionInput(adjust:1,confirm:true);
            game.CommissionInput(adjust:1,confirm:true);
            game.CommissionInput(adjust:1,confirm:true);
            game.CommissionInput(confirm:true);
            yield return null;
            Check(trip.Progress==Journey.Stage.Complete && trip.Level==2 && !book.smith.Learned &&
                !book.adventurer.Learned && !game.Bag.WearingEmber &&
                game.enemies.Concat(trip.guards).All(e=>e.Unit.HP==e.Unit.MaxHP),"merchant alone finishes the chapter without combat");
            yield return Use(trip.merchant);
            game.TradeInput(confirm:true);
            Check(job.toolsOrder,"a new post-rebuild order supplies workshop tools");
            ProcessMerchantOrder();
            yield return DeliverMerchantOrder();
            Check(game.Coins==108 && trip.Mission.Pay==36 && game.Save.Warning==null,"repeat orders continue after chapter end");
            Snapshot(Journey.Stage.Complete,"MerchantEnd");
            Exit(0);
        }

        IEnumerator MerchantFocusTrial()
        {
            yield return null;
            yield return ApprenticeMerchant();
            game.TradeInput(close:true);
            var book=game.Trades;
            var smith=book.smith;
            yield return Mentor(game.Quest.smith);
            game.TradeInput(confirm:true);
            game.TradeInput(cut:1,confirm:true);
            game.TradeInput(confirm:true);
            game.TradeInput(confirm:true);
            game.TradeInput(equip:true);
            game.TradeInput(confirm:true);
            for (int i=0;i<3;i++)
            {
                game.TradeInput(cut:smith.Cut-1);
                game.TradeInput(confirm:true);
            }
            game.TradeInput(step:1);
            game.TradeInput(equip:true);
            game.TradeInput(step:-1);
            Check(book.active==Trade.Merchant && smith.used==Trade.Smith && smith.Extra(book.active)==6,
                "repair with saved material still pays the original fare after switching");
            yield return null;
            Snapshot(Journey.Stage.Offer,"MerchantFocus");
            game.TradeInput(confirm:true);
            yield return RepairArmor();
            Check(smith.bonusCoins==10 && game.Coins==66,"next repair uses shipping instead of material recovery");
            game.TradeInput(close:true);
            Exit(0);
        }
    }
}
