using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Web.Script.Serialization;

namespace GorgonProdigy {
    // A storage report is a dated snapshot. The game does not give pickup receipts
    // a unique item ID, so a saved copy must never be joined to a kill by name.
    internal sealed class GearReport {
        public string Report {get;set;}
        public string Character {get;set;}
        public string ServerName {get;set;}
        public string Timestamp {get;set;}
        public int InventoryCapacity {get;set;}
        public Dictionary<string,int> StorageCapacities {get;set;}
        internal readonly Dictionary<string,int> UsedSlots=new Dictionary<string,int>();
        internal readonly Dictionary<string,int> Capacity=new Dictionary<string,int>();
        public List<SavedGear> Items {get;set;}
        internal DateTime At;
        internal readonly Dictionary<int,long> Owned=new Dictionary<int,long>();
        internal readonly Dictionary<int,int> Stacks=new Dictionary<int,int>();
        internal readonly Dictionary<int,Dictionary<string,long>> Places=new Dictionary<int,Dictionary<string,long>>();
        internal long Count(int type){long n;return Owned.TryGetValue(type,out n)?n:0;}
        static IEnumerable<string> StorageFiles(string folder,Character owner){
            if(owner==null || String.IsNullOrWhiteSpace(folder))return Enumerable.Empty<string>();
            var parent=Directory.GetParent(folder.TrimEnd('\\','/'));
            if(parent==null)return Enumerable.Empty<string>();
            string dir=Path.Combine(parent.FullName,"Reports");
            if(!Directory.Exists(dir))return Enumerable.Empty<string>();
            string prefix=owner.Name+"_"+owner.Server+"_items_";
            return Directory.GetFiles(dir,"*_items_*.json")
                .Where(f=>Path.GetFileName(f).StartsWith(prefix,StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(f=>f,StringComparer.OrdinalIgnoreCase);
        }
        internal static string Stamp(string folder,Character owner){
            var file=StorageFiles(folder,owner).FirstOrDefault();
            return file==null?"":file+"|"+File.GetLastWriteTimeUtc(file).Ticks+"|"+new FileInfo(file).Length;
        }
        internal static GearReport Latest(string folder,Character owner){
            foreach(var file in StorageFiles(folder,owner)){
                using(var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
                using(var input=new StreamReader(stream)){
                    if(stream.Length>16777216)throw new InvalidDataException();
                    var snapshot=Parse(input.ReadToEnd(),owner);
                    if(snapshot!=null)return snapshot;
                }
            }
            return null;
        }
        internal static List<GearReport> Account(string folder,string server){
            var reports=new Dictionary<string,GearReport>(StringComparer.OrdinalIgnoreCase);
            var parent=Directory.GetParent(folder.TrimEnd('\\','/'));
            if(parent==null)return reports.Values.ToList();
            string dir=Path.Combine(parent.FullName,"Reports");
            if(!Directory.Exists(dir))return reports.Values.ToList();
            foreach(string path in Directory.GetFiles(dir,"*_items_*.json")){
                if(Path.GetFileName(path).IndexOf("_"+server+"_items_",StringComparison.OrdinalIgnoreCase)<0)continue;
                try{
                    using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
                    using(var reader=new StreamReader(stream)){
                        if(stream.Length>16777216)continue;
                        var g=Parse(reader.ReadToEnd(),null);
                        if(g==null || !String.Equals(g.ServerName,server,StringComparison.OrdinalIgnoreCase))continue;
                        GearReport old;
                        if(!reports.TryGetValue(g.Character,out old) || g.At>old.At)reports[g.Character]=g;
                    }
                }catch(IOException){continue;}
                catch(UnauthorizedAccessException){continue;}
                catch(ArgumentException){continue;}
                catch(InvalidOperationException){continue;}
                catch(FormatException){continue;}
                catch(OverflowException){continue;}
            }
            return reports.Values.OrderBy(x=>x.Character).ToList();
        }
        internal static GearReport Parse(string json,Character owner){
            var report=new JavaScriptSerializer{MaxJsonLength=16777216,RecursionLimit=16}.Deserialize<GearReport>(json);
            if(report==null || report.Report!="Storage" || report.Items==null ||
                String.IsNullOrEmpty(report.Character) || String.IsNullOrEmpty(report.ServerName) ||
                owner!=null && (!String.Equals(report.Character,owner.Name,StringComparison.OrdinalIgnoreCase) ||
                !String.Equals(report.ServerName,owner.Server,StringComparison.OrdinalIgnoreCase)))return null;
            DateTime at;
            if(!DateTime.TryParse(report.Timestamp,CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal,out at))return null;
            report.At=at.ToLocalTime();
            if(report.InventoryCapacity>0)report.Capacity["Inventory"]=report.InventoryCapacity;
            if(report.StorageCapacities!=null)foreach(var slot in report.StorageCapacities)
                if(slot.Value>0)report.Capacity[Sheet.ShowName(slot.Key.TrimStart('*'))]=slot.Value;
            foreach(var row in report.Items.Where(x=>x!=null && x.TypeID>0)){
                int used;report.UsedSlots.TryGetValue(row.Place,out used);report.UsedSlots[row.Place]=used+1;
                long amount=Math.Max(1,row.StackSize);
                int stacks;report.Stacks.TryGetValue(row.TypeID,out stacks);report.Stacks[row.TypeID]=stacks+1;
                report.Owned[row.TypeID]=report.Count(row.TypeID)+amount;
                Dictionary<string,long> locations;
                if(!report.Places.TryGetValue(row.TypeID,out locations))report.Places[row.TypeID]=locations=new Dictionary<string,long>();
                long previous;locations.TryGetValue(row.Place,out previous);locations[row.Place]=previous+amount;
            }
            report.Items.RemoveAll(x=>x==null || x.TypeID<=0 || (String.IsNullOrEmpty(x.Slot) && String.IsNullOrEmpty(x.TSysImbuePower)));
            foreach(var item in report.Items){
                item.Exported=report.At;
                if(String.IsNullOrWhiteSpace(item.Name)){
                    var info=LootItem.Find(item.TypeID);item.Name=info==null?"Item #"+item.TypeID:info.Name;
                }
                if(item.TSysPowers==null)item.TSysPowers=new List<GearPower>();
                item.TSysPowers.RemoveAll(x=>x==null || String.IsNullOrEmpty(x.Power));
            }
            return report;
        }
    }
    internal sealed class SavedGear {
        public string StorageVault {get;set;}
        public bool IsInInventory {get;set;}
        public int StackSize {get;set;}
        internal string Place {get{return IsInInventory?"Inventory":String.IsNullOrEmpty(StorageVault)?"Unspecified":Sheet.ShowName(StorageVault.TrimStart('*'));}}
        public int TypeID {get;set;}
        public string Name {get;set;}
        public string Rarity {get;set;}
        public string Slot {get;set;}
        public string Crafter {get;set;}
        public string AttunedTo {get;set;}
        public int Level {get;set;}
        public int? CraftPoints {get;set;}
        public double? Durability {get;set;}
        public double? Value {get;set;}
        public bool IsAugmented {get;set;}
        public string TSysImbuePower {get;set;}
        public int TSysImbuePowerTier {get;set;}
        public List<GearPower> TSysPowers {get;set;}
        public int? TransmuteCount {get;set;}
        public int? DyeCount {get;set;}
        internal DateTime Exported;
        internal string DateLabel {get{return Exported.ToString("MMM d, yyyy  HH:mm",CultureInfo.InvariantCulture);}}
        // On augmented equipment the export appends the augment to the power list.
        // Standalone augment items have an explicit imbue power instead.
        internal GearPower Augment {
            get {
                if(!String.IsNullOrEmpty(TSysImbuePower))return new GearPower{Power=TSysImbuePower,Tier=TSysImbuePowerTier};
                return IsAugmented?TSysPowers.LastOrDefault():null;
            }
        }
        internal IEnumerable<GearPower> Enchantments {
            get {var augment=Augment;return TSysPowers.Where(x=>x!=augment);}
        }
        internal string Requirements(LootItem item){
            var needs=new List<string>();
            foreach(var group in Enchantments.Where(p=>p.Required>0 && p.Skill!="").GroupBy(p=>p.Skill))
                needs.Add(group.Key+" Level "+group.Max(x=>x.Required));
            if(item!=null && item.Needs!="" && (!item.DefaultRequirements || needs.Count==0))needs.Add(item.Needs);
            return String.Join(" and ",needs.Distinct());
        }
    }
    internal sealed class GearPower {
        public string Power {get;set;}
        public int Tier {get;set;}
        // Decompress only when a saved copy is inspected. Keep the tier strings
        // intact until needed, since most reports reference very few of them.
        static readonly Lazy<Dictionary<string,string>> catalog=new Lazy<Dictionary<string,string>>(()=>{
            var map=new Dictionary<string,string>(StringComparer.Ordinal);
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("LootPowers.gz"))
            using(var reader=new StreamReader(new GZipStream(stream,CompressionMode.Decompress))){
                string line;
                while((line=reader.ReadLine())!=null){
                    int tab=line.IndexOf('\t');map.Add(line.Substring(0,tab),line.Substring(tab+1));
                }
            }
            return map;
        });
        string[] fields;
        string[] Fields {
            get {
                if(fields==null){
                    string record;
                    fields=catalog.Value.TryGetValue(Power+"/"+Tier,out record)?record.Split('\t'):
                        new[]{"0","","0","~"+Sheet.ShowName(Power)+"  (tier "+Tier+", no v494 data)"};
                }
                return fields;
            }
        }
        internal int Level {get{return int.Parse(Fields[0],CultureInfo.InvariantCulture);}}
        internal string Skill {get{return Fields[1];}}
        internal int Required {get{return int.Parse(Fields[2],CultureInfo.InvariantCulture);}}
        internal string Effects {get{return Fields[3];}}
    }
}
