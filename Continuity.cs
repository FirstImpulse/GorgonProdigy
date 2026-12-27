using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        // Keep only root browsers. Their closures hold filters, never a visual
        // subtree, an unsaved editor or a navigation stack for another player.
        static readonly HashSet<string> returnPages=new HashSet<string>(
            "items inventory prices profit recent recipes xpplan ready uses collection journal orders favor timers universal npcs quests gifts areas places beasts windows trends".Split(' '));
        readonly Dictionary<string,ToolPage> browsers=new Dictionary<string,ToolPage>();
        void RememberBrowser(){
            if(page!=10 || tool==null || tool.Browser==null)return;
            if(tool.Dismiss!=null){browsers.Remove(tool.Browser);return;}
            tool.Scroll=F<ScrollViewer>("ToolScroll").VerticalOffset;
            browsers[tool.Browser]=tool;
        }
        bool ResumeBrowser(Destination link){
            ToolPage next;
            if(!browsers.TryGetValue(link.Id,out next))return false;
            if(page!=10){ClearMenu();Panel(10);}
            if(tool!=null){tool.Scroll=F<ScrollViewer>("ToolScroll").VerticalOffset;pages.Push(tool);}
            ShowTool(next);return true;
        }

        sealed class JournalView {
            internal string Area,Query;
            internal DateTime? Date;
            internal long Session;
            internal int Page,Tab;
            internal bool Filters,OtherSources;
            internal double Scroll;
        }
        readonly Dictionary<int,JournalView> journalViews=new Dictionary<int,JournalView>();
        void RememberJournal(){
            if(fromSession || lootTab==3 || lootType!=0 || filterChoice!=null || lootMob!=null || savedView || goalEditing || catalogOpen)return;
            journalViews[lootTab==2?2:0]=new JournalView{Tab=lootTab,Page=lootPage,Area=lootArea,Session=lootSession,Date=lootDate,
                Query=Box("LootQuery").Text,Filters=filtersOpen,OtherSources=otherSources,Scroll=F<ScrollViewer>("LootScroll").VerticalOffset};
        }
        void ResumeJournal(int tab){
            JournalView view;
            if(!journalViews.TryGetValue(tab,out view)){lootTab=tab;return;}
            lootTab=view.Tab;lootPage=view.Page;lootArea=view.Area;lootDate=view.Date;lootSession=view.Session;
            filtersOpen=view.Filters;otherSources=view.OtherSources;
            changingLoot=true;Box("LootQuery").Text=view.Query;changingLoot=false;
        }

        sealed class Removed {
            internal string Message;
            internal DateTime Until;
            internal Func<bool> Restore;
        }
        readonly List<Removed> removals=new List<Removed>();
        void InvalidateGoals(){
            FieldPanel panel;
            if(panels.TryGetValue("Dashboard",out panel))panel.Key=null;
        }
        void OfferUndo(string message,Func<bool> restore){
            undoFeedback=DateTime.MinValue;Vis("UndoButton",true);
            if(removals.Count>=8)removals.RemoveAt(0);
            removals.Add(new Removed{Message=message,Until=DateTime.UtcNow.AddMinutes(1),Restore=restore});
            ShowUndo();
        }
        void ShowUndo(){
            removals.RemoveAll(x=>x.Until<DateTime.UtcNow);
            Vis("UndoBar",removals.Count!=0);
            if(removals.Count>0)Tx("UndoText").Text=removals.Last().Message;
        }
        void UndoRemoval(){
            ShowUndo();
            if(removals.Count==0)return;
            var change=removals.Last();removals.Remove(change);
            bool restored=change.Restore();ShowUndo();
            if(!restored){
                Tx("UndoText").Text="Already changed. Kept the newer entry.";
                Vis("UndoBar",true);Vis("UndoButton",false);
                undoFeedback=DateTime.UtcNow.AddSeconds(4);return;
            }
            projectRevision++;adventureRevision++;goalRevision=-1;fieldSecond=-1;InvalidateGoals();
            Remember();
            if(page==10 && tool!=null && AcceptNumbers())DrawTool(false);
            if(page==9 && !goalEditing)DrawLoot(false);
            if(page==7 && farmTab==0 && active!=null)DrawFarmGoals(DateTime.Now);
            if(page==0)Refresh();
        }
        DateTime undoFeedback;
        void TickUndo(){
            if(undoFeedback!=DateTime.MinValue && DateTime.UtcNow>=undoFeedback){
                Vis("UndoButton",true);undoFeedback=DateTime.MinValue;ShowUndo();
            }
            if(removals.Count>0 && removals.Last().Until<DateTime.UtcNow)ShowUndo();
        }
        void RemoveTask(Errand task){
            var owner=Plans;int index=owner.Tasks.IndexOf(task);
            if(index<0)return;
            owner.Tasks.RemoveAt(index);
            OfferUndo("Removed "+task.Label,()=>{
                if(owner.Pinned(task.Kind,task.Key))return false;
                owner.Tasks.Insert(Math.Min(index,owner.Tasks.Count),task);return true;
            });
        }
        void ToggleTaskPin(string kind,string key,string label){
            var prior=Plans.Tasks.FirstOrDefault(t=>t.Kind==kind && t.Key==key);
            if(prior==null)Plans.Toggle(kind,key,label);else RemoveTask(prior);
            AdventureChanged();
        }
        void RemoveOrder(string key){
            var owner=Plans;int index=owner.Shopping.IndexOf(key);
            if(index<0)return;
            owner.Shopping.RemoveAt(index);
            OfferUndo("Removed order supplies",()=>{
                if(owner.Shopping.Contains(key))return false;
                owner.Shopping.Insert(Math.Min(index,owner.Shopping.Count),key);return true;
            });
        }
        void RemoveRecipe(ShoppingList saved){
            int index=prefs.Field.Shopping.IndexOf(saved),project=Crafts.Project;
            if(index<0)return;
            prefs.Field.Shopping.RemoveAt(index);
            if(project==saved.Recipe || ProjectLists().Count==0)Crafts.Project=0;
            OfferUndo("Removed saved recipe",()=>{
                if(ProjectLists().Any(x=>x.Recipe==saved.Recipe))return false;
                prefs.Field.Shopping.Insert(Math.Min(index,prefs.Field.Shopping.Count),saved);
                if(Crafts.Project==0)Crafts.Project=project;
                return true;
            });
        }
    }
}
