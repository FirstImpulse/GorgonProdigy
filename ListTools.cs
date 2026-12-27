using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        static readonly string[] orderText={"","Name","Latest","XP/h","XP gained","Progress","Level","Prodigy","ETA"};
        static readonly string[] orderTips={"","Alphabetical order","Time of the most recent gain","XP per hour for the selected rate window",
            "XP earned this login","Percentage toward the next level or token","Current skill level","Prodigy level","Estimated time to the next token"};
        bool listOpen,syncingTools;
        SkillView ListView {get{return prefs.XpMode==1?prefs.RegularView:prefs.ProdigyView;}}
        bool ListChanged {get{return ListView.Changed;}}
        bool runToolsOpen,runPinned,runTokens,reverseSession;
        string runQuery="";
        long shownXP;
        int shownTokens;
        bool RunFiltered {get{return runQuery.Trim().Length>0 || runPinned || (scope!=1 && runTokens);}}
        void SetupListTools(){
            On("ListTools",()=>OpenListTools(!listOpen));
            On("ListDone",()=>OpenListTools(false));
            Tx("ListDescription").MouseLeftButtonUp+=delegate{OpenListTools(true);};
            On("ClearList",ResetList);On("ResetList",ResetList);
            On("LoginOnly",()=>{ListView.LoginOnly=!ListView.LoginOnly;ApplyList(true);});
            On("ActiveOnly",()=>{ListView.ActiveOnly=!ListView.ActiveOnly;ApplyList(true);});
            On("SpecialOnly",()=>{ListView.SpecialOnly=!ListView.SpecialOnly;ApplyList(true);});
            var panel=F<UniformGrid>("ListOrder");
            foreach(SkillOrder value in Enum.GetValues(typeof(SkillOrder))){
                if(value==SkillOrder.Default)continue;
                var order=value;
                var b=new Button{Style=(Style)win.FindResource("Choice"),Tag=order,
                    ToolTip=orderTips[(int)order]+". Select again to reverse."};
                b.Click+=delegate{ListView.Sort(order);ApplyList(true);};
                panel.Children.Add(b);
            }
            Box("ListSearch").TextChanged+=delegate{
                if(syncingTools)return;
                ListView.Query=Box("ListSearch").Text;ApplyList(false);
            };
            On("FilterRun",()=>OpenRunTools(!runToolsOpen));
            On("ClearRun",ClearRunFilters);On("ClearRunSummary",ClearRunFilters);
            On("RunPinned",()=>{runPinned=!runPinned;ApplyRunFilter();});
            On("RunTokens",()=>{runTokens=!runTokens;ApplyRunFilter();});
            Box("RunSearch").TextChanged+=delegate{
                if(syncingTools)return;
                runQuery=Box("RunSearch").Text;ApplyRunFilter();
            };
        }
        void ResetList(){
            ListView.Reset();ApplyList(true);
        }
        void ApplyList(bool save){
            F<ScrollViewer>(prefs.XpMode==1?"SkillLog":"Scroll").ScrollToTop();
            if(save)Remember();
            Refresh();
        }
        void OpenListTools(bool open){
            listOpen=open;
            Refresh();
            if(open){Box("ListSearch").Focus();Box("ListSearch").SelectAll();}
            else Btn("ListTools").Focus();
        }
        bool HandleListKey(KeyEventArgs e){
            if(locked || (page!=0 && (page!=6 || renaming || runTab!="Skills" || displayedLogin==null || displayedLogin.Count==0)))return false;
            if(e.Key==Key.F && Keyboard.Modifiers==ModifierKeys.Control){
                if(page==0)OpenListTools(true);else OpenRunTools(true);
                return true;
            }
            if(page==0?!listOpen:!runToolsOpen)return false;
            var box=Box(page==0?"ListSearch":"RunSearch");
            if(e.Key!=Key.Escape && (e.Key!=Key.Enter || !box.IsKeyboardFocused))return false;
            if(e.Key==Key.Escape && box.Text.Length>0)box.Clear();
            else if(page==0)OpenListTools(false);else OpenRunTools(false);
            return true;
        }
        void ToolButton(string id,string icon,bool expanded,bool activeFilter){
            Btn(id).Background=expanded?chosen:Brushes.Transparent;
            F<Path>(icon).Stroke=expanded || activeFilter?gold:Surface("SoftInk");
        }
        void SyncQuery(string id,string value){
            if(Box(id).Text==value)return;
            syncingTools=true;
            try{Box(id).Text=value;}finally{syncingTools=false;}
        }
        void ShowListTools(int count,int total){
            var v=ListView;
            bool regular=prefs.XpMode==1;
            ToolButton("ListTools","ListGlyph",listOpen,v.Changed);
            Vis("ListOptions",listOpen);Vis("ListSummary",!listOpen && v.Changed);
            string arrow=v.Ascending?" ↑":" ↓";
            string special=regular?"Level bar":"Has goal";
            var descriptions=new List<string>();
            if(v.Order!=SkillOrder.Default)descriptions.Add(orderText[(int)v.Order]+arrow);
            if(v.LoginOnly)descriptions.Add("This login");
            if(v.ActiveOnly)descriptions.Add("Active");
            if(v.SpecialOnly)descriptions.Add(special);
            if(v.Query.Trim().Length>0)descriptions.Add("“"+v.Query.Trim()+"”");
            string results=count+" of "+total;
            if(v.Filtered)descriptions.Insert(0,results);
            Tx("ListDescription").ToolTip=Tx("ListDescription").Text=String.Join("   ·   ",descriptions);
            if(v.Filtered && count==0 && total>0 && feed!=null && feed.Issue==null)
                Tx("Empty").Text="No matching skills in this view.\nChange the filters or choose Reset.";
            if(!listOpen)return;
            SyncQuery("ListSearch",v.Query);
            Tx("ListHint").Text="Find in "+new[]{"Recent","Pinned","All",prefs.ShowAtText+"%+"}[mode]+"…";
            Vis("ListHint",v.Query.Length==0);
            Tx("ResultCount").Text=results+" skills";
            var order=F<UniformGrid>("ListOrder");
            order.Columns=regular?3:4;
            foreach(Button b in order.Children){
                var key=(SkillOrder)b.Tag;
                bool selected=v.Order==key;
                b.Visibility=regular && key>SkillOrder.Level?Visibility.Collapsed:Visibility.Visible;
                b.Content=orderText[(int)key]+(selected?arrow:"");
                b.Background=selected?chosen:Brushes.Transparent;
                b.Foreground=selected?gold:Surface("SoftInk");
            }
            Btn("SpecialOnly").Content=special;
            Btn("SpecialOnly").ToolTip=regular?"Has a known balance toward the next level":"Has a Prodigy token goal";
            Btn("ActiveOnly").ToolTip="Currently earning XP   ·   "+Period;
            ChooseButton("LoginOnly",v.LoginOnly);ChooseButton("ActiveOnly",v.ActiveOnly);ChooseButton("SpecialOnly",v.SpecialOnly);
        }

        void OpenRunTools(bool open){
            runToolsOpen=open;ShowSession();Layout();
            if(open){Box("RunSearch").Focus();Box("RunSearch").SelectAll();}
            else Btn("FilterRun").Focus();
        }
        void ResetRunFilter(){
            runQuery="";runPinned=runTokens=false;SyncQuery("RunSearch","");
            drawnSessionXP=-1;
        }
        void ClearRunFilters(){
            ResetRunFilter();ApplyRunFilter();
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
            ToolButton("FilterRun","RunGlyph",runToolsOpen,filtered);
            Vis("RunFilters",available && runToolsOpen);Vis("RunHint",runQuery.Length==0);
            Vis("RunTokens",scope!=1);F<UniformGrid>("RunFlags").Columns=scope==1?1:2;
            ChooseButton("RunPinned",runPinned);ChooseButton("RunTokens",runTokens);
            Vis("RunFilterStatus",filtered);Vis("ClearRunSummary",filtered && !runToolsOpen);
            var summary=new List<string>();
            if(filtered){
                summary.Add(sessionLines.Count==0?"No matching skills":sessionLines.Count+" of "+login.Count+" skills");
                if(runPinned)summary.Add("Pinned");
                if(runTokens)summary.Add("Earned tokens");
                if(runQuery.Trim().Length>0)summary.Add("“"+runQuery.Trim()+"”");
            }
            Tx("RunMatches").ToolTip=Tx("RunMatches").Text=String.Join("   ·   ",summary);
            Vis("SessionScroll",sessionLines.Count>0);
            Btn("OpenShare").IsEnabled=sessionLines.Count>0;
            Btn("OpenShare").Opacity=sessionLines.Count>0?1:.4;
            Tx("SessionUnit").Text=(filtered?"FILTERED ":"")+ScopeName.ToUpperInvariant();
            Tx("SessionTotal").Text=Num(shownXP);
            Tx("SessionTokens").Text=TokenCount(shownTokens);
        }
    }
}
