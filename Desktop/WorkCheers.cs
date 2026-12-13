using System;

namespace Lulu
{
    // Count active time, not time asleep or away. Lines are shuffled locally
    // in a bag without replacement; no typing or document content is used.
    internal sealed class WorkCheers
    {
        internal static readonly string[] Lines={
            "认真起来的你，闪闪发光！","今天的你值得两颗橘子！",
            "你这么棒，我尾巴都摇酸啦！","别急呀，我在这儿陪你。",
            "你负责发光，我负责鼓掌！","今天也给你投一票！",
            "再忙也别忘了夸夸自己。","这颗小心心，签收一下？",
            "慢一点也没关系呀。","你的努力，我有好好收藏。",
            "送你一朵小红花，接好啦！","一小步也值得庆祝！",
            "你一认真，我都舍不得眨眼。","偷偷给你加一点好运。",
            "我把最甜的那瓣留给你啦！","你很厉害，真的。",
            "累了就靠我一会儿吧。","难的事，咱们一点点来。",
            "我举双手双脚支持你！","有你在，今天就很棒。"
        };
        private readonly Random random;
        private readonly int[] order=new int[Lines.Length];
        private int left,last=-1;
        private double previous=-1,worked;
        private bool first=true,active;
        public WorkCheers(int seed){random=new Random(seed);}
        private string Next()
        {
            if(left==0)
            {
                for(int i=0;i<order.Length;i++)order[i]=i;
                left=order.Length;
            }
            int pick;
            do {pick=random.Next(left);}while(left>1&&order[pick]==last);
            last=order[pick];order[pick]=order[--left];
            return Lines[last];
        }

        public void Observe(Options prefs,double now,double idle,bool working)
        {
            double delta=now-previous;
            bool on=prefs.Cheer&&prefs.Talk;
            bool present=on&&working&&idle<8;
            if(!on||idle>=300||delta<0||delta>300)worked=0;
            else if(present&&active&&delta<=2.5)worked+=delta;
            active=present;previous=now;
        }

        public bool Due(Options prefs)
        {
            return active&&prefs.Cheer&&prefs.Talk&&worked>=(first?60:Options.CheerMinutes[prefs.CheerIndex]*60);
        }
        public string Say(bool sample=false)
        {
            if(!sample)first=false;
            worked=0;
            return Next();
        }
    }
}
