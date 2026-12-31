using System;

namespace Ember
{
    [Serializable]
    internal sealed class Expedition
    {
        public enum State { Idle, Away, GuildFirst, HeroFirst }
        public State state;
        public long elapsedMs, departedMs;
        public bool supported, kingSlain, smithEnding;
        public int inspection;

        public const int BasePay=24, Bonus=12;
        public bool Away => state==State.Away;
        public int Pay => BasePay+(supported ? Bonus : 0);
        public int Earned => state==State.GuildFirst || state==State.HeroFirst ? Pay : 0;
        public int Supplies => supported ? 2 : 3;
        public long DueMs => departedMs+Supplies*60000;
        public int Remaining => Away ? (int)((DueMs-elapsedMs+999)/1000) : 0;
        public string Clock => Date(elapsedMs);
        public string Arrival => Date(DueMs);
        public int Leg => Remaining>Supplies*40 ? 0 : Remaining>Supplies*20 ? 1 : 2;
        public string Location => Leg==0 ? "林间哨所" : Leg==1 ? "沉炉地牢" : "归途";
        public int Heat => inspection switch { 0 => 2, 1 => 3, 2 => 1, _ => throw new InvalidOperationException() };
        public string Process => inspection switch { 0 => "预热", 1 => "锻接", 2 => "回火", 3 => "验收", _ => throw new InvalidOperationException() };

        static string Date(long elapsed)
        {
            long t=elapsed/1000+8*60;
            return $"第 {t/1440+1} 天   {t/60%24:00}:{t%60:00}";
        }

        internal bool Valid(Journey.Stage stage,TradeBook trades,bool kingDown)
        {
            if (elapsedMs<0 || elapsedMs>int.MaxValue*1000L || departedMs<0 || departedMs>elapsedMs ||
                inspection<0 || inspection>3 || inspection!=0 && (stage!=Journey.Stage.Forged || !trades.WorkshopQualified) ||
                smithEnding && (stage!=Journey.Stage.Complete || !trades.WorkshopQualified) ||
                kingDown && !kingSlain || kingSlain && stage<Journey.Stage.AtGuild) return false;
            if (state==State.Idle)
                return !supported && departedMs==0 && stage!=Journey.Stage.AtGuild &&
                    kingSlain==(stage>=Journey.Stage.Carrying);
            if (trades.Supplies<(supported ? 2 : 1)) return false;
            return state switch {
                State.Away => elapsedMs<DueMs && (stage==Journey.Stage.Ready || stage==Journey.Stage.Seeking),
                State.GuildFirst => elapsedMs>=DueMs && (stage==Journey.Stage.AtGuild || stage>=Journey.Stage.Returned),
                State.HeroFirst => kingSlain && stage>=Journey.Stage.Carrying,
                _ => false
            };
        }
    }
}
