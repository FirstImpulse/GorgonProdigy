using System;
using System.Collections.Generic;
using System.IO;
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
        static Border ItemCard(int type,string name,string flags,double width){
            var item=LootItem.Find(type);
            var box=new StackPanel();
            var panel=new Border{Child=box,MaxWidth=width,Background=Ink("FC161716"),BorderBrush=Ink("B79A5C"),
                CornerRadius=new CornerRadius(4),BorderThickness=new Thickness(1),Padding=new Thickness(12,10,12,10)};
            var head=new DockPanel();
            head.Children.Add(ItemArt(item,46));
            var label=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            var title=LootLine(name,17,Ink("FFDE8D"),true);
            title.FontFamily=new FontFamily("Cambria");label.Children.Add(title);
            if(item!=null && item.Kind.Length>0)label.Children.Add(LootLine(item.Kind,12,Ink("D6C5A6")));
            head.Children.Add(label);box.Children.Add(head);
            Action<string,Brush,double> line=(text,ink,margin)=>{
                if(String.IsNullOrEmpty(text))return;
                var t=LootLine(text,13,ink);t.Margin=new Thickness(0,margin,0,0);box.Children.Add(t);
            };
            Action divider=()=>box.Children.Add(new Border{Height=1,Background=Ink("635339"),Margin=new Thickness(0,8,0,5)});
            divider();
            if(item==null){
                line("Item #"+type+"  ·  No details in the v494 catalog",dim,0);
                line(flags,gold,4);return panel;
            }
            if(item.Name!=name)line("Base item   "+item.Name,dim,0);
            if(item.Needs.Length>0)line("Requires "+item.Needs,Ink("FFDB96"),1);
            foreach(string effect in item.Effects.Split('|'))line(effect,Ink("A9E599"),2);
            line(item.Description,Ink("F4ECD9"),5);
            line(item.Crafting,Ink("C5D5E5"),5);
            line(item.Notes,Ink("E6C48E"),5);
            line(flags,Ink("FFC489"),4);
            if(item.Variable)line("Base stats only. Random bonuses aren’t logged.",dim,6);
            divider();
            var bottom=new DockPanel();
            if(item.Stack>1){
                var stack=CardLabel("Stack  "+Num(item.Stack),12,Ink("D6C5A6"),false);
                DockPanel.SetDock(stack,Dock.Right);bottom.Children.Add(stack);
            }
            var restricted=!String.IsNullOrEmpty(flags) && flags.IndexOf("NO-RESELL",StringComparison.OrdinalIgnoreCase)>=0;
            bottom.Children.Add(LootLine(restricted?"Cannot resell":"Value  "+CoinText(item.Value)+" councils"+(item.Stack>1?" each":""),13,gold,true));
            box.Children.Add(bottom);return panel;
        }
        static void ItemTip(FrameworkElement owner,int id,string name,string flags=""){
            // Defer the larger card until a row is actually inspected.
            var tip=new ToolTip{Background=Brushes.Transparent,BorderThickness=new Thickness(0),
                Padding=new Thickness(0),HasDropShadow=false,FontFamily=new FontFamily("Segoe UI")};
            owner.ToolTip=tip;
            ToolTipService.SetShowDuration(owner,60000);ToolTipService.SetInitialShowDelay(owner,220);
            owner.ToolTipOpening+=delegate{if(tip.Content==null)tip.Content=ItemCard(id,name,flags,326);};
        }
    }
}
