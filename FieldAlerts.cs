using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        static readonly string[] ruleLabels={"Prodigy progress","Wishlist pickup","Loot goal reached","High-value pickup","XP pace dropped","Combat timer low","Personal best","Specific item"};
        static readonly string[] colorNames={"Gold","Green","Red","Blue","White"};
        static readonly string[] soundNames={"Silent","Chime","Warning","Bell"};
        DateTime customUntil,customBestAfter;
        DateTime valueDay;
        double previousBest,todayValue;
        readonly Queue<Tuple<AlertRule,string>> alertQueue=new Queue<Tuple<AlertRule,string>>();
        readonly Dictionary<AlertRule,Dictionary<string,bool>> states=new Dictionary<AlertRule,Dictionary<string,bool>>();
        long ruleSession=-1;
        void ResetRules(){states.Clear();alertQueue.Clear();ruleSession=-1;valueDay=customUntil=customBestAfter=DateTime.MinValue;}
        void AlertsPage(){
            Navigate("Alerts",()=>{
                LootAction("New rule",true,()=>Navigate("New alert",()=>{
                    for(int i=0;i<ruleLabels.Length;i++){
                        int index=i;
                        LootRow(ruleLabels[i],"",i==7?"Choose an item, then select Alert.":"",()=>{if(index==7)ItemSearch();else NewRule(index,0);});
                    }
                }));
                LootAction("Item alert",false,ItemSearch);
                LootAction("Chat alerts",false,ChatPage);
                LootMessage("Select a rule to edit, test or remove it.");
                foreach(var rule in prefs.Field.Rules){
                    int index=Array.IndexOf(ruleLabels,rule.Kind);if(index<0)continue;
                    LootRow(rule.Kind,rule.Enabled?"On":"Off",RuleSummary(rule)+"\n"+colorNames[rule.Color]+"    ·    "+soundNames[rule.Sound]+"    ·    "+rule.Seconds+"s",
                        ()=>NewRule(index,rule.Item,rule));
                }
                if(prefs.Field.Rules.Count==0)Detail("Create an alert for a skill, loot pickup, goal, pace, timer or record.");
                Foot("Rules apply to live events only. Standard notifications are in Settings.");
            });
        }
        string RuleSummary(AlertRule rule){
            switch(Array.IndexOf(ruleLabels,rule.Kind)){
                case 0:return (rule.Skill==""?"Any skill":rule.Skill)+" at "+rule.Threshold+"%";
                case 3:return "At least "+Num(rule.Threshold)+" councils";
                case 4:return "Below "+Num(rule.Threshold)+" XP/h";
                case 5:return (rule.Skill==""?"Any timer":rule.Skill)+" at "+rule.Threshold+"s";
                case 6:return "Five-minute XP or daily loot record";
                case 7:return ItemName(rule.Item);
                default:return "Any wishlist item";
            }
        }
        void NewRule(int index,int item,AlertRule old=null){
            var rule=new AlertRule{Kind=ruleLabels[index],Item=item,Threshold=index==0?95:index==5?5:index==4?1000000:1000};
            if(old!=null){
                rule.Enabled=old.Enabled;rule.Skill=old.Skill;rule.Threshold=old.Threshold;rule.Sound=old.Sound;rule.Color=old.Color;rule.Seconds=old.Seconds;
            }
            Navigate(rule.Kind,()=>{
                LootAction("Save",true,()=>{
                    if(!AcceptNumbers())return;
                    if(old!=null){states.Remove(old);prefs.Field.Rules.Remove(old);}
                    prefs.Field.Rules.Add(rule);Remember();ToolBack();
                    if(tool.Title=="New alert")ToolBack();
                });
                LootAction("Preview",false,()=>{if(AcceptNumbers())ShowRule(rule,RuleSummary(rule),true);});
                LootAction(rule.Enabled?"Enabled":"Disabled",rule.Enabled,()=>{rule.Enabled=!rule.Enabled;DrawTool(false);});
                if(old!=null)LootAction("Remove",false,()=>{states.Remove(old);prefs.Field.Rules.Remove(old);Remember();ToolBack();});
                LootHeading(RuleSummary(rule),colorNames[rule.Color]+"   ·   "+soundNames[rule.Sound]+"   ·   "+rule.Seconds+"s");
                if(index==0 || index==5){
                    LootRows.Children.Add(Chip(rule.Skill==""?"Any skill":rule.Skill,false,()=>Navigate("Choose skill",()=>{
                        LootAction("Any skill",true,()=>{rule.Skill="";ToolBack();});
                        var skills=Hunt.ProdigySkills.AsEnumerable();
                        if(active!=null)skills=skills.Union(active.Skills.Keys);
                        ToolList(skills.Where(MatchesTool).OrderBy(x=>x),s=>LootRow(s,"","",()=>{rule.Skill=s;ToolBack();}));
                    },"Skill name")));
                }
                if(index==0 || index==3 || index==4 || index==5)
                    ToolNumber(index==0?"Progress (%)":index==3?"Base value (c)":index==4?"Session XP / h":"Seconds left",
                        rule.Threshold,1,index==0?99:index==5?59:999999999,n=>rule.Threshold=n,"Set",true);
                ToolNumber("Display seconds",rule.Seconds,2,30,n=>rule.Seconds=n,"Set",true);
                Section("Color");Choices(colorNames,rule.Color,n=>rule.Color=n);
                Section("Sound");Choices(soundNames,rule.Sound,n=>rule.Sound=n);
                Foot(index==4?"Checks the combined session pace after the first minute.":"Use Preview to test this alert before saving.");
            });
        }
        void Choices(string[] labels,int selected,Action<int> change){
            var row=new WrapPanel();
            for(int i=0;i<labels.Length;i++){int n=i;row.Children.Add(Chip(labels[n],selected==n,()=>{if(AcceptNumbers()){change(n);DrawTool(false);}}));}
            LootRows.Children.Add(row);
        }
        void FieldPickup(Character player,LootEvent item){
            if(!item.Verified || !item.Pickup || !LiveNotice(player,item.At))return;
            var goal=prefs.LootGoals.FirstOrDefault(g=>g!=null && g.Player==player.Key && g.Type==item.Type && g.After<item.Id);
            var prices=LootMarket;
            double value=item.Worth(prices);
            TickerLine.Push(pickups,item,goal!=null,prefs.Field,prices);fieldSecond=-1;
            string info=item.Name+"  ×"+Num(item.Quantity);
            if(goal!=null){
                FireRule(1,info);
                long n=player.Loot.Count(goal);
                if(n>=goal.Amount && n-item.Quantity<goal.Amount)FireRule(2,info);
            }
            FireRule(3,info+"    ≈ "+CoinText(value)+"c",r=>value>=r.Threshold);
            FireRule(7,info,r=>r.Item==item.Type);
            if(value>0 && prefs.Field.Rules.Any(r=>r.Enabled && r.Kind==ruleLabels[6])){
                if(valueDay!=item.Date.Date){
                    valueDay=item.Date.Date;
                    var prior=player.Loot.Entries.Where(x=>x.Verified && x.Pickup && x.Id<item.Id).GroupBy(x=>x.Date.Date)
                        .ToDictionary(g=>g.Key,g=>g.Sum(x=>x.Worth(prices)));
                    previousBest=prior.Where(p=>p.Key<valueDay).Select(p=>p.Value).DefaultIfEmpty(0).Max();
                    prior.TryGetValue(valueDay,out todayValue);
                }
                bool behind=previousBest>0 && todayValue<=previousBest;
                todayValue+=value;
                if(behind && todayValue>previousBest)FireRule(6,"Daily loot    "+CoinText(todayValue)+" councils");
            }
        }
        void FireRule(int kind,string body,Func<AlertRule,bool> test=null){
            foreach(var r in prefs.Field.Rules)
                if(r.Enabled && r.Kind==ruleLabels[kind] && (test==null || test(r)))EnqueueRule(r,body);
        }
        void EnqueueRule(AlertRule r,string body){
            if(alertQueue.Count<16 && !allHidden)alertQueue.Enqueue(Tuple.Create(r,body));
        }
        void ShowRule(AlertRule r,string body,bool preview){
            PresentNotice(r.Kind,body,preview);
            noticeHead.Foreground=new Brush[]{gold,green,loss,Ink("86BEEE"),Brushes.White}[r.Color];
            noticeEnd=customUntil=DateTime.Now.AddSeconds(r.Seconds);
            if(!testing){
                noticeWin.Opacity=prefs.NoticeAlpha/100.0;
                try{
                    if(r.Sound==1)System.Media.SystemSounds.Asterisk.Play();
                    if(r.Sound==2)System.Media.SystemSounds.Exclamation.Play();
                    if(r.Sound==3)System.Media.SystemSounds.Beep.Play();
                }catch(InvalidOperationException){}
            }
        }
        void Crossing(AlertRule r,string name,bool triggered,string message){
            Dictionary<string,bool> seen;
            if(!states.TryGetValue(r,out seen))states[r]=seen=new Dictionary<string,bool>();
            bool prior;
            if(seen.TryGetValue(name,out prior) && !prior && triggered)EnqueueRule(r,message);
            seen[name]=triggered;
        }
        void CheckRules(long now){
            if(feed==null || !feed.Data.Online || active==null || feed.NeedReload || allHidden){ResetRules();return;}
            var run=active.Combined.Sessions.FirstOrDefault();if(run==null)return;
            if(ruleSession!=run.AfterId){states.Clear();ruleSession=run.AfterId;}
            foreach(var rule in prefs.Field.Rules.Where(r=>r.Enabled)){
                if(rule.Kind==ruleLabels[0]){
                    foreach(var skill in active.Skills.Values.Where(s=>rule.Skill=="" || s.Name==rule.Skill))
                        Crossing(rule,skill.Name,skill.AtThreshold(rule.Threshold*10),skill.Name+"    "+rule.Threshold+"%");
                }else if(rule.Kind==ruleLabels[4]){
                    long elapsed=run.Seconds(DateTime.Now,prefs.PauseIdle)??0;
                    if(elapsed<60)continue;
                    double rate=LoginSummary.Hourly(run.XP,elapsed);
                    Crossing(rule,"rate",rate<rule.Threshold,RateText(rate,true));
                }else if(rule.Kind==ruleLabels[5]){
                    foreach(var row in feed.Data.Clock.Active(now).Where(x=>x.Used>0 && (rule.Skill=="" || x.Skill==rule.Skill))){
                        int remaining=row.Remaining(now);
                        Crossing(rule,row.Skill,remaining<=rule.Threshold && remaining>0,row.Skill+"   ·   "+remaining+"s left");
                    }
                }
            }
            if(alertQueue.Count==0 || noticeWin!=null && noticeWin.IsVisible && DateTime.Now<noticeEnd)return;
            var next=alertQueue.Dequeue();noticeOwner=active;ShowRule(next.Item1,next.Item2,false);
        }
    }
}
