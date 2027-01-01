using System.Collections;
using System.Linq;
using UnityEngine;
using Stage = Ember.TradeBook.Stage;
using Trade = Ember.TradeBook.Trade;

namespace Ember
{
    public sealed partial class PlayCheck
    {
        static void FinishCareerWork(TradeBook book,TradeBook.Career job)
        {
            if (job.trade==Trade.Adventurer)
            {
                for (int hit=0;hit<job.Goal;hit++) book.Drill(false);
                book.Drill(true);
            }
            else
            {
                long elapsed=0;
                while (job.Practicing)
                {
                    if (job.Gathers)
                    {
                        elapsed=System.Math.Max(elapsed,System.Math.Max(book.cropReadyMs,book.haulReadyMs));
                        book.WorkAtSite(job,job.Work.CorrectChoice(job),elapsed);
                    }
                    else book.Visit(job,job.Smith ? job.Cut : job.Quote);
                }
            }
        }

        IEnumerator SpecialtyTrial()
        {
            yield return null;
            var book=new TradeBook { gathering=TradeBook.NewGatheringCareers() };
            for (int index=0;index<TradeBook.Count;index++)
            {
                var job=book.Page(index);
                book.Visit(job,1);
                FinishCareerWork(book,job);
                book.Visit(job,1);
            }
            Check(book.Valid && book.Primary==Trade.Adventurer && book.Income==8,"all fourteen lessons preserve a single active focus");
            for (int index=0;index<TradeBook.Count;index++)
            {
                var job=book.Page(index);
                if (book.active!=job.trade) book.Equip(job);
                Check(book.Primary==job.trade && !book.Equip(job),"second specialty initially locked "+job.trade);
                for (int order=0;order<4;order++)
                {
                    long before=book.Income;
                    int quoted=job.OrdinaryQuote(book.Primary);
                    book.Visit(job,1);
                    FinishCareerWork(book,job);
                    string benefit=job.Merchant ? "减免 4" : job.Smith ? "+6" : "+4";
                    Check(job.OrderPay(book.Primary)==quoted && job.Benefit(book.Primary).Contains(benefit),
                        "ordinary quote and benefit match delivery "+job.trade+" order "+(order+1));
                    book.Visit(job,1);
                    Check(book.Income-before==job.Fee+(job.Smith ? 6 : 4) && book.Valid,
                        "primary specialty real payout "+job.trade+" order "+(order+1));
                }
                Check(job.SecondUnlocked && job.Rank=="专家","four deliveries unlock the second specialty "+job.trade);
                int plan=CareerContract.CorrectPlan(job);
                book.Visit(job,plan==3 ? 1 : plan+1,true,true);
                Check(job.stage==Stage.Qualified && !job.contract,"wrong contract plan consumes nothing "+job.trade);
                book.Visit(job,plan,true,true);
                FinishCareerWork(book,job);
                long paid=book.Income;
                book.Equip(job);
                Check(book.Primary==Trade.None && book.WaivesPreparation(job) && job.Extra(book.Primary)==0 &&
                    !job.waivedPreparation && book.Valid,
                    "late switch neither waives preparation nor stacks a primary benefit "+job.trade);
                book.Visit(job,1);
                Check(book.Income-paid==job.Fee+2+10 && job.waivedPreparations==0,"first milestone paid once "+job.trade);

                for (int contract=2;contract<=10;contract++)
                {
                    long before=book.Income;
                    int award=contract switch { 3=>20,6=>30,10=>50,_=>0 };
                    book.Visit(job,CareerContract.CorrectPlan(job),true,true);
                    Check(job.waivedPreparation && job.used==Trade.None && book.Valid,
                        "second specialty reserves one waiver "+job.trade+" contract "+contract);
                    book.Equip(job);
                    FinishCareerWork(book,job);
                    book.Visit(job,1);
                    Check(book.Income-before==job.Fee+10+award && job.contracts==contract &&
                        job.waivedPreparations==contract-1 && book.Valid,
                        "waiver and milestone settle after a switch "+job.trade+" contract "+contract);
                    book.Equip(job);
                }
                Check(job.Rank=="宗师" && !job.contract && book.ValidContracts(true) && !book.ValidContracts(false),
                    "long-term ledger requires a finished chapter "+job.trade);
            }
            Exit(0);
        }

        IEnumerator ContractResume()
        {
            var trip=game.Quest;
            var book=game.Trades;
            var job=book.merchant;
            Check(trip.InVillage && trip.Progress==Journey.Stage.Complete && job.paid>=4 &&
                !trip.Mission.Away && trip.Bridge.Open,"post-chapter career fixture retains the repaired bridge");
            if (args.Contains("-contractRedeem"))
            {
                Check(job.contract && job.waivedPreparation && !book.activeSecond && job.stage==Stage.Delivery,
                    "pending commission preserves its waiver after switching and restarting");
                long before=game.Coins;
                yield return DeliverMerchantOrder();
                Check(game.Coins-before==40 && job.contracts==1 && job.waivedPreparations==1 &&
                    !job.contract && game.Save.Warning==null,"reloaded first commission pays the locked waiver and award once");
                yield break;
            }
            if (args.Contains("-contractRevisit"))
            {
                Check(job.contracts==1 && job.waivedPreparations==1 && !job.contract && !book.activeSecond,
                    "second restart retains the settled milestone without a pending reward");
                yield break;
            }

            Check(job.contracts==0 && !book.activeSecond && book.Primary==Trade.Merchant,
                "v10 keeps the original specialty and starts a clean commission ledger");
            long initial=game.Coins;
            game.OpenTrades();
            game.TradeInput(contract:true);
            game.TradeInput(cut:CareerContract.CorrectPlan(job)-1);
            game.TradeInput(confirm:true);
            Check(job.stage==Stage.Qualified && game.Coins==initial,"remote handbook can compare but cannot accept");
            game.TradeInput(close:true);

            var stall=trip.merchant.position;
            yield return Walk(stall.x,stall.z-1.15f);
            game.OpenTrades();
            Check(game.AtTrades && game.BesideMentor && game.Page==job,"merchant accepts commissions at the normal entry point");
            game.TradeInput(equip:true);
            yield return null;
            Shot("specialties-and-ordinary-order");
            game.TradeInput(contract:true);
            yield return null;
            Shot("commission-options");
            int plan=CareerContract.CorrectPlan(job);
            game.TradeInput(cut:plan==3 ? 0 : plan);
            game.TradeInput(confirm:true);
            Check(game.ViewingContract && job.stage==Stage.Qualified,"incorrect plan leaves the offer open");
            game.TradeInput(cut:plan-game.CutLength);
            game.TradeInput(confirm:true);
            Check(job.stage==Stage.Working && !game.ViewingContract && job.waivedPreparation && book.activeSecond,
                "specialty waiver reserved via the handbook");
            game.TradeInput(cancelOrder:true);
            Check(!job.contract && !job.waivedPreparation && game.Coins==initial,"withdrawal returns materials without payment");
            game.TradeInput(contract:true);
            game.TradeInput(cut:plan-1);
            game.TradeInput(confirm:true);
            ProcessMerchantOrder();
            game.TradeInput(equip:true);
            Check(job.contract && job.waivedPreparation && book.Primary==Trade.Merchant && game.Coins==initial,
                "active slot changes while pending commission keeps the original waiver");
            yield return null;
            Snapshot(trip.Progress,"ContractPacked");
        }
    }
}
