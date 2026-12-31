using System;

namespace Ember
{
    [Serializable]
    internal sealed class TradeBook
    {
        public enum Trade { None, Adventurer, Smith }
        public enum Stage { New, Training, Report, Qualified, Working, Delivery }

        [Serializable]
        internal sealed class Career
        {
            public Trade trade;
            public Stage stage;
            public int steps, paid, bonusCoins;
            public Trade used;

            public bool Smith => trade==Trade.Smith;
            public string Title => Smith ? "铁匠" : "冒险者";
            public string Mentor => Smith ? "铁匠" : "公会使者";
            public string Specialty => Smith ? "巧修" : "护运";
            public string Lesson => Smith ? "旧护臂换带" : "木靶与闪避";
            public string Order => Smith ? "修缮巡卫护甲" : "南门护卫演练";
            public bool Learned => stage>=Stage.Qualified;
            public bool Practicing => stage==Stage.Training || stage==Stage.Working;
            public int Goal => stage==Stage.Training ? 1 : 3;
            public int Fee => Smith ? 24 : 18;
            public int Income => paid*Fee+bonusCoins;
            public int Skill => Learned ? 10+paid*15 : 0;
            public string Rank => !Learned ? "未入行" : Skill<40 ? "学徒" : "熟手";
            int Length(int index) => stage==Stage.Training ? 2 : 1+(paid+index+1)%3;
            public int Cut => Length(steps);
            public int Remaining
            {
                get
                {
                    int n=0;
                    for (int i=steps;i<Goal;i++) n+=Length(i);
                    return n;
                }
            }

            public string Progress => stage switch {
                Stage.New => "可拜师",
                Stage.Training => "入门练习",
                Stage.Report => "回报导师",
                Stage.Qualified => "可接订单",
                Stage.Working => "订单进行中",
                Stage.Delivery => "等待交付",
                _ => throw new InvalidOperationException()
            };

            public int Extra(Trade active) => used==Trade.Smith ? 6 : active==Trade.Adventurer ? 4 : 0;

            internal bool Valid(Trade expected)
            {
                if (trade!=expected || stage<Stage.New || stage>Stage.Delivery || paid<0 || paid>int.MaxValue/60 ||
                    bonusCoins<0 || bonusCoins>paid*(Smith ? 6 : 4) ||
                    (Smith ? bonusCoins%2!=0 || bonusCoins==2 : bonusCoins%4!=0) ||
                    !Learned && paid!=0 || steps<0) return false;
                if (used!=Trade.None && !(Smith && stage==Stage.Delivery && used==Trade.Smith)) return false;
                if (Practicing) return Smith ? steps<Goal : steps<=Goal;
                return steps==(stage==Stage.Report ? 1 : stage==Stage.Delivery ? 3 : 0);
            }
        }

        public Career adventurer=new() {trade=Trade.Adventurer};
        public Career smith=new() {trade=Trade.Smith};
        public Trade active;
        public int Coins => adventurer.Income+smith.Income;
        public bool Started => adventurer.stage!=Stage.New || smith.stage!=Stage.New;
        public string Focus => active==Trade.Smith ? smith.Specialty :
            active==Trade.Adventurer ? adventurer.Specialty : "未启用";
        public bool Valid => adventurer!=null && smith!=null &&
            adventurer.Valid(Trade.Adventurer) && smith.Valid(Trade.Smith) &&
            (active==Trade.None && !adventurer.Learned && !smith.Learned ||
             active==Trade.Smith && smith.Learned ||
             active==Trade.Adventurer && adventurer.Learned);

        public bool Equip(Career career)
        {
            if (!career.Learned || active==career.trade) return false;
            active=career.trade;
            return true;
        }

        // Work is credited once. A recovered length of leather reserves this order's only benefit.
        void Finish(Career career)
        {
            if (career.stage==Stage.Training) career.stage=Stage.Report;
            else
            {
                career.stage=Stage.Delivery;
                if (career.Smith && active==Trade.Smith) career.used=Trade.Smith;
            }
        }

        public bool Drill(bool dodge)
        {
            var job=adventurer;
            if (!job.Practicing || dodge!=(job.steps==job.Goal)) return false;
            if (dodge) Finish(job);
            else job.steps++;
            return true;
        }

        public string Visit(Career job,int length)
        {
            switch (job.stage)
            {
                case Stage.New:
                    job.stage=Stage.Training;
                    return job.Smith ? "已领取旧护臂和两格皮带" : "练习已开始，前往村西的木靶";
                case Stage.Report:
                    job.steps=0;
                    job.stage=Stage.Qualified;
                    if (active==Trade.None) Equip(job);
                    return $"学会{job.Title}   ·   熟练度 +10   ·   解锁{job.Specialty}";
                case Stage.Qualified:
                    job.stage=Stage.Working;
                    return job.Smith ? "已领六格皮带，按护甲缺口逐段裁切" : "演练已接取，前往村西的木靶";
                case Stage.Training:
                case Stage.Working:
                    if (!job.Smith) throw new InvalidOperationException("Visit the training post");
                    if (length!=job.Cut) return "尺寸不合，已保留皮带，请重新量裁";
                    if (++job.steps==job.Goal) Finish(job);
                    return job.Practicing ? "已装好一段，继续修补下一处" : "修补完成，可以交付";
                case Stage.Delivery:
                    int extra=job.Extra(active);
                    job.bonusCoins+=extra;
                    job.paid++;
                    job.steps=0;
                    job.used=Trade.None;
                    job.stage=Stage.Qualified;
                    return $"交付成功   ·   铜币 +{job.Fee+extra}   ·   熟练度 +15";
                default: throw new InvalidOperationException();
            }
        }
    }
}
