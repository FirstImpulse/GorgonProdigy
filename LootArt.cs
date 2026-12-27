using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        // Keep only the offsets in memory. Decode icons as they come into view.
        static readonly Dictionary<int,long> iconOffsets=new Dictionary<int,long>();
        static readonly Dictionary<int,BitmapImage> thumbnails=new Dictionary<int,BitmapImage>();
        static BitmapImage ItemIcon(int id){
            BitmapImage icon;
            if(thumbnails.TryGetValue(id,out icon))return icon;
            using(var b=new BinaryReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("LootIcons.bin"))){
                var s=b.BaseStream;
                if(iconOffsets.Count==0)while(s.Position<s.Length){
                    int key=b.ReadInt32();iconOffsets[key]=s.Position;
                    int length=b.ReadInt32();s.Seek(length,SeekOrigin.Current);
                }
                long pos;
                if(!iconOffsets.TryGetValue(id,out pos))return null;
                s.Position=pos;
                using(var png=new MemoryStream(b.ReadBytes(b.ReadInt32()))){
                    icon=new BitmapImage();icon.BeginInit();
                    icon.CacheOption=BitmapCacheOption.OnLoad;icon.StreamSource=png;icon.EndInit();icon.Freeze();
                }
            }
            if(thumbnails.Count>=384)thumbnails.Clear();
            thumbnails.Add(id,icon);return icon;
        }
        static Border ItemArt(LootItem item,int size){
            var image=item==null?null:ItemIcon(item.Icon);
            var frame=new Border{Width=size,Height=size,Background=Ink("131417"),BorderBrush=Ink("826D47"),
                BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(3),Margin=new Thickness(0,0,9,0),VerticalAlignment=VerticalAlignment.Center};
            if(image!=null){
                var art=new Image{Source=image,Stretch=Stretch.Uniform};
                RenderOptions.SetBitmapScalingMode(art,BitmapScalingMode.HighQuality);
                frame.Child=art;
            }else{
                var unknown=CardLabel("?",15,gold,true);unknown.TextAlignment=TextAlignment.Center;frame.Child=unknown;
            }
            return frame;
        }
        static string CoinText(double n){return n.ToString("#,0.##",US);}
        static TextBlock LootLine(string value,double size,Brush color,bool bold=false){
            var t=CardLabel(value,size,color,bold);t.TextWrapping=TextWrapping.Wrap;t.TextTrimming=TextTrimming.None;
            return t;
        }
        static readonly Brush itemPaper=Ink("191515"),itemMuted=Ink("BCBCBC"),itemWhite=Ink("F2F2F2"),
            itemYellow=Ink("FFEB00"),itemGreen=Ink("16FA00"),itemBlue=Ink("00D3FA"),
            itemRule=Ink("646263"),itemFrame=Finish("725B40","493726","644D34");
        static TextBlock ItemText(string text,Brush ink,double size=14){
            var t=LootLine(text,size,ink);t.FontWeight=FontWeights.Normal;
            t.FontFamily=sans;t.LineHeight=Math.Ceiling(size*1.14);
            t.LineStackingStrategy=LineStackingStrategy.BlockLineHeight;
            return t;
        }
        static string ItemCategory(LootItem item,SavedGear copy){
            if(copy==null && item==null)return "";
            string type=item==null?Sheet.ShowName(copy.Slot??""):item.Slot;
            if(type=="" && item!=null)type=item.Kind;
            int level=copy==null?item.Level:copy.Level;
            string rarity=copy==null?"":copy.Rarity;
            return String.Join(" ",new[]{level>0?"Level "+level:"",rarity,type}.Where(x=>!String.IsNullOrWhiteSpace(x)));
        }
        static FrameworkElement ItemHeader(LootItem item,string name,SavedGear copy,bool small){
            var head=new DockPanel();
            var image=item==null?null:ItemIcon(item.Icon);
            int size=small?42:54;
            if(image!=null){
                var icon=new Image{Source=image,Width=size,Height=size,Margin=new Thickness(0,0,8,0),VerticalAlignment=VerticalAlignment.Center};
                RenderOptions.SetBitmapScalingMode(icon,BitmapScalingMode.HighQuality);head.Children.Add(icon);
            }
            var labels=new Grid{MinHeight=size,VerticalAlignment=VerticalAlignment.Center};
            var title=ItemText(name,itemYellow,small?18:23.25);
            title.VerticalAlignment=VerticalAlignment.Top;
            var meta=ItemText(ItemCategory(item,copy),itemYellow,small?12:14);
            meta.TextAlignment=TextAlignment.Right;meta.VerticalAlignment=VerticalAlignment.Bottom;
            labels.Children.Add(title);labels.Children.Add(meta);
            // The gear type occupies free space at the end of a short second
            // line, but gets a line of its own when the name fills that space.
            Action arrange=()=>{
                if(title.ActualWidth<=0 || meta.Text.Length==0 || !title.IsArrangeValid)return;
                var end=title.ContentEnd.GetCharacterRect(System.Windows.Documents.LogicalDirection.Backward);
                var used=ItemText(meta.Text,itemYellow,meta.FontSize);
                used.Measure(new Size(Double.PositiveInfinity,Double.PositiveInfinity));
                bool beside=title.ActualHeight>title.LineHeight+2 && !end.IsEmpty && end.Right+used.DesiredSize.Width+8<title.ActualWidth;
                meta.Margin=new Thickness(0,beside?Math.Max(0,title.ActualHeight-meta.LineHeight):title.ActualHeight,0,0);
            };
            title.SizeChanged+=delegate{arrange();};
            labels.Loaded+=delegate{arrange();};
            head.Children.Add(labels);
            return new Border{Child=head,Background=Ink("282410"),BorderBrush=Ink("D6CAA2"),BorderThickness=new Thickness(0,0,0,1.3),
                Padding=small?new Thickness(9,8,9,9):new Thickness(13,16,13,13)};
        }
        static void Section(StackPanel box,string label){
            var text=ItemText(String.Join("\u2009",label.Select(c=>c.ToString())),itemMuted,9.5);
            text.FontWeight=FontWeights.SemiBold;text.TextAlignment=TextAlignment.Center;
            text.Margin=new Thickness(0,9,0,5);box.Children.Add(text);
        }
        static void ItemDivider(StackPanel box){
            box.Children.Add(new Border{Background=itemRule,Height=1,Margin=new Thickness(0,7,0,0)});
        }
        static string EffectLabel(string line){return line.Substring(line.IndexOf('~')+1);}
        static FrameworkElement EffectIcon(string line){
            int split=line.IndexOf('~');
            if(split<1)return null;
            var ids=line.Substring(0,split).Split(',');
            var group=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Columns=ids.Length,
                Height=21,Width=ids.Length==1?21:42,Margin=new Thickness(0,0,7,0),VerticalAlignment=VerticalAlignment.Center};
            foreach(var id in ids.Reverse()){
                int key;if(!Int32.TryParse(id,out key))return null;
                var bitmap=ItemIcon(key);if(bitmap==null)return null;
                var icon=new Border{Background=new ImageBrush(bitmap){Stretch=Stretch.UniformToFill}};
                RenderOptions.SetBitmapScalingMode(icon,BitmapScalingMode.HighQuality);group.Children.Add(icon);
            }
            return group;
        }
        static void ItemEffects(StackPanel box,string effects,bool gear){
            var lines=effects.Split(new[]{'|'},StringSplitOptions.RemoveEmptyEntries);
            var refresh=lines.Where(s=>s.StartsWith("refresh~",StringComparison.Ordinal)).ToList();
            if(refresh.Count>0){
                ItemDivider(box);
                Section(box,"COMBAT REFRESH");
                var heading=(TextBlock)box.Children[box.Children.Count-1];heading.Foreground=itemBlue;heading.Margin=new Thickness(0,7,0,0);
                var caption=ItemText("",itemWhite);caption.TextAlignment=TextAlignment.Center;
                caption.Inlines.Add("Combat Refreshes from ");
                caption.Inlines.Add(new System.Windows.Documents.Run("Basic Attacks"){Foreground=itemBlue});
                caption.Inlines.Add(" restore an additional:");box.Children.Add(caption);
                var numbers=ItemText("",itemWhite);numbers.TextAlignment=TextAlignment.Center;
                foreach(string line in refresh){
                    var name=EffectLabel(line);
                    var color=name.EndsWith("Health")?itemGreen:name.EndsWith("Power")?itemBlue:itemWhite;
                    if(numbers.Inlines.Count!=0)numbers.Inlines.Add("    ");
                    numbers.Inlines.Add(new System.Windows.Documents.Run(name){Foreground=color});
                }
                box.Children.Add(numbers);
            }
            if(lines.Length>refresh.Count){
                ItemDivider(box);Section(box,gear?"ATTRIBUTES":"EFFECTS");
                foreach(var line in lines.Except(refresh)){
                    var row=new DockPanel{Margin=new Thickness(7,2,0,2)};
                    var icon=EffectIcon(line);if(icon!=null)row.Children.Add(icon);
                    row.Children.Add(ItemText(EffectLabel(line),itemWhite));box.Children.Add(row);
                }
            }else if(refresh.Count>0)ItemDivider(box);
        }
        static Border FramedCell(FrameworkElement content,Thickness padding){
            return new Border{BorderThickness=new Thickness(1.5),BorderBrush=itemFrame,
                Child=new Border{Child=content,Background=Ink("0F0C0C"),BorderBrush=Ink("281E16"),BorderThickness=new Thickness(.6),Padding=padding}};
        }
        static Border PowerBox(GearPower power,bool augment){
            var row=new DockPanel();
            if(!augment && power.Level>0){
                var n=ItemText("L"+power.Level,itemMuted);
                n.Margin=new Thickness(6,0,0,0);DockPanel.SetDock(n,Dock.Right);row.Children.Add(n);
            }
            var facts=power.Effects.Split('|');
            var icon=EffectIcon(facts[0]);if(icon!=null)row.Children.Add(icon);
            var label=ItemText(String.Join("\n",facts.Select(EffectLabel)),itemGreen);
            row.Children.Add(label);
            var border=FramedCell(row,new Thickness(5,4,5,4));border.Margin=new Thickness(0,0,0,-1);
            return border;
        }
        static Border GearCounter(string amount,string label){
            var col=new StackPanel();
            var n=ItemText(amount,itemWhite);n.TextAlignment=TextAlignment.Center;col.Children.Add(n);
            var text=ItemText(String.Join("\u200A",label.Select(c=>c.ToString())),itemMuted,9);
            text.TextAlignment=TextAlignment.Center;text.FontWeight=FontWeights.SemiBold;text.Margin=new Thickness(0,-2,0,0);col.Children.Add(text);
            return FramedCell(col,new Thickness(3,0,3,1));
        }
        static void GearFacts(StackPanel box,LootItem item,SavedGear copy){
            if(copy.Enchantments.Any()){
                Section(box,"ENCHANTMENTS");
                foreach(var power in copy.Enchantments)box.Children.Add(PowerBox(power,false));
            }
            if(copy.Augment!=null){
                Section(box,"AUGMENT");box.Children.Add(PowerBox(copy.Augment,true));
            }
            var counters=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,MaxWidth=344,Margin=new Thickness(0,14,0,6)};
            if(copy.Durability.HasValue)counters.Children.Add(GearCounter(copy.Durability.Value.ToString("0%",US),"DURABILITY"));
            if(copy.CraftPoints.HasValue){
                string total=item!=null && item.CraftPoints>0?" / "+item.CraftPoints:"";
                counters.Children.Add(GearCounter(copy.CraftPoints+total,"CRAFT POINTS"));
            }
            if(counters.Children.Count>0)box.Children.Add(counters);
        }
        static Border ItemCard(int type,string name,string flags,double width,SavedGear copy=null,bool hover=false){
            var item=LootItem.Find(type);
            var layout=new StackPanel{Background=itemPaper};
            var card=new Border{Child=layout,MaxWidth=width,UseLayoutRounding=true,SnapsToDevicePixels=true};
            TextOptions.SetTextFormattingMode(card,TextFormattingMode.Display);
            bool small=width<350;
            layout.Children.Add(ItemHeader(item,name,copy,small));
            var box=new StackPanel{Margin=small?new Thickness(9,8,9,10):new Thickness(13,10,13,13)};
            layout.Children.Add(box);
            Action<string,Brush> line=(text,ink)=>{if(!String.IsNullOrWhiteSpace(text))box.Children.Add(ItemText(text,ink));};
            if(item!=null){
                line(item.Description,itemMuted);
                if(item.Crafting!="")line(item.Crafting,itemMuted);
                ItemEffects(box,item.Effects,item.Slot!="");
            }
            if(copy!=null)GearFacts(box,item,copy);
            if(copy==null || (!copy.Durability.HasValue && !copy.CraftPoints.HasValue))
                box.Children.Add(new Border{Height=7});
            if(item!=null && item.Slot!="" && item.Kind.Contains("·"))line(item.Kind.Split('·').Last().Trim(),itemMuted);
            if(copy!=null){
                if(!String.IsNullOrWhiteSpace(copy.Crafter))line("Crafted By: "+copy.Crafter,itemMuted);
                if(!String.IsNullOrWhiteSpace(copy.AttunedTo))line("Attuned To: "+copy.AttunedTo,itemWhite);
            }
            string needs=copy!=null?copy.Requirements(item):item!=null?item.Needs:"";
            if(needs!="")line("Requires "+needs,itemMuted);
            if(item!=null){
                if(item.Stack>1)line("Max Stack Size: "+Num(item.Stack),itemMuted);
                if(copy==null && item.CraftPoints>0)line("Max Craft Points: "+item.CraftPoints,itemMuted);
                line(item.Notes,itemMuted);
                if(copy==null && item.Variable)line("Base stats only. Random bonuses aren’t logged.",itemMuted);
            }else line("Item #"+type+" is missing from the v494 catalog.",itemMuted);
            line(flags,itemYellow);
            if(copy!=null)line("Saved gear  ·  "+copy.DateLabel,itemMuted);
            var footer=new WrapPanel{Orientation=Orientation.Horizontal};
            bool restricted=!String.IsNullOrEmpty(flags) && flags.IndexOf("NO-RESELL",StringComparison.OrdinalIgnoreCase)>=0;
            double? price=copy!=null && copy.Value.HasValue?copy.Value:item==null?(double?)null:item.Value;
            var value=ItemText(restricted?"Cannot resell":price.HasValue?"Value: "+price.Value.ToString("0.##",US):"Value unknown",itemMuted);
            var hint=ItemText(hover?"Press Shift for details":"Show details",itemYellow);
            hint.FontStyle=FontStyles.Italic;hint.TextAlignment=TextAlignment.Right;
            footer.Children.Add(value);footer.Children.Add(hint);
            value.Measure(new Size(Double.PositiveInfinity,Double.PositiveInfinity));
            double valueWidth=value.DesiredSize.Width;
            footer.SizeChanged+=delegate{
                double available=Math.Floor(footer.ActualWidth);
                hint.Width=Math.Max(0,available-(available>valueWidth+156?Math.Ceiling(valueWidth)+2:1));
            };
            box.Children.Add(footer);
            var detail=new StackPanel{Visibility=Visibility.Collapsed};
            ItemDivider(detail);
            var info=ItemText("Item #"+type+(item==null?"":"   ·   "+item.Name),itemMuted,12);
            info.Margin=new Thickness(0,5,0,0);detail.Children.Add(info);
            if(item!=null && item.Kind!="")detail.Children.Add(ItemText(item.Kind+"   ·   Base value "+CoinText(item.Value),itemMuted,12));
            if(copy!=null){
                if(copy.TransmuteCount.HasValue)detail.Children.Add(ItemText("Transmutations: "+copy.TransmuteCount,itemMuted,12));
                if(copy.DyeCount.HasValue)detail.Children.Add(ItemText("Dyes: "+copy.DyeCount,itemMuted,12));
                if(copy.IsAugmented && copy.TSysPowers.Count>0)detail.Children.Add(ItemText("The last exported power is shown as the augment.",itemMuted,12));
                foreach(var p in copy.TSysPowers)detail.Children.Add(ItemText(Sheet.ShowName(p.Power)+"   ·   Tier "+p.Tier,itemMuted,12));
            }else if(item!=null && item.Variable)detail.Children.Add(ItemText("Open Loot → Items → Saved gear for exported copies with enchantments.",itemMuted,12));
            box.Children.Add(detail);
            Action<bool> expand=show=>{
                detail.Visibility=show?Visibility.Visible:Visibility.Collapsed;
                hint.Text=hover?(show?"Release Shift":"Press Shift for details"):(show?"Hide details":"Show details");
                // A disconnected tooltip has no normal layout pass before fitting.
                footer.InvalidateMeasure();box.InvalidateMeasure();layout.InvalidateMeasure();card.InvalidateMeasure();
            };
            if(hover)card.Tag=expand;
            else{
                hint.Cursor=System.Windows.Input.Cursors.Hand;
                hint.MouseLeftButtonUp+=(s,e)=>{expand(detail.Visibility!=Visibility.Visible);e.Handled=true;};
            }
            return card;
        }
        // A hover card can be taller than the monitor at high DPI. Scale the
        // whole layout together and keep the clicked view at reading size.
        static void FitTip(Border card,FrameworkElement owner){
            var src=PresentationSource.FromVisual(owner);
            double width=SystemParameters.WorkArea.Width,height=SystemParameters.WorkArea.Height;
            if(src!=null){
                var dpi=src.CompositionTarget.TransformToDevice;
                var screen=System.Windows.Forms.Screen.FromPoint(System.Windows.Forms.Cursor.Position).WorkingArea;
                width=screen.Width/dpi.M11;height=screen.Height/dpi.M22;
            }
            card.LayoutTransform=Transform.Identity;
            card.Measure(new Size(Double.PositiveInfinity,Double.PositiveInfinity));
            double fit=Math.Min((width-32)/card.DesiredSize.Width,(height-56)/card.DesiredSize.Height);
            if(fit>0 && fit<1)card.LayoutTransform=new ScaleTransform(fit,fit);
        }
        static void ItemTip(FrameworkElement owner,int id,string name,string flags="",SavedGear copy=null){
            var tip=new ToolTip{Background=Brushes.Transparent,BorderThickness=new Thickness(0),Padding=new Thickness(0),
                HasDropShadow=false,FontFamily=sans,Placement=System.Windows.Controls.Primitives.PlacementMode.Mouse};
            owner.ToolTip=tip;
            ToolTipService.SetShowDuration(owner,60000);ToolTipService.SetInitialShowDelay(owner,220);
            System.Windows.Threading.DispatcherTimer timer=null;
            bool expanded=false;
            Action refresh=()=>{
                bool shift=(System.Windows.Forms.Control.ModifierKeys&System.Windows.Forms.Keys.Shift)!=0;
                if(expanded==shift)return;
                expanded=shift;
                var current=(Border)tip.Content;((Action<bool>)current.Tag)(expanded);FitTip(current,owner);
            };
            owner.ToolTipOpening+=delegate{
                if(tip.Content==null){
                    var card=ItemCard(id,name,flags,488,copy,true);
                    card.Width=488;tip.Content=card;
                }
                refresh();FitTip((Border)tip.Content,owner);
            };
            tip.Opened+=delegate{
                if(timer==null){
                    timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(90)};
                    timer.Tick+=delegate{refresh();};
                }
                timer.Start();
            };
            tip.Closed+=delegate{if(timer!=null)timer.Stop();};
        }
    }
}
