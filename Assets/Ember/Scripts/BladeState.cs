using UnityEngine;

namespace Ember
{
    public sealed class BladeState
    {
        public enum Phase { Free, Strike, Dodge }
        public Phase Action { get; private set; }
        public int Charges { get; private set; } = 2;
        public int Cut { get; private set; }
        public float Recharge { get; private set; }
        public bool HitNow { get; private set; }
        public bool Started { get; private set; }
        public bool Invulnerable => Action == Phase.Dodge && elapsed < rules.iframe;
        public float Progress => elapsed / rules.length[Cut];

        readonly BattleRules rules;
        float elapsed, chain;
        bool buffered, struck;
        public BladeState(BattleRules rules) => this.rules = rules;

        public void Tick(float dt, bool attack, bool dodge)
        {
            HitNow = Started = false;
            if (Charges < 2)
            {
                Recharge += dt;
                if (Recharge >= rules.recharge)
                {
                    Charges++;
                    Recharge = Charges == 2 ? 0 : Recharge - rules.recharge;
                }
            }
            elapsed += dt;
            if (Action == Phase.Dodge)
            {
                if (elapsed < rules.dodgeTime) return;
                Action = Phase.Free;
            }
            if (Action == Phase.Strike)
            {
                buffered |= attack;
                if (!struck && elapsed >= rules.hitAt[Cut])
                {
                    HitNow = struck = true;
                    return;
                }
                if (!struck || elapsed < rules.hitAt[Cut] + .049f) return;
                if (elapsed >= rules.length[Cut] || (buffered && Progress >= .77f))
                {
                    Action = Phase.Free;
                    attack = buffered;
                    buffered = false;
                }
            }
            else chain = Mathf.Max(0, chain - dt);

            if (dodge && Charges > 0)
            {
                Charges--;
                Action = Phase.Dodge;
                buffered = false;
                if (chain > 0) chain = rules.chainWindow;
                elapsed = 0;
                Started = true;
            }
            else if (Action == Phase.Free && attack)
            {
                Cut = chain > 0 ? (Cut + 1) % 3 : 0;
                chain = rules.chainWindow;
                Action = Phase.Strike;
                struck = false;
                elapsed = 0;
                Started = true;
            }
        }
    }
}
