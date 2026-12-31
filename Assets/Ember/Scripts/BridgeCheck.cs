using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using Trade = Ember.TradeBook.Trade;

namespace Ember
{
    public sealed partial class PlayCheck
    {
        IEnumerator BridgeAdventurer()
        {
            var trip=game.Quest;
            yield return Mentor(trip.envoy);
            game.TradeInput(confirm:true);
            game.TradeInput(close:true);
            yield return Train(1);
            yield return Mentor(trip.envoy);
            game.TradeInput(confirm:true);
            game.TradeInput(close:true);
            Check(game.Trades.adventurer.Learned,"completed actual adventurer training");
        }

        IEnumerator WestBank()
        {
            var trip=game.Quest;
            if (trip.InVillage) yield return Use(trip.departure);
            Check(trip.Region==Journey.Area.Woods && game.CloseToFire,"start from the outpost camp");
            var bank=trip.Bridge.southBank.position;
            yield return Walk(0,-11.24f);
            yield return Walk(-9.69f,-11.24f);
            yield return Walk(-9.69f,2.42f);
            yield return Walk(bank.x-.45f,2.42f);
            yield return Walk(bank.x-.45f,bank.z);
            yield return Walk(bank.x,bank.z-.22f);
        }

        IEnumerator WalkBridge()
        {
            var bridge=game.Quest.Bridge;
            var south=bridge.southBank.position;
            var north=bridge.northBank.position;
            Check(bridge.deck.activeSelf && !bridge.wreckage.activeSelf &&
                !NavMesh.Raycast(south,north,out _,NavMesh.AllAreas),"deck and navigation open");
            yield return Walk(north.x,north.z+.46f);
            Check(hero.Position.z>north.z && game.Quest.Nearby(hero.Position)==bridge.northBank,"cross on foot to north bank");
            Shot("bridge-open");
            yield return Walk(south.x-.19f,south.z-.52f);
            Check(hero.Position.z<south.z && game.Quest.Nearby(hero.Position)==bridge.southBank,"cross on foot to south bank");
        }

        IEnumerator BridgeTrial()
        {
            var trip=game.Quest;
            var bridge=trip.Bridge;
            bool lifecycle=args.Contains("-bridgeLifecycle");
            if (lifecycle && !game.Trades.adventurer.Learned) yield return BridgeAdventurer();
            var eligible=BrokenBridge.Plans(game.Trades);
            bool revisit=args.Contains("-bridgeRevisit");
            var south=bridge.southBank.position;
            var north=bridge.northBank.position;
            Check(bridge.Open==revisit,"expected bridge state after restoring the journey");
            yield return WestBank();
            long before=game.Coins;
            Check(game.Quest.Nearby(hero.Position)==bridge.southBank,"bridge can be found on foot from the camp");
            if (revisit)
            {
                yield return WalkBridge();
                game.Interact();
                Check(!game.AtBridge && game.Coins==before,"revisit and restart cannot award coins again");
                yield break;
            }

            Check(bridge.wreckage.activeSelf && !bridge.deck.activeSelf &&
                NavMesh.Raycast(south,north,out _,NavMesh.AllAreas),"wreckage and navigation block the shortcut");
            for (int i=0;i<28;i++) { Frame(Vector3.forward,roll:i==0); yield return null; }
            Check(hero.Position.z<bridge.transform.position.z && hero.Alive,"closed bridge stops a forward dodge");
            while (game.Blade.Action!=BladeState.Phase.Free) { Frame(); yield return null; }
            Shot("bridge-closed");
            game.Interact();
            if (args.Contains("-bridgeLocked") || args.Contains("-bridgeUntrained"))
            {
                bool locked=args.Contains("-bridgeLocked");
                Check(!game.AtBridge && (locked ? trip.Progress!=Journey.Stage.Complete :
                    trip.Progress==Journey.Stage.Complete && eligible.Length==0) && game.Coins==before,
                    locked ? "chapter one gates bridge repairs" : "untrained player sees the learning requirement");
                yield break;
            }

            var prior=game.Trades.active;
            Check(trip.Guild.Rank==0 && game.AtBridge && game.BridgeTrade==prior && Time.timeScale==0,
                "learned plan opens without guild rank or changing specialty");
            game.BridgeInput(step:1);
            Check(game.BridgeTrade==eligible[(System.Array.IndexOf(eligible,prior)+1)%eligible.Length],"only learned plans are selectable");
            game.BridgeInput(cancel:true);
            Check(!game.AtBridge && !bridge.Open && game.Coins==before && Time.timeScale==1,"cancel keeps the original bridge and coins");
            game.Interact();
            Check(game.AtBridge,"reopen bridge work");
            var plan=game.BridgePlan;
            int wrong=(plan.Correct+1)%plan.Options.Length;
            game.BridgeInput(choice:wrong,confirm:true);
            Check(game.AtBridge && game.WrongBridgeChoice && !bridge.Open && game.Coins==before,"incorrect plan leaves the bridge and coins unchanged");
            yield return null;
            Shot("bridge-wrong-plan");
            game.BridgeInput(choice:plan.Correct-wrong);
            yield return null;
            Shot("bridge-plan");
            game.BridgeInput(confirm:true);
            yield return null;
            Check(!game.AtBridge && bridge.RepairedBy==prior && game.Trades.active==prior &&
                game.Coins==before+BrokenBridge.Reward && game.Save.Warning==null,"repair and one payment as "+prior);
            Snapshot(Journey.Stage.Complete,"BridgeOpen");
            yield return WalkBridge();
            game.Interact();
            Check(!game.AtBridge && game.Coins==before+BrokenBridge.Reward,"second interaction cannot pay again");

            if (!lifecycle) yield break;
            while (game.Safe) { Frame(); yield return null; }
            game.TakeHit(hero.HP,game.Foes[0]);
            Check(!hero.Alive,"lethal hit before bridge revival test");
            while (!hero.Alive) { Frame(); yield return null; }
            Check(game.CloseToFire && bridge.Open,"revival retains the bridge");
            Frame(reset:true);
            yield return null;
            Check(game.Living==game.enemies.Length && bridge.Open,"bonfire refresh retains the bridge");
            yield return Use(trip.campExit,1);
            Check(trip.InVillage && bridge.Open,"leave the outpost with the bridge open");
            var other=eligible.First(t=>t!=prior);
            game.OpenTrades();
            game.TradeInput(step:(int)other-1-game.Selected);
            game.TradeInput(equip:true);
            game.TradeInput(close:true);
            Check(game.Trades.active==other && bridge.RepairedBy==prior && game.Coins==before+BrokenBridge.Reward,
                "switching specialty preserves who repaired the bridge and the single reward");
            yield return WestBank();
            yield return WalkBridge();
        }
    }
}
