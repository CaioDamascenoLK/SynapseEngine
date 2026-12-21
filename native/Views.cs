using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Rectangle=System.Windows.Shapes.Rectangle;
using System.Windows.Controls.Primitives;
using Microsoft.Win32;
using System.Windows.Markup;

namespace Synapse {
public static class UI {
 public static SolidColorBrush C(string hex,string fallback="#DDE1EB"){
  if(hex==null||!System.Text.RegularExpressions.Regex.IsMatch(hex,"^#[0-9a-fA-F]{6}$"))hex=fallback;
  return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
 }
 public const string Gold="#FFBC27",Base="#101116",Panel="#191B22",Soft="#272B35",Muted="#9BA5BA",Ink="#EBEFF6",Mint="#68DCB7";
 public static void Theme(){
  // Constant WPF control templates. Project strings are never parsed as XAML.
  var r=(ResourceDictionary)XamlReader.Parse(@"<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
   <Style TargetType='Button'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
   <Border x:Name='B' Background='{TemplateBinding Background}' CornerRadius='5' BorderThickness='1' BorderBrush='{TemplateBinding BorderBrush}' Padding='{TemplateBinding Padding}'>
   <ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Center'/></Border>
   <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='B' Property='BorderBrush' Value='#FFBC27'/></Trigger>
   <Trigger Property='IsPressed' Value='True'><Setter TargetName='B' Property='Opacity' Value='.65'/></Trigger>
   <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='B' Property='BorderBrush' Value='White'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
   <Style TargetType='ComboBox'>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBox'>
     <Grid><ToggleButton Focusable='False' IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'>
       <ToggleButton.Template><ControlTemplate TargetType='ToggleButton'><Border Background='#282C36' CornerRadius='4' BorderThickness='1' BorderBrush='#393E49'><TextBlock Text='⌄' Foreground='#FFBC27' HorizontalAlignment='Right' Margin='6'/></Border></ControlTemplate></ToggleButton.Template>
     </ToggleButton>
     <ContentPresenter IsHitTestVisible='False' Content='{TemplateBinding SelectionBoxItem}' ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}' TextElement.Foreground='#F3F4F8' Margin='8,7,28,7'/>
     <Popup Name='PART_Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}' AllowsTransparency='True'>
       <Border MinWidth='{Binding ActualWidth,RelativeSource={RelativeSource TemplatedParent}}' Background='#252934' Padding='4'><ScrollViewer MaxHeight='310'><ItemsPresenter/></ScrollViewer></Border>
     </Popup></Grid></ControlTemplate></Setter.Value></Setter>
   </Style>
   <Style TargetType='ComboBoxItem'><Setter Property='Foreground' Value='White'/><Setter Property='Padding' Value='8,5'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBoxItem'>
    <Border x:Name='item' Background='#252934' Padding='8,6'><ContentPresenter/></Border>
    <ControlTemplate.Triggers><Trigger Property='IsHighlighted' Value='True'><Setter TargetName='item' Property='Background' Value='#635125'/></Trigger></ControlTemplate.Triggers>
   </ControlTemplate></Setter.Value></Setter></Style>
   <Style TargetType='ScrollBar'>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
     <Grid Background='#15181F'><Track Name='PART_Track' IsDirectionReversed='True' Orientation='{TemplateBinding Orientation}'>
      <Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0'/></Track.DecreaseRepeatButton>
      <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border Background='#41485A' CornerRadius='4' Margin='2'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
      <Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0'/></Track.IncreaseRepeatButton>
     </Track></Grid>
     <ControlTemplate.Triggers><Trigger Property='Orientation' Value='Horizontal'><Setter TargetName='PART_Track' Property='IsDirectionReversed' Value='False'/></Trigger></ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
   </Style>
   </ResourceDictionary>");
  Application.Current.Resources.MergedDictionaries.Add(r);
 }
 public static Brush Dots(){
  var shape=new GeometryDrawing(C("#343945"),null,new EllipseGeometry(new Point(1,1),1,1));
  var group=new DrawingGroup();group.Children.Add(new GeometryDrawing(C("#101218"),null,new RectangleGeometry(new Rect(0,0,20,20))));group.Children.Add(shape);
  return new DrawingBrush(group){TileMode=TileMode.Tile,ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,20,20)};
 }
 public static TextBlock T(string s,double size=13,string color=Ink,bool bold=false){
  return new TextBlock{Text=s,Foreground=C(color),FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis,Margin=new Thickness(5,4,5,4)};
 }
 public static Button B(string s,Action go,bool gold=false){
  var b=new Button{Content=s,Foreground=C(gold?Base:Ink),Background=C(gold?Gold:Soft),BorderBrush=Brushes.Transparent,Padding=new Thickness(10,6,10,6),Margin=new Thickness(2),Cursor=Cursors.Hand,FontSize=12,FontWeight=FontWeights.SemiBold};
  b.Click+=(sender,e)=>{try{go();}catch(Exception ex){MessageBox.Show(ex.Message,"Synapse");}};return b;
 }
 public static TextBox Input(string s){
  return new TextBox{Text=s??"",FontSize=13,Background=C(Base),Foreground=C(Ink),CaretBrush=C(Gold),BorderBrush=C("#383E4B"),Padding=new Thickness(7,6,7,6),Margin=new Thickness(3),VerticalContentAlignment=VerticalAlignment.Center};
 }
 public static StackPanel Row(params UIElement[] els){var p=new StackPanel{Orientation=Orientation.Horizontal};foreach(var e in els)p.Children.Add(e);return p;}
 public static ScrollViewer Scroll(UIElement el,bool both=false){return new ScrollViewer{Content=el,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=both?ScrollBarVisibility.Auto:ScrollBarVisibility.Disabled};}
 public static Border Frame(UIElement child,string bg=Panel,int pad=8){
  return new Border{Background=C(bg),Child=child,Padding=new Thickness(pad)};
 }
 public static void At(Canvas canvas,UIElement el,double x,double y){canvas.Children.Add(el);Canvas.SetLeft(el,x);Canvas.SetTop(el,y);}
 public static BitmapImage ImageFrom(string data){
  if(string.IsNullOrEmpty(data)||!data.StartsWith("data:image/")||!data.Contains(";base64,"))return null;
  using(var s=new MemoryStream(Convert.FromBase64String(data.Substring(data.IndexOf(',')+1)))){
   var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.DecodePixelWidth=960;b.StreamSource=s;b.EndInit();b.Freeze();return b;
  }
 }
 public static Window Shell(string title,int w,int h){
  return new Window{Title=title,Width=w,Height=h,WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=C(Base),Foreground=C(Ink),FontFamily=new FontFamily("Segoe UI")};
 }
}
public class Viewer {
 public Project P;
 public Engine Logic;
 public Canvas Surface;
 public Dictionary<int,string> Values=new Dictionary<int,string>();
 public Dictionary<int,Border> Parts=new Dictionary<int,Border>();
 public Dictionary<int,Button> Buttons=new Dictionary<int,Button>();
 public Action<string> Log;
 public Viewer(Project p,bool design){
  P=p;Logic=new Engine(p);
  Surface=new Canvas{Width=800,Height=Math.Max(500,p.items.Select(x=>x.layout.y+x.layout.h+36).DefaultIfEmpty().Max()),Background=UI.C(p.background,UI.Panel)};
  foreach(var c in p.items){
   var el=Part(c,design);el.IsHitTestVisible=!design;Parts.Add(c.id,el);UI.At(Surface,el,c.layout.x,c.layout.y);
  }
 }
 Border Part(Item c,bool design){
  var border=new Border{Width=c.layout.w,Height=c.layout.h,Background=UI.C(c.bg,c.kind=="out"?UI.Soft:P.background??UI.Panel),BorderBrush=UI.C(c.border,c.bg??P.background??UI.Panel),BorderThickness=new Thickness(c.border==null?0:1),CornerRadius=new CornerRadius(Math.Min(80,Math.Max(0,c.radius??6))),ClipToBounds=true};
  var txt=UI.T(c.label,Math.Max(8,Math.Min(120,c.font??(c.kind=="title"?28:16))),c.color??(c.kind=="out"?UI.Gold:UI.Ink),c.kind=="title");
  if(c.family=="Georgia"||c.family=="Arial"||c.family=="Verdana"||c.family=="monospace")txt.FontFamily=new FontFamily(c.family=="monospace"?"Consolas":c.family);
  txt.TextWrapping=TextWrapping.Wrap;
  border.Child=txt;
  if(c.kind=="field"){
   var dock=new DockPanel();var label=UI.T(c.label,12,c.color??UI.Muted);DockPanel.SetDock(label,Dock.Top);dock.Children.Add(label);
   var t=UI.Input("");t.ToolTip=c.hint;t.FontSize=txt.FontSize;Values[c.id]="";
   t.TextChanged+=(s,e)=>{Values[c.id]=t.Text;foreach(var b in P.items.Where(b=>b.kind=="button"&&b.from==c.id&&b.@event=="input"))Execute(b);};
   dock.Children.Add(t);border.Child=dock;
  }else if(c.kind=="file"){
   Values[c.id]="";
   Button b=null;b=UI.B(c.label,()=>{var d=new OpenFileDialog();if(d.ShowDialog()==true){Values[c.id]=d.FileName;b.Content=Path.GetFileName(d.FileName);}});border.Child=b;
  }else if(c.kind=="button"){
   var b=UI.B(c.label,()=>Execute(c),true);b.FontSize=txt.FontSize;b.FontFamily=txt.FontFamily;
   b.Background=UI.C(c.bg,UI.Gold);b.Foreground=UI.C(c.color,UI.Base);Buttons[c.id]=b;border.Child=b;
  }else if(c.kind=="image"&&c.data!=null)border.Child=new Image{Source=UI.ImageFrom(c.data),Stretch=Stretch.Uniform};
  else if(c.kind=="chart"||c.kind=="table"||c.kind=="tabs"){
   var rows=c.label.Split('\n').Take(80).Select(x=>x.Split(';')).ToList();
   var panel=new StackPanel();var tab=new TabControl();
   double max=1;
   foreach(var line in rows){double x;if(line.Length>1&&double.TryParse(line[1],out x))max=Math.Max(max,x);}
   foreach(var line in rows){
    if(c.kind=="table"){var g=new UniformGrid{Rows=1};foreach(var col in line)g.Children.Add(UI.T(col));panel.Children.Add(g);}
    if(c.kind=="chart"){double n=0;if(line.Length>1)double.TryParse(line[1],out n);var bar=new Grid();bar.Children.Add(new Rectangle{Width=Math.Max(0,n/max)*c.layout.w,Fill=UI.C("#80591A"),HorizontalAlignment=HorizontalAlignment.Left});bar.Children.Add(UI.T(string.Join("   ",line)));panel.Children.Add(bar);}
    if(c.kind=="tabs")tab.Items.Add(new TabItem{Header=line[0],Content=UI.T(string.Join(" ",line.Skip(1)),14,UI.Base)});
   }
   border.Child=c.kind=="tabs"?(UIElement)tab:UI.Scroll(panel);
  }
  return border;
 }
 public void Execute(Item b){
  var dest=Parts[b.to];
  try{
   string v=Logic.Run(b,Values);
   if(Logic.ShowBars){
    var can=new Canvas{Height=74,Background=Brushes.White};double x=10;bool dark=true;
    foreach(char ch in Engine.Bars(v)){int w=ch-'0';if(dark)UI.At(can,new Rectangle{Width=w,Height=54,Fill=Brushes.Black},x,4);x+=w;dark=!dark;}
    can.Width=x+10;UI.At(can,UI.T(v,9,UI.Base),6,54);dest.Child=new Viewbox{Child=can};
   }else{
    var label=UI.Input(v);label.IsReadOnly=true;label.TextWrapping=TextWrapping.Wrap;label.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
    var spec=P.Find(b.to);label.Background=Brushes.Transparent;label.BorderThickness=new Thickness(0);label.Foreground=UI.C(spec.color,UI.Gold);label.FontSize=Math.Min(96,Math.Max(8,spec.font??17));dest.Child=label;
   }
   if(Log!=null)Log("Concluído · "+b.label);
  }catch(Exception ex){dest.Child=UI.T(ex.Message,13,"#FF9595");if(Log!=null)Log(ex.Message);}
 }
 public Window Open(){
  Logic.Check();
  var win=UI.Shell(P.name,860,640);
  win.Content=UI.Scroll(new Viewbox{Child=Surface,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly});
  win.PreviewKeyDown+=(s,e)=>{
   if(Keyboard.Modifiers!=ModifierKeys.Alt)return;
   var b=P.items.Find(x=>x.kind=="button"&&string.Equals(x.hotkey,e.SystemKey.ToString(),StringComparison.OrdinalIgnoreCase));
   if(b!=null){Execute(b);e.Handled=true;}
  };
  return win;
 }
}
#if PLAYER
public class Player {
 [STAThread] public static void Main(){
  var app=new Application();UI.Theme();
  try{var project=Project.Parse(File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"app.synapse")));app.Run(new Viewer(project,false).Open());}
  catch(Exception e){MessageBox.Show(e.Message,"Synapse Runtime");}
 }
}
#endif
}