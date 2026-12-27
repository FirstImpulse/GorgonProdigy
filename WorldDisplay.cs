using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        static Discovery World {get{return Discovery.Data;}}
        bool Fold(string name,int count,bool open=true){
            if(count==0)return false;
            return Disclosure(name,open,"    "+Num(count));
        }
        bool Disclosure(string name,bool open,string suffix=""){
            bool show=open!=tool.Folds.Contains(name);
            var b=Chip((show?"▾   ":"▸   ")+name+suffix,show,()=>{
                if(!AcceptNumbers())return;
                if(!tool.Folds.Remove(name))tool.Folds.Add(name);
                DrawTool(false);
            });
            b.HorizontalContentAlignment=HorizontalAlignment.Left;b.Margin=new Thickness(0,6,0,4);
            LootRows.Children.Add(b);return show;
        }
        void RightMenu(FrameworkElement owner,params Tuple<string,Action>[] links){
            var menu=new ContextMenu{Background=Surface("CardBrush"),Foreground=Surface("TextInk"),BorderBrush=Surface("Separator")};
            foreach(var link in links){
                var item=new MenuItem{Header=link.Item1,Foreground=Surface("TextInk"),Background=Surface("CardBrush")};
                item.Click+=delegate{link.Item2();};menu.Items.Add(item);
            }
            owner.ContextMenu=menu;
        }
        static Tuple<string,Action> Option(string name,Action click){return Tuple.Create(name,click);}
        void RecipeMenu(FrameworkElement row,Recipe r){
            RightMenu(row,Option("Open recipe",()=>Materials(r,0)),Option("How to learn",()=>Learn(r)),
                Option("Compare costs",()=>BreakEven(r)),Option(Crafts.Stars.Contains(r.Id)?"Remove star":"Star recipe",()=>{
                    if(!Crafts.Stars.Remove(r.Id))Crafts.Stars.Add(r.Id);Remember();DrawTool(false);
                }));
        }
        void ItemMenu(FrameworkElement row,int id){
            RightMenu(row,Option("Item details",()=>ItemDetails(id)),Option("Recipes using this",()=>Browse(new CraftFilter(),0,id)),
                Option("Record price",()=>PricePage(id)),Option("Who likes this?",()=>GiftFans(id)));
        }
        void Learn(Recipe r){
            Navigate("How to learn",()=>{
                LootHeading(r.Name,RecipeSkill(r));
                var sources=World.Sources[r.Id].ToList();
                if(sources.Count==0)Detail("No source is listed for this recipe.");
                foreach(var e in sources){
                    var npc=World.People.FirstOrDefault(x=>x.Key==e.Npc);
                    var quest=World.Quests.FirstOrDefault(x=>x.Id==e.Quest);
                    GuideSkill skill;
                    if(npc!=null)LootRow(npc.Name,e.Kind,npc.Area,()=>NpcPage(npc));
                    else if(e.Item>0)LootRow(e.Name,"Item","Open this item for sources.",()=>ItemDetails(e.Item),e.Item);
                    else if(quest!=null)QuestRow(quest);
                    else if(World.BySkill.TryGetValue(e.Skill,out skill))LootRow(skill.Name,"Skill unlock",
                        e.Level>0?"Automatically learned at level "+e.Level:"Check skill rewards in game.",()=>SkillPage(skill));
                    else Detail(e.Kind+"   ·   "+e.Name);
                }
                Foot("Catalog sources may require favor, skill levels or other conditions. Unreported recipes may already be learned.");
            });
        }
        void NpcRow(GuideNpc npc){
            LootRow(npc.Name,"",String.Join("   ·   ",new[]{npc.Area,String.Join(", ",npc.Roles.Take(4))}.Where(x=>x!="")),()=>NpcPage(npc));
        }
        void People(){
            Navigate("NPCs",()=>{
                ToolList(World.People.Where(n=>MatchesTool(n.Name) || MatchesTool(n.Area) || n.Roles.Any(MatchesTool) ||
                    n.Abilities.Any(MatchesTool) || World.Taught[n.Key].Any(e=>MatchesTool(FieldGuide.Data.Recipes[e.Id].Name)))
                    .OrderBy(n=>n.Name),NpcRow);
                Foot("Select a name for lessons, gift preferences and quests.");
            },"Name, area, service or skill");
        }
        void NpcPage(GuideNpc npc){
            Navigate("NPC details",()=>{
                LootHeading(npc.Name,npc.Area);
                if(MyJourney!=null && MyJourney.People.ContainsKey(npc.Key))
                    LootAction("My favor",true,()=>FriendPage(npc.Key));
                if(npc.Roles.Length>0)Detail(String.Join("  ·  ",npc.Roles),gold);
                if(npc.Notes!="")Detail(npc.Notes);
                if(Fold("Gifts",npc.Gifts.Length)){
                    foreach(var gift in npc.Gifts.OrderByDescending(x=>x.Wanted)){
                        string label=gift.Like+"   ·   "+gift.Name+(gift.Favor!=""?"   ·   "+gift.Favor:"");
                        if(gift.Items.Length==0)Detail(label);
                        else LootRow(label,"",Num(gift.Items.Length)+" catalog matches",()=>GiftItems(npc,gift));
                    }
                }
                var lessons=World.Taught[npc.Key].Where(x=>FieldGuide.Data.Recipes.ContainsKey(x.Id)).ToList();
                if(Fold("Recipe sources",lessons.Count,false))foreach(var e in lessons.OrderBy(x=>FieldGuide.Data.Recipes[x.Id].Level)){
                    var recipe=FieldGuide.Data.Recipes[e.Id];
                    var row=LootRow(recipe.Name,"",e.Kind+"   ·   "+RecipeSkill(recipe),()=>Materials(recipe,0));
                    RecipeMenu(row,recipe);
                }
                if(Fold("Ability training",npc.Abilities.Length,false))foreach(string name in npc.Abilities)Detail(name);
                var quests=World.Quests.Where(x=>!x.Hidden && (x.Npc==npc.Key || x.Favor==npc.Key)).ToList();
                if(Fold("Related quests",quests.Count,false))foreach(var q in quests)QuestRow(q);
                Foot("Training, gifts and hangouts can depend on favor and character progress.");
            });
        }
        void GiftItems(GuideNpc npc,GuideGift gift){
            Navigate("Gift ideas",()=>{
                LootMessage(npc.Name+"   ·   "+gift.Like+"   ·   "+gift.Name);
                ToolList(gift.Items.Select(LootItem.Find).Where(i=>i!=null && MatchesTool(i.Name))
                    .OrderByDescending(i=>storage==null?0:storage.Count(i.Id)).ThenBy(i=>i.Name),i=>ItemResult(i,()=>ItemDetails(i.Id)));
                Foot("Possible matches from catalog keywords. Check individual gift restrictions in game.");
            },"Search this gift category");
        }
        void Gifts(){
            Navigate("Find a gift",()=>{
                bool empty=tool.Query=="";
                if(empty)LootMessage("Pick an item to see who likes it. Items in storage appear first.");
                ToolList(LootItem.All.Where(i=>MatchesTool(i.Name)).OrderByDescending(i=>String.Equals(i.Name,tool.Query,StringComparison.OrdinalIgnoreCase))
                    .ThenByDescending(i=>storage==null?0:storage.Count(i.Id)).ThenBy(i=>i.Name),i=>ItemResult(i,()=>GiftFans(i.Id)));
            },"Search by item name");
        }
        void GiftFans(int id){
            Navigate("Who likes this?",()=>{
                LootHeading(ItemName(id),"Possible gifts by item keyword");
                var hits=World.People.Select(n=>new{Npc=n,Groups=n.Gifts.Where(g=>g.Items.Contains(id)).ToList()})
                    .Where(x=>x.Groups.Any(g=>g.Wanted)).OrderByDescending(x=>x.Groups.Any(g=>g.Like=="Love")).ThenBy(x=>x.Npc.Area);
                ToolList(hits,x=>LootRow(x.Npc.Name,"",x.Npc.Area+"   ·   "+String.Join(", ",x.Groups.Select(g=>g.Like+" "+g.Name+(g.Favor==""?"":" ("+g.Favor+")"))),
                    ()=>NpcPage(x.Npc)),"No matching gift preferences listed.");
                Foot("Use these as suggestions. Favor, conflicting preferences and individual items can change acceptance.");
            });
        }
        void QuestRow(GuideQuest q){
            LootRow(q.Name,"",String.Join("  ·  ",new[]{q.Area,String.Join(", ",q.Rewards.Take(2))}.Where(x=>x!="")),()=>QuestPage(q));
        }
        void Quests(){
            Navigate("Quests",()=>{
                ToolList(World.Quests.Where(q=>!q.Hidden && (MatchesTool(q.Name) || MatchesTool(q.Area) || q.Rewards.Any(MatchesTool) ||
                    MatchesTool(Sheet.ShowName(q.Npc.Replace("NPC_",""))))).OrderBy(q=>q.Name),QuestRow);
                Foot("Open a quest for your status, requirements and next steps.");
            },"Quest, area, NPC or reward");
        }
        void QuestPage(GuideQuest q){
            Navigate("Quest details",()=>{
                QuestHeader(q);
                foreach(var n in World.People.Where(x=>x.Key==q.Npc || x.Key==q.Favor))
                    LootRow(n.Name,"",n.Key==q.Npc?"Quest NPC":"Favor contact",()=>NpcPage(n));
                if(q.Notes!="")Detail(q.Notes);
                QuestLinks(q);
                if(Fold("Objectives",q.Steps.Length))foreach(string step in q.Steps)Detail(step);
                if(Fold("Rewards",q.Rewards.Length))foreach(string reward in q.Rewards)Detail(reward,gold);
                if(q.Rewards.Length==0)Detail("No itemized rewards listed.");
                foreach(var e in World.Lessons.Where(x=>x.Quest==q.Id))RecipeRow(FieldGuide.Data.Recipes[e.Id],0);
            });
        }
        void SkillPage(GuideSkill s){
            Navigate("Skill guide",()=>{
                LootHeading(s.Name,s.Notes);
                if(World.Rates.Any(x=>x.Skill==s.Key))LootAction("Plan XP",true,()=>PlanXP(s.Key));
                if(FieldGuide.Data.Recipes.Values.Any(r=>r.Skill==s.Name))LootAction("Recipes",false,()=>Browse(new CraftFilter{Skill=s.Name}));
                if(Fold("Level hints",s.Hints.Length))foreach(string h in s.Hints)Detail(h);
                var unlocks=World.Lessons.Where(x=>x.Skill==s.Key).OrderBy(x=>x.Level).ToList();
                if(Fold("Skill unlocks",unlocks.Count,false))foreach(var lesson in unlocks){
                    var r=FieldGuide.Data.Recipes[lesson.Id];
                    LootRow(r.Name,lesson.Level>0?"Level "+lesson.Level:"","",()=>Materials(r,0));
                }
                var people=World.People.Where(n=>n.Roles.Contains(s.Name)).ToList();
                if(Fold("Services",people.Count))foreach(var npc in people)NpcRow(npc);
                if(people.Count==0 && s.Hints.Length==0 && unlocks.Count==0)Detail("No additional training details listed.");
            });
        }
        sealed class SearchHit {
            internal string Title,Kind;
            internal Action Open;
            internal int Item;
            internal SearchHit(string title,string kind,Action action,int id=0){Title=title;Kind=kind;Open=action;Item=id;}
        }
        IEnumerable<SearchHit> Lookup(){
            foreach(var s in World.Skills.Where(x=>MatchesTool(x.Name)))yield return new SearchHit(s.Name,"Skill",()=>SkillPage(s));
            foreach(var n in World.People.Where(x=>MatchesTool(x.Name)))yield return new SearchHit(n.Name,"NPC",()=>NpcPage(n));
            foreach(var r in FieldGuide.Data.Recipes.Values.Where(x=>MatchesTool(x.Name)))yield return new SearchHit(r.Name,"Recipe",()=>Materials(r,0));
            foreach(var x in LootItem.All.Where(x=>MatchesTool(x.Name)))yield return new SearchHit(x.Name,"Item",()=>ItemDetails(x.Id),x.Id);
            foreach(var q in World.Quests.Where(x=>!x.Hidden && MatchesTool(x.Name)))yield return new SearchHit(q.Name,"Quest",()=>QuestPage(q));
        }
        void Universal(string query){
            string kind="All";
            Navigate("Search everything",()=>{
                foreach(string k in new[]{"All","Item","Recipe","Skill","NPC","Quest"})
                    LootAction(k,kind==k,()=>{kind=k;tool.Index=0;DrawTool();});
                if(tool.Query=="" && kind=="All"){LootMessage("Find items, recipes, skills, NPCs and quests in one place.");return;}
                ToolList(Lookup().Where(x=>kind=="All" || kind==x.Kind)
                    .OrderByDescending(x=>String.Equals(x.Title,tool.Query,StringComparison.OrdinalIgnoreCase))
                    .ThenByDescending(x=>x.Title.StartsWith(tool.Query,StringComparison.OrdinalIgnoreCase)).ThenBy(x=>x.Title),
                    x=>LootRow(x.Title,x.Kind,"",x.Open,x.Item));
            },"Search the game catalog");
            Box("ToolSearch").Text=query;Box("ToolSearch").Focus();
        }
    }
}
