using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
namespace GorgonProdigy {
    // These are estimates from combat events, never a claim that a cast landed
    // or lasted its full duration. Only accept a named recipient and a known rank.
    public sealed class Cast {
        public string Name;
        public int Icon;
        public long Start,End;
        public string Note;
        public string Remaining(long now){
            long seconds=Math.Max(0,End-now);
            return seconds>=60?(seconds/60)+"m "+(seconds%60).ToString("00")+"s":seconds+"s";
        }
    }
    public sealed class Effects {
        readonly Dictionary<int,Cast> casts=new Dictionary<int,Cast>();
        static readonly Regex Ability=new Regex(@"^\[Combat\] [^:\r\n]+: (.+?)(?: (\d+))? on ([^!\r\n]+)!$",RegexOptions.Compiled);
        public void Clear(){casts.Clear();}
        public void Dismiss(Cast cast){
            Cast current;
            if(casts.TryGetValue(cast.Icon,out current) && current==cast)casts.Remove(cast.Icon);
        }
        public List<Cast> Active(long now){
            return casts.Values.Where(c=>c.Start<=now && c.End>now).OrderBy(c=>c.End).ToList();
        }
        public void Read(string line,string recipient,string stamp) {
            var match=Ability.Match(line);
            if(!match.Success || match.Groups[3].Value!=recipient)return;
            int rank=1;
            if(match.Groups[2].Success && !Int32.TryParse(match.Groups[2].Value,out rank))return;
            if(rank<1)return;
            string name=match.Groups[1].Value;
            string note=null;
            int icon,time,limit=1;
            // English ability labels and base durations from v494 abilities / effects.
            switch(name){
                case "Unfetter":name="Unfettered";icon=3667;limit=3;time=5+5*rank;break;
                case "Lend Grace":icon=3606;time=10;limit=7;break;
                case "Toxic Flesh":icon=3607;time=30;limit=13;break;
                case "Moment of Resolve":icon=3670;time=8;limit=12;break;
                case "Haste Concoction":
                    icon=2172;limit=8;
                    if(rank>limit)return;
                    time=new[]{6,8,10,11,12,13,14,15}[rank-1];break;
                case "Healing Mist":
                    // Mini-golems use the same English label for an instant heal.
                    if(line.Substring(9,line.IndexOf(": ",9,StringComparison.Ordinal)-9).IndexOf("golem",StringComparison.OrdinalIgnoreCase)>=0)return;
                    icon=2175;time=30;limit=13;note="Health recovery only. The armor effect is shorter.";break;
                case "Mutation: Extra Skin":icon=2179;time=3600;limit=13;break;
                case "Mutation: Extra Heart":icon=2182;time=3600;limit=13;break;
                case "Mutation: Extra Toes":icon=2183;time=3600;limit=12;break;
                case "Tether Soul":
                    name="Tethered Soul";icon=3736;time=3600;limit=3;
                    note="Maximum duration. Protection ends when a linked ally dies. Dismiss if consumed.";break;
                case "Gallop":icon=3837;time=15;break;
                case "Canter":icon=3836;time=15;break;
                case "Coax":name="Coaxed";icon=3832;time=3;break;
                case "Psi Health Wave":name="Health Wave";icon=3746;time=60;limit=10;break;
                case "Psi Power Wave":name="Power Wave";icon=3203;time=60;limit=10;break;
                case "Psi Armor Wave":name="Armor Wave";icon=3202;time=60;limit=10;break;
                case "Psi Adrenaline Wave":name="Adrenaline Wave";icon=3204;time=60;limit=9;break;
                default:return;
            }
            if(rank>limit)return;
            long start=Skill.TimeCode(stamp);
            if(start==0)return;
            if(icon==3837 || icon==3836){casts.Remove(3837);casts.Remove(3836);}
            if(name.StartsWith("Mutation: ",StringComparison.Ordinal)){
                casts.Remove(2179);casts.Remove(2182);casts.Remove(2183);
            }
            casts[icon]=new Cast{Icon=icon,Name=name,Start=start,End=start+time,Note=note};
        }
    }
}
