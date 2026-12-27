using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        static readonly string[] orderText={"Default order","Name","Latest gain","XP per hour","XP gained","Progress","Skill level","Prodigy level","Token ETA"};
        static readonly string[] orderTips={"Restore the order of this view","Alphabetical order","Time of the most recent gain","XP per hour for the selected rate window",
            "XP earned this login","Percentage toward the next level or token","Current skill level","Prodigy level","Estimated time to the next token"};
        SkillView ListView {get{return prefs.XpMode==1?prefs.RegularView:prefs.ProdigyView;}}
        bool ListChanged {get{return ListView.Changed;}}
        bool syncingTools,runPinned,runTokens,reverseSession;
        string runQuery="";
        long shownXP;
        int shownTokens;
        bool RunFiltered {get{return runQuery.Trim().Length>0 || runPinned || (scope!=1 && runTokens);}}
        Popup skillMenu;
        void SetupListTools(){
            skillMenu=F<Popup>("SkillMenu");
            skillMenu.CustomPopupPlacementCallback=(size,target,offset)=>{
                double x=page==6?0:target.Width-size.Width;
                return new[]{
                    new CustomPopupPlacement(new Point(x,target.Height+3),PopupPrimaryAxis.Horizontal),
                    new CustomPopupPlacement(new Point(x,-size.Height-3),PopupPrimaryAxis.Horizontal)
                };
            };
            skillMenu.Opened+=delegate{
                // An outside click on the opener should dismiss the popup only once.
                skillMenu.PlacementTarget.IsHitTestVisible=false;
                if(!testing && win.IsActive)El("MenuCard").MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
            };
            skillMenu.Closed+=delegate{skillMenu.PlacementTarget.IsHitTestVisible=true;};
            El("MenuCard").PreviewKeyDown+=(o,e)=>{if(HandleListKey(e))e.Handled=true;};
            win.Deactivated+=delegate{CloseSkillMenu();};
            win.StateChanged+=delegate{CloseSkillMenu();};
            foreach(string id in new[]{"SortList","FilterList","SortRun","FilterRun"}){
                var button=Btn(id);
                bool filter=id.StartsWith("Filter");
                On(id,()=>ToggleSkillMenu(button,filter));
                button.PreviewKeyDown+=(o,e)=>{
                    if(e.Key==Key.Down && !skillMenu.IsOpen){ToggleSkillMenu(button,filter);e.Handled=true;}
                };
                button.IsVisibleChanged+=delegate{if(!button.IsVisible && skillMenu.PlacementTarget==button)CloseSkillMenu();};
            }
            var orderPanel=F<StackPanel>("ListOrder");
            foreach(SkillOrder key in Enum.GetValues(typeof(SkillOrder))){
                var order=key;
                var b=new Button{Style=(Style)win.FindResource("DropChoice"),Content=orderText[(int)order]};
                b.Click+=delegate{
                    CloseSkillMenu(true);
                    ListView.Sort(order);
                    ApplyList(true);
                };
                orderPanel.Children.Add(b);
            }
            On("LoginOnly",()=>{ListView.LoginOnly=!ListView.LoginOnly;ApplyList(true);});
            On("ActiveOnly",()=>{ListView.ActiveOnly=!ListView.ActiveOnly;ApplyList(true);});
            On("SpecialOnly",()=>{ListView.SpecialOnly=!ListView.SpecialOnly;ApplyList(true);});
            On("RunPinned",()=>{runPinned=!runPinned;ApplyRunFilter();});
            On("RunTokens",()=>{runTokens=!runTokens;ApplyRunFilter();});
            On("ClearFilters",()=>{
                if(page==6){ResetRunFilter();ApplyRunFilter();}
                else {ListView.ClearFilters();ApplyList(true);}
                if(!testing && win.IsActive)Box("FilterSearch").Focus();
            });
            Box("FilterSearch").TextChanged+=delegate{
                if(syncingTools)return;
                string query=Box("FilterSearch").Text;
                if(page==6){runQuery=query;ApplyRunFilter();}
                else if(page==0){ListView.Query=query;ApplyList(false);}
            };
        }
        void PrepareMenu(Button target,bool filter){
            if(skillMenu.PlacementTarget!=null)skillMenu.PlacementTarget.IsHitTestVisible=true;
            skillMenu.PlacementTarget=target;
            Vis("ListOrder",!filter && page==0);
            Vis("RunOrder",!filter && page==6);
            Vis("FilterOptions",filter);
            Vis("ListFlags",page==0);
            Vis("RunFlags",page==6);
        }
        void ToggleSkillMenu(Button target,bool filter){
            if(locked || confirmingExit)return;
            if(skillMenu.IsOpen && skillMenu.PlacementTarget==target){CloseSkillMenu(true);return;}
            CloseSkillMenu();
            PrepareMenu(target,filter);
            skillMenu.IsOpen=true;
        }
        void CloseSkillMenu(bool restoreFocus=false){
            if(skillMenu==null || !skillMenu.IsOpen)return;
            skillMenu.IsOpen=false;
            if(restoreFocus && !testing && win.IsActive)skillMenu.PlacementTarget.Focus();
        }
        bool HandleListKey(KeyEventArgs e){
            if(locked || (page!=0 && (page!=6 || renaming || runTab!="Skills" || displayedLogin==null || displayedLogin.Count==0)))return false;
            var box=Box("FilterSearch");
            if(e.Key==Key.F && Keyboard.Modifiers==ModifierKeys.Control){
                var target=Btn(page==0?"FilterList":"FilterRun");
                if(!skillMenu.IsOpen || skillMenu.PlacementTarget!=target)ToggleSkillMenu(target,true);
                box.Focus();box.SelectAll();
                return true;
            }
            if(!skillMenu.IsOpen || (e.Key!=Key.Escape && (e.Key!=Key.Enter || !box.IsKeyboardFocused)))return false;
            CloseSkillMenu(true);
            return true;
        }
        void ApplyList(bool save){
            F<ScrollViewer>(prefs.XpMode==1?"SkillLog":"Scroll").ScrollToTop();
            if(save)Remember();
            Refresh();
        }
        void DropButton(string id,bool activeFilter,string hint){
            var b=Btn(id);
            b.Background=activeFilter?Surface("ButtonBrush"):Brushes.Transparent;
            b.Foreground=activeFilter?gold:Surface("SoftInk");
            b.ToolTip=hint;
        }
        void MarkChoice(Button b,bool selected,string mark="✓"){
            b.Tag=selected?mark:"";
            b.Foreground=selected?gold:Surface("TextInk");
            b.Background=selected?Surface("ButtonBrush"):Brushes.Transparent;
        }
        void ShowFilter(string query,string hint,string results){
            var box=Box("FilterSearch");
            if(box.Text!=query){
                syncingTools=true;
                try{box.Text=query;}finally{syncingTools=false;}
            }
            Tx("FilterHint").Text=hint;
            Vis("FilterHint",query.Length==0);
            Tx("ResultCount").Text=results;
        }
        void ShowListTools(int count,int total){
            var v=ListView;
            bool regular=prefs.XpMode==1;
            string arrow=v.Ascending?"↑":"↓";
            string special=regular?"Level bar":"Has goal";
            var descriptions=new List<string>();
            if(v.LoginOnly)descriptions.Add("This login");
            if(v.ActiveOnly)descriptions.Add("Active");
            if(v.SpecialOnly)descriptions.Add(special);
            if(v.Query.Trim().Length>0)descriptions.Add("“"+v.Query.Trim()+"”");
            string results=count+" of "+total;
            DropButton("SortList",v.Order!=SkillOrder.Default,"Sort skills   ·   "+orderText[(int)v.Order]+(v.Order==SkillOrder.Default?"":" "+arrow));
            DropButton("FilterList",v.Filtered,"Filter skills   ·   Ctrl + F"+(v.Filtered?"\n"+results+"   ·   "+String.Join("   ·   ",descriptions):""));
            if(v.Filtered && count==0 && total>0 && feed!=null && feed.Issue==null)
                Tx("Empty").Text="No matching skills in this view.\nChoose Filter → Clear filters to see them all.";
            if(page!=0)return;
            ShowFilter(v.Query,"Find in "+new[]{"Recent","Pinned","All",prefs.ShowAtText+"%+"}[mode]+"…",results);
            var order=F<StackPanel>("ListOrder").Children;
            for(int i=0;i<order.Count;i++){
                var b=(Button)order[i];
                b.Visibility=regular && i>(int)SkillOrder.Level?Visibility.Collapsed:Visibility.Visible;
                bool selected=(int)v.Order==i;
                MarkChoice(b,selected,i==0?"✓":arrow);
                b.ToolTip=orderTips[i]+(selected && i>0?". Select again to reverse.":"");
            }
            Btn("SpecialOnly").Content=special;
            Btn("SpecialOnly").ToolTip=regular?"Has a known balance toward the next level":"Has a Prodigy token goal";
            Btn("ActiveOnly").ToolTip="Currently earning XP   ·   "+Period;
            MarkChoice(Btn("LoginOnly"),v.LoginOnly);MarkChoice(Btn("ActiveOnly"),v.ActiveOnly);MarkChoice(Btn("SpecialOnly"),v.SpecialOnly);
        }
        void ResetRunFilter(){
            runQuery="";runPinned=runTokens=false;
            drawnSessionXP=-1;
        }
        void ApplyRunFilter(){
            drawnSessionXP=-1;
            F<ScrollViewer>("SessionScroll").ScrollToTop();
            ShowSession();Layout();
        }
        bool IncludeGain(SessionGain row){
            return SkillView.Match(row.Name,runQuery) && (!runPinned || active.Pinned(row.Name,prefs)) &&
                (!runTokens || scope==1 || row.Tokens>0);
        }
        void ShowRunTools(LoginSummary login){
            bool available=login!=null && login.Count>0;
            bool filtered=available && RunFiltered;
            string arrow=(sessionSort==SessionSort.Name)!=reverseSession?"↑":"↓";
            string sort=sessionSort+" "+arrow;
            DropButton("SortRun",sessionSort!=SessionSort.XP || reverseSession,"Sort session skills   ·   "+sort);
            foreach(SessionSort key in Enum.GetValues(typeof(SessionSort))){
                var b=Btn("Order"+key);
                MarkChoice(b,key==sessionSort,arrow);
                b.ToolTip=key==sessionSort?"Select again to reverse the order":"Sort by "+key;
            }
            Vis("RunTokens",scope!=1);
            MarkChoice(Btn("RunPinned"),runPinned);MarkChoice(Btn("RunTokens"),runTokens);
            string results=sessionLines.Count+" of "+(available?login.Count:0);
            ShowFilter(runQuery,"Find a skill…",results);
            var summary=new List<string>();
            if(filtered){
                summary.Add(sessionLines.Count==0?"No matching skills":results+" skills");
                if(runPinned)summary.Add("Pinned");
                if(runTokens)summary.Add("Earned tokens");
                if(runQuery.Trim().Length>0)summary.Add("“"+runQuery.Trim()+"”");
            }
            var details=String.Join("   ·   ",summary);
            DropButton("FilterRun",filtered,"Filter session skills   ·   Ctrl + F"+(filtered?"\n"+details:""));
            Tx("RunMatches").Text=filtered?(sessionLines.Count==0?"No matches":results+" skills"):sort;
            Tx("RunMatches").ToolTip=filtered?details:sort;
            Vis("SessionScroll",sessionLines.Count>0);
            Btn("OpenShare").IsEnabled=sessionLines.Count>0;
            Btn("OpenShare").Opacity=sessionLines.Count>0?1:.4;
            Tx("SessionUnit").Text=(filtered?"FILTERED ":"")+ScopeName.ToUpperInvariant();
            Tx("SessionTotal").Text=Num(shownXP);
            Tx("SessionTokens").Text=TokenCount(shownTokens);
        }
    }
}
