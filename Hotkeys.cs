using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        // The low byte stores the Windows virtual key, the next byte the
        // Alt, Control and Shift flags accepted by RegisterHotKey.
        static readonly string[] actions={"Click-through","All windows","Main tracker","Combat timer","Target XP","Session panel","Compact bars","Farming","Next loadout","Prev. loadout",
            "Dashboard","Loot ticker","Area summary","Item search","Loot goals","Crafting","Inventory","Next layout"};
        static readonly int[] defaults="PGXCTSMFL".Select(c=>0x300+(int)c).Concat(new[]{0x700+(int)'L'}).Concat("DBAIWRVJ".Select(c=>0x300+(int)c)).ToArray();
        readonly bool[] registered=new bool[actions.Length];
        readonly Button[] keyButtons=new Button[actions.Length];
        readonly TextBlock[] keyStates=new TextBlock[actions.Length];
        int[] bindings,pendingKeys;
        bool editingKeys,allHidden,trackerOnlyHidden;
        int capturing=-1;

        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd,int command);

        static bool AllowedKey(int chord){
            int key=chord&255,mods=chord>>8;
            if(mods<0 || mods>7)return false;
            if(key>=0x70 && key<=0x7A)return true; // F1 through F11
            return (mods&3)!=0 && ((key>='0' && key<='9') || (key>='A' && key<='Z'));
        }
        static string KeyLabel(int chord){
            if(chord==0)return "Off";
            int key=chord&255,mods=chord>>8;
            return ((mods&2)!=0?"Ctrl + ":"")+((mods&1)!=0?"Alt + ":"")+((mods&4)!=0?"Shift + ":"")+
                (key>=0x70?"F"+(key-0x6F):((char)key).ToString());
        }
        static int[] BindingsFor(Settings settings){
            var codes=settings.Hotkeys;
            if(codes!=null && (codes.Length==7 || codes.Length==10 || codes.Length==15 || codes.Length==17)){
                var old=codes;
                codes=old.Concat(defaults.Skip(old.Length).Select(key=>old.Contains(key)?0:key)).ToArray();
            }
            if(codes==null || codes.Length!=actions.Length || codes.Any(x=>x!=0 && !AllowedKey(x)) ||
                codes.Where(x=>x!=0).GroupBy(x=>x).Any(g=>g.Count()>1))codes=defaults;
            return (int[])codes.Clone();
        }
        void SetupHotkeys(){
            bindings=BindingsFor(prefs);
            win.StateChanged+=delegate{
                if(win.WindowState!=WindowState.Minimized && (allHidden || trackerOnlyHidden)){
                    allHidden=trackerOnlyHidden=false;
                    if(!testing){TickTarget();TickCombat();}
                }
            };
            On("HotkeyOpen",()=>ShowHotkeys(true));
            On("HotkeyBack",()=>ShowHotkeys(false));
            On("HotkeyReset",()=>{pendingKeys=(int[])defaults.Clone();StopCapture();RefreshKeys();});
            var list=F<StackPanel>("KeyRows");
            foreach(int i in Enumerable.Range(1,actions.Length-1).Concat(new[]{0})){
                int index=i;
                var line=new DockPanel{Margin=new Thickness(0,3,0,3)};
                var button=new Button{Width=142,Height=32,Padding=new Thickness(1),FontSize=12};
                keyButtons[i]=button;
                System.Windows.Automation.AutomationProperties.SetName(button,"Change "+actions[i]+" shortcut");
                button.Click+=delegate{
                    if(capturing==index){StopCapture();return;}
                    capturing=index;RefreshKeys();button.Focus();
                };
                DockPanel.SetDock(button,Dock.Right);
                line.Children.Add(button);
                var left=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
                left.Children.Add(new TextBlock{Text=actions[i],FontWeight=FontWeights.SemiBold,TextTrimming=TextTrimming.CharacterEllipsis});
                keyStates[i]=new TextBlock{FontSize=11,Foreground=gold};
                left.Children.Add(keyStates[i]);line.Children.Add(left);
                list.Children.Add(line);
            }
        }
        void BindHotkeys(){
            for(int i=0;i<bindings.Length;i++){
                int chord=bindings[i];
                registered[i]=chord!=0 && RegisterHotKey(handle,keyId+i,(uint)(0x4000|(chord>>8)),(uint)(chord&255));
            }
            hotkey=registered[0];
        }
        void UnbindHotkeys(){
            for(int i=0;i<registered.Length;i++){
                if(registered[i])UnregisterHotKey(handle,keyId+i);
                registered[i]=false;
            }
            hotkey=false;
        }
        void BeginHotkeyEdit(){
            pendingKeys=(int[])bindings.Clone();
            ShowHotkeys(false);
            RefreshKeys();
        }
        void ShowHotkeys(bool show){
            StopCapture();
            editingKeys=show;
            Vis("HotkeyPanel",show);
            Vis("SettingsTabs",!show);
            if(page==2){
                Tx("Subtitle").Text=show?"Hotkeys":"Settings";
                F<ScrollViewer>("Secondary").ScrollToTop();
            }
            if(show)RefreshKeys();
        }
        void NavigateBack(){
            if(page==2 && directSettingsEditor)Back();
            else if(page==2 && editingReminders)ShowReminders(false);
            else if(page==2 && editingKeys)ShowHotkeys(false);
            else Back();
        }
        void StopCapture(){
            if(capturing<0)return;
            capturing=-1;RefreshKeys();
        }
        void RefreshKeys(){
            if(pendingKeys==null)return;
            int conflicts=0;
            for(int i=0;i<actions.Length;i++){
                var b=keyButtons[i];
                bool capture=i==capturing;
                b.Content=capture?"Press keys…":KeyLabel(pendingKeys[i]);
                b.Background=capture?gold:Surface("ButtonBrush");
                b.Foreground=capture?Ink("201713"):pendingKeys[i]==0?HintInk:win.Foreground;
                bool unavailable=handle!=IntPtr.Zero && bindings[i]==pendingKeys[i] && bindings[i]!=0 && !registered[i];
                if(unavailable)conflicts++;
                keyStates[i].Text="In use by another app";
                keyStates[i].Visibility=unavailable?Visibility.Visible:Visibility.Collapsed;
            }
            var help=Tx("KeyHelp");
            help.Foreground=HintInk;
            help.Text=capturing<0?"Select a shortcut to change it. Backspace turns it off. Save settings to apply.":
                "Press Ctrl or Alt with a letter or number, or use F1–F11. Esc cancels.";
            Tx("Shortcut").Text=conflicts>0?conflicts+(conflicts==1?" shortcut unavailable":" shortcuts unavailable"):
                pendingKeys[1]==0?"Customize window controls":KeyLabel(pendingKeys[1])+"  ·  Show or hide all";
            Tx("Shortcut").Foreground=conflicts>0?gold:HintInk;
        }
        void KeyError(string message){
            Tx("KeyHelp").Foreground=gold;Tx("KeyHelp").Text=message;
        }
        void AssignKey(int value){
            if(capturing<0)return;
            if(value!=0 && !AllowedKey(value)){KeyError("Use Ctrl or Alt with a letter or number, or F1–F11.");return;}
            int other=Array.IndexOf(pendingKeys,value);
            if(value!=0 && other>=0 && other!=capturing){
                KeyError("Already assigned to "+actions[other]+". Choose another shortcut.");return;
            }
            pendingKeys[capturing]=value;StopCapture();
        }
        void CaptureKey(KeyEventArgs e){
            e.Handled=true;
            if(e.IsRepeat)return;
            Key key=e.Key==Key.System?e.SystemKey:e.Key;
            if(key==Key.Escape){StopCapture();return;}
            if(key==Key.Back || key==Key.Delete){AssignKey(0);return;}
            if(key==Key.LeftAlt || key==Key.RightAlt || key==Key.LeftCtrl || key==Key.RightCtrl ||
                key==Key.LeftShift || key==Key.RightShift)return;
            AssignKey(((int)Keyboard.Modifiers<<8)|KeyInterop.VirtualKeyFromKey(key));
        }
        bool SaveHotkeys(){
            if(pendingKeys==null)return true;
            if(bindings.SequenceEqual(pendingKeys) && !bindings.Where((key,i)=>key!=0 && !registered[i]).Any())return true;
            var old=bindings;
            bool[] used=(bool[])registered.Clone();
            UnbindHotkeys();
            bindings=(int[])pendingKeys.Clone();
            BindHotkeys();
            for(int i=0;i<bindings.Length;i++){
                if(bindings[i]==0 || registered[i] || (old[i]==bindings[i] && !used[i]))continue;
                UnbindHotkeys();bindings=old;BindHotkeys();
                ShowHotkeys(true);
                KeyError(KeyLabel(pendingKeys[i])+" is unavailable. Choose another shortcut for "+actions[i]+".");
                keyButtons[i].Focus();return false;
            }
            prefs.Hotkeys=(int[])bindings.Clone();
            RenderShortcuts();
            return true;
        }
        void SetTrackerHidden(bool hide){
            if(hide==(win.WindowState==WindowState.Minimized))return;
            // SW_SHOWMINNOACTIVE and SW_SHOWNOACTIVATE leave the game focused.
            ShowWindow(handle,hide?7:4);
        }
        void RunHotkey(int command){
            if(closed || choosing || installing || confirmingExit)return;
            CloseSkillMenu();
            if(capturing>=0){
                if(win.IsActive)AssignKey(bindings[command]);
                return;
            }
            if(command==0){ToggleLock();return;}
            if(command==17){CycleLayout();return;}
            if(command>=10){FieldKey(command);return;}
            if(command==1){
                allHidden=!allHidden;
                if(allHidden){
                    ClearFloating();
                    HideFields();
                    trackerOnlyHidden=win.WindowState==WindowState.Minimized;
                    ResetSight();
                    if(combatWin!=null)combatWin.Hide();
                    if(goalWindow!=null)goalWindow.Hide();
                    SetTrackerHidden(true);
                }else{
                    if(!trackerOnlyHidden)SetTrackerHidden(false);
                    if(!testing){TickCombat();TickTarget();}
                }
                return;
            }
            if(command==2){
                allHidden=false;
                trackerOnlyHidden=win.WindowState!=WindowState.Minimized;
                SetTrackerHidden(trackerOnlyHidden);
                if(!testing){TickCombat();TickTarget();}
                return;
            }
            if(command==7 && (page==0 || page==7 || (page==6 && !renaming))){
                bool hidden=win.WindowState==WindowState.Minimized;
                allHidden=trackerOnlyHidden=false;
                if(hidden)SetTrackerHidden(false);
                if(page!=7)OpenFarm();else if(!hidden)Back();
                return;
            }
            if(page!=0 && page!=6)return;
            if(command>=8 && page==0 && !allHidden){CycleProfile(command==8?1:-1);return;}
            if(command==5){
                if(renaming)return;
                bool hidden=win.WindowState==WindowState.Minimized;
                allHidden=trackerOnlyHidden=false;
                if(hidden)SetTrackerHidden(false);
                if(page==0)OpenSession();else if(!hidden)Back();
                return;
            }
            if(allHidden)return;
            if(command==3){
                if(prefs.ShowCombatClock)HideCombat();
                else {prefs.ShowCombatClock=true;Remember();TickCombat();}
            }else if(command==4){
                prefs.TargetEnabled=!prefs.TargetEnabled;
                ResetSight();UpdateTargetOptions();Remember();
                if(!testing)TickTarget();
            }else if(command==6)Compact();
        }
    }
}
