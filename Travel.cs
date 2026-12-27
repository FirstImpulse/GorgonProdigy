using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace GorgonProdigy {
    public sealed class BossClock {
        public int Minutes=180;
        public string Name;
        public long Last,Alerted;
    }
    public sealed class WalletPoint {
        public string Currency;
        public long At,Amount;
    }
    public sealed class Payment {
        public long At,Amount;
        public string Kind,Label;
    }
    public sealed class FinishedProject {
        public int Recipe;
        public long At;
        public string Name;
    }
    public sealed class Transfer {
        public int Item;
        public long Count;
        public string Owner;
        public bool Done;
    }
    public sealed class ActivityPrefs {
        public List<WalletPoint> Wallet=new List<WalletPoint>();
        public List<FinishedProject> Finished=new List<FinishedProject>();
        public List<Payment> Sales=new List<Payment>();
        public List<BossClock> Timers=new List<BossClock>();
        public List<Transfer> Transfers=new List<Transfer>();
        public List<string> Teleports=new List<string>(),Stops=new List<string>();
        public List<string> Words=new List<string>();
        public bool Monitor,Wish,Missing,Books,Groups,Unlocks=true,Advance=true;
        public int Color=3,Sound,Seconds=20;
        public long CraftAfter;
        public int Project;
        internal void Normalize(){
            Color=Settings.Clip(Color,0,4);Sound=Settings.Clip(Sound,0,3);Seconds=Settings.Clip(Seconds,10,30);
            Timers.RemoveAll(t=>t==null || String.IsNullOrEmpty(t.Name) || t.Minutes<1 || t.Minutes>10080);
            Wallet.RemoveAll(t=>t==null || String.IsNullOrEmpty(t.Currency) || t.At<0 || t.At>DateTime.MaxValue.Ticks/TimeSpan.TicksPerSecond);
            Finished.RemoveAll(t=>t==null || t.Recipe<=0 || t.At<=0 || t.At>DateTime.MaxValue.Ticks/TimeSpan.TicksPerSecond);
            Sales.RemoveAll(t=>t==null || t.Amount==0 || t.At<0 || t.At>DateTime.MaxValue.Ticks/TimeSpan.TicksPerSecond);
            Transfers.RemoveAll(t=>t==null || t.Owner==null || t.Count<=0 || t.Item<=0);
            Words.RemoveAll(String.IsNullOrWhiteSpace);
        }
        internal bool Snapshot(Sheet sheet){
            if(sheet==null || sheet.Balances.Count==0)return false;
            long stamp=sheet.At.Ticks/TimeSpan.TicksPerSecond;
            bool changed=false;
            foreach(var item in sheet.Balances){
                var last=Wallet.LastOrDefault(p=>p.Currency==item.Key);
                if(last!=null && last.At>=stamp)continue;
                if(last!=null && last.At/86400==stamp/86400 && last.Amount==item.Value)continue;
                Wallet.Add(new WalletPoint{Currency=item.Key,At=stamp,Amount=item.Value});changed=true;
            }
            if(Wallet.Count>8000)Wallet.RemoveRange(0,Wallet.Count-8000);
            return changed;
        }
        internal bool AdvanceLists(Character owner,FieldOptions field,int project){
            long last=owner.Events.Last;
            if(project==0){if(Project==0)return false;Project=0;CraftAfter=0;return true;}
            if(Project!=project || CraftAfter==0){Project=project;CraftAfter=Math.Max(last,owner.Sessions.Count>0?owner.Sessions[0].AfterId:0);return true;}
            bool changed=false;
            foreach(var row in owner.Events.Since(CraftAfter).Where(r=>r.Kind=="Craft").Reverse()){
                CraftAfter=row.Id;changed=true;
                if(!Advance || (project!=-1 && row.Code!=project))continue;
                var list=field.Shopping.FirstOrDefault(l=>l.Player==owner.Key && l.Recipe==row.Code);
                if(list!=null && list.Quantity>0){
                    list.Quantity--;
                    if(list.Quantity==0){
                        Finished.Insert(0,new FinishedProject{Recipe=list.Recipe,Name=row.Name,At=row.At});
                        if(Finished.Count>1000)Finished.RemoveAt(Finished.Count-1);
                        field.Shopping.Remove(list);
                    }
                }
            }
            return changed;
        }
        internal bool CompleteTasks(Character owner,List<Errand> tasks){
            bool changed=false;
            var book=owner.Report!=null?owner.Report.Journal:owner.Events.Partial;
            foreach(var t in tasks.Where(t=>!t.Done && (t.Kind=="Quest" || t.Kind=="Order"))){
                bool finished=book!=null && (t.Kind=="Quest"?book.Completed.Contains(t.Key) && !book.Active.Contains(t.Key):
                    book.Delivered.Contains(t.Key) && !book.Orders.Contains(t.Key));
                if(finished && !t.Reopened){t.Done=true;changed=true;}
                if(!finished && t.Reopened){t.Reopened=false;changed=true;}
            }
            return changed;
        }
        static readonly Regex recruit=new Regex(@"\b(?:lfg|lfm|lf[0-9]+m|looking for (?:a )?(?:group|party|more|healer|tank|dps)|need (?:a )?(?:healer|tank|dps)|recruiting)\b",RegexOptions.Compiled|RegexOptions.IgnoreCase);
        static bool Has(string line,string term){
            return !String.IsNullOrWhiteSpace(term) && line.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0;
        }
        internal string Watch(string channel,string line,IEnumerable<string> wishes,IEnumerable<string> needs){
            if(!Monitor)return null;
            string text=line.Substring(Math.Max(0,line.IndexOf(':')+1));
            var word=Words.FirstOrDefault(w=>Has(text,w));
            if(word!=null)return word;
            if(Groups && (channel=="LFG" || channel=="LookingForGroup" || recruit.IsMatch(text)))return "Group";
            if(channel!="Trade")return null;
            if(Books && (Has(text,"skill book") || Has(text,"skillbook") || Has(text,"ability book") || Has(text,"book of ") || Discovery.Data.Books.Any(title=>Has(text,title))))return "Skill book";
            if(Wish && wishes.Any(w=>Has(text,w)))return "Wishlist";
            if(Missing && needs.Any(w=>Has(text,w)))return "Material";
            return null;
        }
    }
    internal sealed class TripStop {
        internal string Area,Title,Hint,Key,Via;
        internal Action Open;
        internal bool Done;
        internal static List<TripStop> Route(List<TripStop> tasks,string start,IEnumerable<string> teleports){
            var result=new List<TripStop>();
            var left=tasks.GroupBy(t=>t.Area).ToDictionary(g=>g.Key,g=>g.ToList());
            while(left.Count>0){
                var steps=new Dictionary<string,int>{{start,0}};
                var via=new Dictionary<string,string>{{start,"Here"}};
                var queue=new Queue<string>();queue.Enqueue(start);
                while(queue.Count>0){
                    var from=queue.Dequeue();string[] links;
                    if(!Discovery.Data.Roads.TryGetValue(from,out links))links=new string[0];
                    foreach(string to in links.Concat(from==start?teleports:Enumerable.Empty<string>())){
                        if(steps.ContainsKey(to))continue;
                        steps[to]=steps[from]+1;
                        via[to]=from==start?(links.Contains(to)?"Walk":"Teleport"):via[from]+" → "+from;
                        queue.Enqueue(to);
                    }
                }
                string next=left.Keys.OrderBy(k=>steps.ContainsKey(k)?steps[k]:int.MaxValue).ThenBy(k=>k).First();
                foreach(var t in left[next]){t.Via=via.ContainsKey(next)?via[next]:"Route unknown";result.Add(t);}
                start=next;left.Remove(next);
            }
            return result;
        }
    }
}
