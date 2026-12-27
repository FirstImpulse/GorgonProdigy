using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Forms=System.Windows.Forms;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        const string StockWindow="Inventory summary",PlanWindow="Crafting XP";
        static readonly string[] layoutWindows={"Target XP","Combat timer","Loot goals","Dashboard","Loot ticker","Area summary",
            ZoneWindow,TodoWindow,VendorWindow,CraftWindow,StockWindow,PlanWindow,WisdomWindow,TripWindow};
        WindowLayout CaptureLayout(string name){
            var home=trackerAnchor??(win.WindowState==WindowState.Minimized?new Point(prefs.X,prefs.Y):new Point(win.Left,win.Top));
            var l=new WindowLayout{Name=name,X=home.X,Y=home.Y,Width=prefs.Width,Scale=prefs.Scale,
                Opacity=prefs.Alpha,Rows=prefs.Rows,Compact=prefs.Compact,Buffs=prefs.BuffEnabled};
            if(prefs.GameW>0 && prefs.GameH>0 && prefs.CardX>=0 && prefs.CardY>=0){
                l.TargetX=prefs.CardX/(double)prefs.GameW;l.TargetY=prefs.CardY/(double)prefs.GameH;
            }
            foreach(string id in layoutWindows){
                var w=prefs.Field.Window(id);
                var copy=new WindowOption{Name=id,Alpha=w.Alpha,Scale=w.Scale,X=w.X,Y=w.Y,Visible=FieldEnabled(id),Pass=w.Pass};
                if(id=="Combat timer"){copy.X=prefs.CombatLeft;copy.Y=prefs.CombatTop;copy.Alpha=prefs.CombatAlpha;}
                if(id=="Target XP")copy.Alpha=prefs.TargetAlpha;
                if(id=="Loot goals"){copy.X=prefs.LootLeft;copy.Y=prefs.LootTop;}
                l.Windows.Add(copy);
            }
            return l;
        }
        void EnsureLayouts(){
            if(prefs.Field.Layouts.Count>0)return;
            prefs.Field.Layouts.Add(CaptureLayout("Original"));
            foreach(string name in new[]{"Combat","Crafting","Exploring"}){
                var l=CaptureLayout(name);
                string[] show=name=="Combat"?new[]{"Combat timer","Target XP","Loot ticker"}:
                    name=="Crafting"?new[]{CraftWindow,StockWindow,PlanWindow}:new[]{ZoneWindow,VendorWindow,TodoWindow,"Loot goals"};
                foreach(var w in l.Windows)w.Visible=show.Contains(w.Name);
                if(name!="Combat")l.Buffs=false;
                prefs.Field.Layouts.Add(l);
            }
            prefs.Field.CurrentLayout="Original";
        }
        void ApplyLayout(WindowLayout l){
            var field=prefs.Field;
            field.CurrentLayout=l.Name;
            prefs.Width=l.Width;prefs.Scale=Settings.Clip(l.Scale,80,150);prefs.Alpha=Settings.Clip(l.Opacity,50,100);
            prefs.Rows=Settings.Clip(l.Rows,1,30);prefs.Compact=l.Compact;prefs.BuffEnabled=l.Buffs;
            prefs.CardX=l.TargetX>=0 && l.TargetX<=1 && prefs.GameW>0?(int)Math.Round(l.TargetX*prefs.GameW):-1;
            prefs.CardY=l.TargetY>=0 && l.TargetY<=1 && prefs.GameH>0?(int)Math.Round(l.TargetY*prefs.GameH):-1;
            foreach(var copy in l.Windows){
                if(!layoutWindows.Contains(copy.Name))continue;
                var w=field.Window(copy.Name);
                w.Visible=copy.Visible;w.X=copy.X;w.Y=copy.Y;w.Pass=copy.Pass;
                w.Alpha=Settings.Clip(copy.Alpha,10,100);w.Scale=Settings.Clip(copy.Scale,60,175);
                switch(w.Name){
                    case "Target XP":prefs.TargetEnabled=w.Visible;prefs.TargetAlpha=w.Alpha;break;
                    case "Combat timer":prefs.ShowCombatClock=w.Visible;prefs.CombatLeft=w.X;prefs.CombatTop=w.Y;prefs.CombatAlpha=w.Alpha;break;
                    case "Loot goals":prefs.ShowLootGoals=w.Visible;prefs.LootLeft=w.X;prefs.LootTop=w.Y;break;
                    case "Area summary":field.AutoArea=w.Visible;break;
                }
            }
            PlaceLayout(l.X,l.Y);
        }
        void PlaceLayout(double x,double y){
            var bounds=SystemParameters.WorkArea;
            if(!IsCoordinate(x) || !IsCoordinate(y)){x=bounds.Right-prefs.Width*prefs.Scale/100-26;y=bounds.Top+64;}
            if(!testing){
                if(page==0){
                    win.Left=x;win.Top=y;prefs.X=x;prefs.Y=y;
                }else trackerAnchor=new Point(x,y);
                win.Opacity=page==0?prefs.Alpha/100d:1;
            }
            long now=SecondsAt(DateTime.Now);
            zoneUntil=FieldEnabled(ZoneWindow)?now+prefs.Field.AreaSeconds:0;
            areaEnd=prefs.Field.AutoArea?now+prefs.Field.AreaSeconds:0;
            HideFields();if(combatWin!=null)combatWin.Hide();if(goalWindow!=null)goalWindow.Hide();
            ResetSight();UpdateTargetOptions();combatSecond=-1;SaveWindows();
            if(page==0)Refresh();
            Layout();win.UpdateLayout();KeepOnScreen();Remember();
            if(!testing){TickField();TickCombat();TickTarget();UpdateGoalWindow();}
        }
        void ResetPositions(){
            prefs.CardX=prefs.CardY=-1;
            prefs.LootLeft=prefs.LootTop=prefs.CombatLeft=prefs.CombatTop=double.NaN;
            foreach(var w in prefs.Field.Windows)w.X=w.Y=double.NaN;
            PlaceLayout(double.NaN,double.NaN);
        }
        void CycleLayout(){
            if(loading || page!=0 && !(page==10 && tool!=null && tool.Title=="Window layouts"))return;
            EnsureLayouts();var field=prefs.Field;
            int index=field.Layouts.FindIndex(x=>x.Name==field.CurrentLayout);
            ApplyLayout(field.Layouts[(index+1)%field.Layouts.Count]);
            if(page==10)DrawTool(false);
            if(!testing)QueueNotice("Window layout",field.CurrentLayout);
        }
        void LayoutsPage(){
            EnsureLayouts();
            var field=prefs.Field;
            string message="",draft="";
            Navigate("Window layouts",()=>{
                LootAction(field.Snap?"Snap on":"Snap off",field.Snap,()=>{field.Snap=!field.Snap;Remember();DrawTool(false);});
                LootAction("Reset positions",false,()=>{
                    var old=CaptureLayout(field.CurrentLayout);
                    ResetPositions();OfferUndo("Reset window positions",()=>{ApplyLayout(old);return true;});
                    message="Positions reset. Saved layouts are unchanged.";DrawTool(false);
                });
                LootAction("All windows",false,WindowsPage);
                LootHeading(field.CurrentLayout,"Next layout   ·   "+KeyLabel(bindings[17])+"   ·   From the tracker");
                if(message!="")Detail(message,gold);
                foreach(var l in field.Layouts){
                    var body=new StackPanel();
                    body.Children.Add(Pair(CardLabel(l.Name,15,l.Name==field.CurrentLayout?gold:Surface("TextInk"),true),
                        Chip("Apply",false,()=>{ApplyLayout(l);message="Applied "+l.Name+".";DrawTool(false);})));
                    var names=l.Windows.Where(w=>w.Visible).Select(w=>w.Name);
                    body.Children.Add(LootLine(String.Join("   ·   ",new[]{"Tracker"}.Concat(names)),12,HintInk));
                    var buttons=new WrapPanel();
                    buttons.Children.Add(Chip("Save current here",false,()=>{
                        int slot=field.Layouts.IndexOf(l);field.Layouts[slot]=CaptureLayout(l.Name);
                        field.CurrentLayout=l.Name;Remember();
                        OfferUndo("Updated "+l.Name,()=>{
                            int index=field.Layouts.FindIndex(v=>v.Name==l.Name);
                            if(index<0)return false;field.Layouts[index]=l;return true;
                        });
                        message="Saved positions, visibility, scale, opacity and click-through.";DrawTool(false);
                    }));
                    if(field.Layouts.IndexOf(l)>=4){
                        buttons.Children.Add(Chip("Remove",false,()=>{
                            field.Layouts.Remove(l);if(field.CurrentLayout==l.Name)field.CurrentLayout="Custom";
                            OfferUndo("Removed "+l.Name,()=>{if(field.Layouts.Any(v=>v.Name==l.Name))return false;field.Layouts.Add(l);return true;});
                            Remember();DrawTool(false);
                        }));
                    }
                    body.Children.Add(buttons);LootRows.Children.Add(Tile(body));
                }
                Section("Save a new layout");
                var input=new TextBox{Text=draft,MaxLength=28,Padding=new Thickness(6,4,6,4)};
                input.TextChanged+=delegate{draft=input.Text;};
                LootRows.Children.Add(Pair(input,Chip("Save as",true,()=>{
                    string name=draft.Trim();
                    if(name=="" || field.Layouts.Any(l=>l.Name.Equals(name,StringComparison.OrdinalIgnoreCase))){
                        Foot("Choose a new layout name.");input.Focus();return;
                    }
                    field.Layouts.Add(CaptureLayout(name));field.CurrentLayout=name;draft="";Remember();
                    message="Saved "+name+".";DrawTool();
                })));
                Foot("Drag by a title to align edges. Hold Shift to skip snapping. Save after moving windows. Mark the enemy name for pre-attack estimates.");
            });
        }
        static double NearEdge(double value,double length,double a,double b,double best,bool screen){
            foreach(double candidate in new[]{a,b-length,screen?a:b+6,screen?b-length:a-length-6})
                if(Math.Abs(candidate-value)<=10 && (double.IsNaN(best) || Math.Abs(candidate-value)<Math.Abs(best-value)))best=candidate;
            return best;
        }
        void SnapHost(Window host){
            if(testing || !prefs.Field.Snap || Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))return;
            var source=PresentationSource.FromVisual(host);if(source==null)return;
            var dpi=source.CompositionTarget.TransformToDevice;
            var area=Forms.Screen.FromHandle(new System.Windows.Interop.WindowInteropHelper(host).Handle).WorkingArea;
            double x=host.Left,y=host.Top,w=host.ActualWidth,h=host.ActualHeight;
            double nx=NearEdge(x,w,area.Left/dpi.M11,area.Right/dpi.M11,double.NaN,true);
            double ny=NearEdge(y,h,area.Top/dpi.M22,area.Bottom/dpi.M22,double.NaN,true);
            foreach(var other in panels.Values.Select(p=>p.Host).Concat(new[]{win,goalWindow,combatWin,floatWin})){
                if(other==null || other==host || !other.IsVisible || other.WindowState!=WindowState.Normal)continue;
                double right=other.Left+other.ActualWidth,bottom=other.Top+other.ActualHeight;
                if(y+h>=other.Top-18 && y<=bottom+18)nx=NearEdge(x,w,other.Left,right,nx,false);
                if(x+w>=other.Left-18 && x<=right+18)ny=NearEdge(y,h,other.Top,bottom,ny,false);
            }
            if(!double.IsNaN(nx))host.Left=nx;
            if(!double.IsNaN(ny))host.Top=ny;
        }
        void TickCompanions(long now){
            bool stock=active!=null && FieldEnabled(StockWindow),plan=active!=null && FieldEnabled(PlanWindow);
            if((stock || plan) && now>=nextStorageCheck && !readingStorage){nextStorageCheck=now+5;ReadInventory(true);}
            string key=storageRevision+"|"+projectRevision+"|"+adventureRevision+"|"+now/60;
            DisplayField(StockWindow,stock,key,DrawStockCard);
            if(plan){
                string name=Sheet.ShowName(Crafts.PlanSkill);
                key+="|"+Crafts.PlanSkill+"|"+Crafts.PlanStart+"|"+Crafts.PlanGoal+"|"+active.Levels(name).Regular+"|"+
                    (active.Report==null?0:active.Report.At.Ticks)+"|"+
                    (active.Regular.Earned.ContainsKey(name)?active.NextLevel(name):null);
            }
            DisplayField(PlanWindow,plan,key,DrawPlanCard);
        }
        void DrawStockCard(FieldPanel p){
            p.Body.Children.Add(PanelButton("Open inventory",storage==null?"›":Num(storage.Owned.Count)+" types",Inventory));
            if(storage==null){p.Body.Children.Add(LootLine(StorageLabel,12,HintInk));return;}
            var selected=MaterialPlan.Build(ProjectLists(),CraftStock,Crafts).Parts.Where(s=>s.Id>0).OrderByDescending(s=>s.Missing).Select(s=>s.Id);
            foreach(int id in selected.Concat(storage.Owned.OrderByDescending(x=>x.Value).Select(x=>x.Key)).Distinct().Take(5)){
                var row=PanelButton(ItemName(id),"×"+Num(storage.Count(id)),()=>ItemDetails(id));
                row.ToolTip=LocationHint(id);p.Body.Children.Add(row);
            }
            p.Body.Children.Add(LootLine(StockAge,11.5,HintInk));
        }
        void DrawPlanCard(FieldPanel p){
            string key=Crafts.PlanSkill;
            if(!World.BySkill.ContainsKey(key)){p.Body.Children.Add(PanelButton("Choose a skill","›",()=>PlanXP(key)));return;}
            var skill=World.BySkill[key];string name=Sheet.ShowName(key);
            SheetSkill sheet=null;if(active.Report!=null)active.Report.Skills.TryGetValue(name,out sheet);
            int level=active.Levels(name).Regular,bonus=sheet==null?0:sheet.BonusLevels;
            bool manual=Crafts.PlanStart>=0;
            int start=manual?Crafts.PlanStart:Math.Max(0,level-bonus),end=Math.Min(Crafts.PlanGoal,skill.Levels.Length);
            if(manual)level=start+bonus;
            p.Body.Children.Add(PanelButton(skill.Name,level<0?"Set level ›":start+" → "+end,()=>PlanXP(key)));
            if(level<0 || end<=start){p.Body.Children.Add(LootLine(level<0?"Waiting for a reported skill level.":"Choose a higher target.",12,HintInk));return;}
            long progress=0,next=0;
            if(!manual && sheet!=null && sheet.Level==level && sheet.RegularTarget>0 && sheet.RegularXP>=0){
                next=sheet.RegularTarget;progress=active.Regular.Earned.ContainsKey(name)?active.NextLevel(name)??sheet.RegularXP:sheet.RegularXP;
            }
            p.Body.Children.Add(LootLine(next>0?Num(progress)+" / "+Num(next)+" XP":manual?"Manual level · Starting at 0 XP":"Starting at 0 XP",12,HintInk));
            var rates=World.Rates.Where(x=>x.Skill==key).Select(x=>new{Rate=x,R=FieldGuide.Data.Recipes[x.Id]})
                .Where(x=>x.R.Level==0 || (x.R.SkillKey==name?level:CraftBook.Level(active,x.R))>=x.R.Level)
                .Select(x=>new{x.R,x.Rate,First=CraftBook.Count(active.Report,x.R)==0 && x.R.FirstXP>0,
                    Ready=storage!=null && Supply.List(x.R,1,CraftBook.Choices(x.R,SavedList(x.R)),CraftStock).All(s=>s.Missing==0)})
                .OrderByDescending(x=>x.Ready).ThenByDescending(x=>x.Rate.Award(start,x.First)).Take(3);
            int shown=0;
            foreach(var row in rates){
                shown++;
                long? n=row.Rate.CraftsTo(skill.Levels,start,end,progress,next,row.First);
                p.Body.Children.Add(PanelButton((row.Ready?"✓ ":"")+row.R.Name,n.HasValue?Num(n.Value)+" crafts":"—",()=>Materials(row.R,0)));
            }
            if(shown==0)p.Body.Children.Add(LootLine("No eligible recipes at this level.",12,HintInk));
        }
    }
}
