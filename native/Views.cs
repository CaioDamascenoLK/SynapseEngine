using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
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
 public const string Version="3.3";
 public const string Gold="#FFBD31",Base="#0D0D0F",Panel="#131316",Soft="#212126",Muted="#8F9099",Ink="#EFEEEA",Mint="#5EDFB0",Rose="#FF7A8C",Edge="#2A2A30";
 public static readonly FontFamily Plain=new FontFamily("Segoe UI"),Code=new FontFamily("Cascadia Mono, Consolas");
 public static FontFamily Font=Plain;
 // Quem hospeda a janela decide como mostrar erros. O padrão é uma caixa de mensagem.
 public static Action<string> Fail=m=>MessageBox.Show(m,"Synapse");
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
 public static void DarkFrame(Window w){
  w.SourceInitialized+=(s,e)=>{
   try{int on=1;var h=new System.Windows.Interop.WindowInteropHelper(w).Handle;if(DwmSetWindowAttribute(h,20,ref on,4)!=0)DwmSetWindowAttribute(h,19,ref on,4);}
   catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
  };
 }
 public static LinearGradientBrush Glow(){return new LinearGradientBrush(Color.FromRgb(255,206,92),Color.FromRgb(247,164,20),new Point(0,0),new Point(1,1));}
 public static void Theme(){
  var fonts=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"fonts");
  if(File.Exists(Path.Combine(fonts,"Inter-Regular.otf")))Font=new FontFamily(new Uri(fonts+Path.DirectorySeparatorChar),"./#Inter, Segoe UI");
  // Constant WPF control templates. Project strings are never parsed as XAML.
  var r=(ResourceDictionary)XamlReader.Parse(@"<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
   <Style TargetType='Button'><Setter Property='FocusVisualStyle' Value='{x:Null}'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
   <Border x:Name='B' Background='{TemplateBinding Background}' CornerRadius='6' BorderThickness='1' BorderBrush='{TemplateBinding BorderBrush}' Padding='{TemplateBinding Padding}'>
   <ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Center'/></Border>
   <ControlTemplate.Triggers>
   <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='B' Property='BorderBrush' Value='#38FFFFFF'/></Trigger>
   <Trigger Property='IsPressed' Value='True'><Setter TargetName='B' Property='Opacity' Value='.7'/></Trigger>
   <Trigger Property='IsEnabled' Value='False'><Setter TargetName='B' Property='Opacity' Value='.38'/></Trigger>
   <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='B' Property='BorderBrush' Value='#FFE1A0'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
   <Style TargetType='TextBox'><Setter Property='SelectionBrush' Value='#FFBD31'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TextBox'>
    <Border x:Name='B' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='6'>
     <ScrollViewer x:Name='PART_ContentHost' Margin='0' Focusable='False' VerticalAlignment='Stretch'/></Border>
    <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='B' Property='BorderBrush' Value='#4A4A53'/></Trigger>
     <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='B' Property='BorderBrush' Value='#C9932A'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
   <Style TargetType='CheckBox'><Setter Property='Cursor' Value='Hand'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'>
    <StackPanel Orientation='Horizontal' Background='Transparent'><Border x:Name='B' Width='18' Height='18' CornerRadius='5' BorderThickness='1.5' BorderBrush='#6A6B75' Background='#18181C' VerticalAlignment='Center'>
     <Path x:Name='V' Data='M3.5 8 L6.5 11 L12 4.5' Stroke='#141416' StrokeThickness='2.2' StrokeStartLineCap='Round' StrokeEndLineCap='Round' StrokeLineJoin='Round' Visibility='Collapsed'/></Border>
     <ContentPresenter Margin='9,0,0,0' VerticalAlignment='Center'/></StackPanel>
    <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='B' Property='BorderBrush' Value='#FFBD31'/></Trigger>
     <Trigger Property='IsChecked' Value='True'><Setter TargetName='B' Property='Background' Value='#FFBD31'/><Setter TargetName='B' Property='BorderBrush' Value='#FFBD31'/><Setter TargetName='V' Property='Visibility' Value='Visible'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
   <Style TargetType='Slider'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Slider'>
    <Grid Background='Transparent' MinHeight='20'><Border Height='4' CornerRadius='2' Background='#3A3A43' VerticalAlignment='Center' Margin='7,0'/>
     <Track Name='PART_Track'><Track.DecreaseRepeatButton><RepeatButton Command='Slider.DecreaseLarge' Focusable='False'><RepeatButton.Template><ControlTemplate TargetType='RepeatButton'><Border Background='Transparent'><Border Height='4' CornerRadius='2' Background='#FFBD31' VerticalAlignment='Center' Margin='7,0,0,0'/></Border></ControlTemplate></RepeatButton.Template></RepeatButton></Track.DecreaseRepeatButton>
      <Track.IncreaseRepeatButton><RepeatButton Command='Slider.IncreaseLarge' Focusable='False'><RepeatButton.Template><ControlTemplate TargetType='RepeatButton'><Border Background='Transparent'/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.IncreaseRepeatButton>
      <Track.Thumb><Thumb Width='16' Height='16'><Thumb.Template><ControlTemplate TargetType='Thumb'><Ellipse x:Name='E' Fill='#FFF6E2' Stroke='#FFBD31' StrokeThickness='3'/><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='E' Property='StrokeThickness' Value='2'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></Grid>
    </ControlTemplate></Setter.Value></Setter></Style>
   <Style TargetType='ToolTip'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ToolTip'>
    <Border Background='#26262C' BorderBrush='#44444D' BorderThickness='1' CornerRadius='6' Padding='9,6' MaxWidth='330'><ContentPresenter><ContentPresenter.Resources><Style TargetType='TextBlock'><Setter Property='Foreground' Value='#EFEEEA'/><Setter Property='FontSize' Value='12'/><Setter Property='TextWrapping' Value='Wrap'/></Style></ContentPresenter.Resources></ContentPresenter></Border></ControlTemplate></Setter.Value></Setter></Style>
   <Style TargetType='ComboBox'><Setter Property='Height' Value='31'/><Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBox'>
     <Grid><ToggleButton x:Name='T' Focusable='False' IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'>
       <ToggleButton.Template><ControlTemplate TargetType='ToggleButton'><Border x:Name='B' Background='#0D0D0F' CornerRadius='6' BorderThickness='1' BorderBrush='#2F2F36'><Path Data='M0 0 L4 4 L8 0' Stroke='#A9AAB3' StrokeThickness='1.6' StrokeStartLineCap='Round' StrokeEndLineCap='Round' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,1,11,0'/></Border>
        <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='B' Property='BorderBrush' Value='#4A4A53'/></Trigger><Trigger Property='IsChecked' Value='True'><Setter TargetName='B' Property='BorderBrush' Value='#C9932A'/></Trigger></ControlTemplate.Triggers></ControlTemplate></ToggleButton.Template>
     </ToggleButton>
     <ContentPresenter IsHitTestVisible='False' Content='{TemplateBinding SelectionBoxItem}' ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}' TextElement.Foreground='#EFEEEA' TextElement.FontSize='12.5' VerticalAlignment='Center' Margin='10,0,28,0'/>
     <Popup Name='PART_Popup' Placement='Bottom' VerticalOffset='4' IsOpen='{TemplateBinding IsDropDownOpen}' AllowsTransparency='True'>
       <Border MinWidth='{Binding ActualWidth,RelativeSource={RelativeSource TemplatedParent}}' Background='#1B1B1F' BorderBrush='#3B3B43' BorderThickness='1' CornerRadius='7' Padding='4'><ScrollViewer MaxHeight='330'><ItemsPresenter/></ScrollViewer></Border>
     </Popup></Grid></ControlTemplate></Setter.Value></Setter>
   </Style>
   <Style TargetType='ComboBoxItem'><Setter Property='Foreground' Value='#EFEEEA'/><Setter Property='FontSize' Value='12.5'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBoxItem'>
    <Border x:Name='item' Background='Transparent' CornerRadius='5' Padding='9,6'><ContentPresenter/></Border>
    <ControlTemplate.Triggers><Trigger Property='IsSelected' Value='True'><Setter Property='Foreground' Value='#FFBD31'/></Trigger><Trigger Property='IsHighlighted' Value='True'><Setter TargetName='item' Property='Background' Value='#33291A'/></Trigger></ControlTemplate.Triggers>
   </ControlTemplate></Setter.Value></Setter></Style>
   <Style TargetType='ScrollBar'><Setter Property='MinWidth' Value='0'/><Setter Property='MinHeight' Value='0'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
     <Grid Background='Transparent'><Track Name='PART_Track' IsDirectionReversed='True' Orientation='{TemplateBinding Orientation}'>
      <Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0' Focusable='False'/></Track.DecreaseRepeatButton>
      <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border x:Name='B' Background='#3A3A42' CornerRadius='3' Margin='2'/><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='B' Property='Background' Value='#5A5A65'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
      <Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0' Focusable='False'/></Track.IncreaseRepeatButton>
     </Track></Grid>
     <ControlTemplate.Triggers><Trigger Property='Orientation' Value='Horizontal'><Setter TargetName='PART_Track' Property='IsDirectionReversed' Value='False'/></Trigger></ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
    <Style.Triggers><Trigger Property='Orientation' Value='Vertical'><Setter Property='Width' Value='10'/></Trigger><Trigger Property='Orientation' Value='Horizontal'><Setter Property='Height' Value='10'/></Trigger></Style.Triggers>
   </Style>
   </ResourceDictionary>");
  Application.Current.Resources.MergedDictionaries.Add(r);
 }
 public static Brush Dots(){
  var shape=new GeometryDrawing(C("#2C2C33"),null,new EllipseGeometry(new Point(1,1),1,1));
  var group=new DrawingGroup();group.Children.Add(new GeometryDrawing(C("#0B0B0D"),null,new RectangleGeometry(new Rect(0,0,20,20))));group.Children.Add(shape);
  return new DrawingBrush(group){TileMode=TileMode.Tile,ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,20,20)};
 }
 public static TextBlock T(string s,double size=13,string color=Ink,bool bold=false){
  return new TextBlock{Text=s,Foreground=C(color),FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis,Margin=new Thickness(5,4,5,4)};
 }
 public static Button B(string s,Action go,bool gold=false){
  var b=new Button{Content=s,Foreground=C(gold?Base:Ink),Background=C(gold?Gold:Soft),BorderBrush=Brushes.Transparent,Padding=new Thickness(10,6,10,6),Margin=new Thickness(2),Cursor=Cursors.Hand,FontSize=12,FontWeight=FontWeights.SemiBold};
  b.Click+=(sender,e)=>{try{go();}catch(Exception ex){Fail(ex.Message);}};return b;
 }
 public static TextBox Input(string s){
  return new TextBox{Text=s??"",FontSize=13,Background=C(Base),Foreground=C(Ink),CaretBrush=C(Gold),BorderBrush=C("#2F2F36"),BorderThickness=new Thickness(1),Padding=new Thickness(7,6,7,6),Margin=new Thickness(3),VerticalContentAlignment=VerticalAlignment.Center};
 }
 public static StackPanel Row(params UIElement[] els){var p=new StackPanel{Orientation=Orientation.Horizontal};foreach(var e in els)p.Children.Add(e);return p;}
 public static ScrollViewer Scroll(UIElement el,bool both=false){return new ScrollViewer{Content=el,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=both?ScrollBarVisibility.Auto:ScrollBarVisibility.Disabled};}
 public static Border Frame(UIElement child,string bg=Panel,int pad=8){
  return new Border{Background=C(bg),Child=child,Padding=new Thickness(pad)};
 }
 public static void At(Canvas canvas,UIElement el,double x,double y){canvas.Children.Add(el);Canvas.SetLeft(el,x);Canvas.SetTop(el,y);}
 static readonly System.Runtime.CompilerServices.ConditionalWeakTable<string,BitmapImage> cache=new System.Runtime.CompilerServices.ConditionalWeakTable<string,BitmapImage>();
 public static BitmapImage ImageFrom(string data){
  if(string.IsNullOrEmpty(data)||!data.StartsWith("data:image/")||!data.Contains(";base64,"))return null;
  BitmapImage ready;if(cache.TryGetValue(data,out ready))return ready;
  using(var s=new MemoryStream(Convert.FromBase64String(data.Substring(data.IndexOf(',')+1)))){
   var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.DecodePixelWidth=960;b.StreamSource=s;b.EndInit();b.Freeze();cache.Add(data,b);return b;
  }
 }
 public static Window Shell(string title,int w,int h){
  var win=new Window{Title=title,Width=w,Height=h,WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=C(Base),Foreground=C(Ink),FontFamily=Font};DarkFrame(win);return win;
 }
}
sealed class Scope:FrameworkElement {
 public Wave.Clip clip;
 public double position,scale=1;
 public string ink;
 protected override void OnRender(DrawingContext dc){
  double w=ActualWidth,h=ActualHeight;
  if(w<5||h<8||clip==null)return;
  dc.DrawRectangle(UI.C("#0F0F12"),null,new Rect(0,0,w,h));
  var grid=new Pen(UI.C("#26262C"),1);
  for(int x=0;x<9;x++)dc.DrawLine(grid,new Point(x*w/8,0),new Point(x*w/8,h));
  for(int y=1;y<4;y++)dc.DrawLine(grid,new Point(0,h*y/4),new Point(w,h*y/4));
  var signal=new Pen(UI.C(ink),1.55);var clipPen=new Pen(UI.C("#FF706E"),1.55);
  int n=clip.peaks.Length;double mid=h*.5;
  for(int x=0;x<w;x+=2){
   int level=0;for(int i=(int)(x*n/w);i<Math.Min(n,(x+2)*n/w);i++)level=Math.Max(level,clip.peaks[i]);
   double amp=scale*level/32768,dy=Math.Max(.5,Math.Min(1,amp)*(mid-2));
   dc.DrawLine(amp>=1?clipPen:signal,new Point(x,mid-dy),new Point(x,mid+dy));
  }
  if(position>=0)dc.DrawLine(new Pen(UI.C("#F1F3F6"),1.3),new Point(position*w,0),new Point(position*w,h));
 }
}
public class Viewer {
 public Project P;
 public Engine Logic;
 public Canvas Surface;
 public Dictionary<int,Val> Values=new Dictionary<int,Val>();
 public Dictionary<int,Border> Parts=new Dictionary<int,Border>();
 public Dictionary<int,Button> Buttons=new Dictionary<int,Button>();
 public Action<string> Log;
 public Viewer(Project p,bool design,int device=0){
  P=p;Logic=new Engine(p);
  Surface=new Canvas{Width=p.W(device),Height=p.H(device)>0?p.H(device):Math.Max(500,p.items.Select(i=>i.Pos(device).Bottom()+36).DefaultIfEmpty().Max()),ClipToBounds=!design,Background=UI.C(p.background,UI.Panel)};
  foreach(var c in p.items){
   var a=c.Pos(device);var el=Part(c,design,a,device);el.IsHitTestVisible=!design;el.Opacity=c.opacity;Parts.Add(c.id,el);el.Visibility=c.hidden?Visibility.Collapsed:Visibility.Visible;UI.At(Surface,el,a.x,a.y);
  }
  // Textos do projeto não herdam a fonte do editor: a prancheta precisa ser igual ao aplicativo exportado.
  System.Windows.Documents.TextElement.SetFontFamily(Surface,UI.Plain);
  Logic.SaveAs=(name,filter)=>(string)Surface.Dispatcher.Invoke(new Func<string>(()=>{
   var d=new SaveFileDialog{FileName=name,Filter=filter,OverwritePrompt=true};return d.ShowDialog()==true?d.FileName:null;}));
  Logic.Change=(n,v)=>{
   if(!Surface.Dispatcher.CheckAccess()){Surface.Dispatcher.Invoke(new Action(()=>Logic.Change(n,v)));return;}
   var host=Parts[n.target];
   if(n.key=="show")host.Visibility=Engine.Num(v)!=0?Visibility.Visible:Visibility.Collapsed;
   if(n.key=="alpha")host.Opacity=Engine.Percent(Engine.Num(v))/100;
   if(n.key=="setcolor")host.Background=UI.C(v);
   if(n.key=="settext"){
    if(host.Child is Button)((Button)host.Child).Content=v;
    else if(host.Child is TextBlock)((TextBlock)host.Child).Text=v;
    else if(host.Child is TextBox)((TextBox)host.Child).Text=v;
   }
  };
 }
 void Changed(Item c,Val v){
  Values[c.id]=v;
  foreach(var b in P.items.Where(b=>b.kind=="button"&&b.from==c.id&&b.@event=="input"))Execute(b,true);
 }
 UIElement Progress(Item c,double value){
  double pct=Engine.Percent(value);
  var grid=new Grid{Margin=new Thickness(5)};
  var bar=new ProgressBar{Minimum=0,Maximum=100,Value=pct,Foreground=UI.C(c.color,UI.Gold),Background=UI.C("#373A43"),BorderThickness=new Thickness(0),Height=9,VerticalAlignment=VerticalAlignment.Bottom};
  grid.Children.Add(bar);var text=UI.T(c.label+"    "+Math.Round(pct)+"%",13,c.color??UI.Ink,true);text.Margin=new Thickness(0,0,0,12);grid.Children.Add(text);return grid;
 }
 Border Part(Item c,bool design,Box a,int device){
  var border=new Border{Width=a.w,Height=a.h,Background=c.bg==null&&c.kind!="out"?(Brush)Brushes.Transparent:UI.C(c.bg,UI.Soft),BorderBrush=UI.C(c.border,c.bg??P.background??UI.Panel),BorderThickness=new Thickness(c.border==null?0:c.stroke),CornerRadius=new CornerRadius(Math.Min(80,Math.Max(0,c.radius??6))),ClipToBounds=true};
  var txt=UI.T(c.label,Math.Max(8,Math.Min(120,c.Font(device))),c.color??(c.kind=="out"?UI.Gold:UI.Ink),c.kind=="title");
  if(c.family=="Segoe UI Light"||c.family=="Segoe UI Black"||c.family=="Consolas"||c.family=="Times New Roman"||c.family=="Georgia"||c.family=="Arial"||c.family=="Verdana"||c.family=="monospace")txt.FontFamily=new FontFamily(c.family=="monospace"?"Consolas":c.family);
  txt.TextWrapping=TextWrapping.Wrap;
  txt.TextAlignment=c.align=="center"?TextAlignment.Center:c.align=="right"?TextAlignment.Right:TextAlignment.Left;
  txt.FontWeight=c.bold?FontWeights.Bold:c.kind=="title"?FontWeights.SemiBold:FontWeights.Normal;
  txt.FontStyle=c.italic?FontStyles.Italic:FontStyles.Normal;
  border.Child=txt;
  if(c.kind=="ellipse"){border.CornerRadius=new CornerRadius(20000);border.Child=null;}
  if(c.kind=="rect"||c.kind=="panel"||c.kind=="line")border.Child=null;
  if(c.kind=="progress")border.Child=Progress(c,c.value);
  if(c.kind=="check"){
   var tick=new CheckBox{Content=c.label,Foreground=txt.Foreground,FontSize=txt.FontSize,VerticalAlignment=VerticalAlignment.Center,VerticalContentAlignment=VerticalAlignment.Center,Margin=new Thickness(6),IsChecked=c.value!=0};
   Values[c.id]=Engine.Initial(c);tick.Checked+=(s,e)=>Changed(c,"1");tick.Unchecked+=(s,e)=>Changed(c,"0");border.Child=tick;
  }
  if(c.kind=="select"||c.kind=="slider"){
   var layout=new DockPanel{Margin=new Thickness(4)};var name=UI.T(c.label,13,c.color??UI.Ink);
   DockPanel.SetDock(name,Dock.Top);layout.Children.Add(name);
   Values[c.id]=Engine.Initial(c);
   if(c.kind=="select"){
    var combo=new ComboBox{ItemsSource=Engine.Options(c),SelectedIndex=0,VerticalAlignment=VerticalAlignment.Center};
    combo.SelectionChanged+=(s,e)=>Changed(c,(string)combo.SelectedItem??"");layout.Children.Add(combo);
   }else{
    var slider=new Slider{Minimum=0,Maximum=100,Value=Engine.Percent(c.value),IsSnapToTickEnabled=true,TickFrequency=1,VerticalAlignment=VerticalAlignment.Center};
    name.Text=c.label+"    "+Values[c.id];slider.ValueChanged+=(s,e)=>{name.Text=c.label+"    "+slider.Value;Changed(c,Engine.F(slider.Value));};layout.Children.Add(slider);
   }
   border.Child=layout;
  }
  if(c.kind=="link"){
   txt.TextDecorations=TextDecorations.Underline;border.Cursor=Cursors.Hand;
   if(!design)border.MouseLeftButtonUp+=(s,e)=>{Uri dest;if(Uri.TryCreate(c.href,UriKind.Absolute,out dest)&&dest.Scheme==Uri.UriSchemeHttps&&MessageBox.Show("Abrir "+dest+"?","Link",MessageBoxButton.YesNo)==MessageBoxResult.Yes)System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dest.AbsoluteUri){UseShellExecute=true});};
  }
  if(c.kind=="field"||c.kind=="multiline"){
   var dock=new DockPanel();var label=UI.T(c.label,12,c.color??UI.Muted);label.FontFamily=txt.FontFamily;label.FontStyle=txt.FontStyle;label.FontWeight=txt.FontWeight;DockPanel.SetDock(label,Dock.Top);dock.Children.Add(label);
   var t=UI.Input("");t.ToolTip=c.hint;t.FontSize=txt.FontSize;t.FontFamily=txt.FontFamily;t.TextAlignment=txt.TextAlignment;Values[c.id]="";
   if(c.kind=="multiline"){t.AcceptsReturn=true;t.TextWrapping=TextWrapping.Wrap;t.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;t.VerticalContentAlignment=VerticalAlignment.Top;}
   t.TextChanged+=(s,e)=>Changed(c,t.Text);
   dock.Children.Add(t);border.Child=dock;
  }else if(c.kind=="file"){
   Values[c.id]=Val.OfFile("");
   var b=UI.B(c.label,()=>{});b.Margin=new Thickness(0);b.FontSize=txt.FontSize;b.Background=Brushes.Transparent;b.BorderBrush=UI.C("#5A5A65");b.Foreground=txt.Foreground;
   Action<string> pick=path=>{b.Content=new TextBlock{Text=Path.GetFileName(path),TextTrimming=TextTrimming.CharacterEllipsis};b.ToolTip=path;Changed(c,Val.OfFile(path));};
   if(!design){
    b.Click+=(s,e)=>{var d=new OpenFileDialog();if(d.ShowDialog()==true)pick(d.FileName);};
    border.AllowDrop=true;border.Drop+=(s,e)=>{var files=e.Data.GetData(DataFormats.FileDrop) as string[];if(files!=null&&File.Exists(files[0]))pick(files[0]);};
   }
   border.Child=b;
  }else if(c.kind=="button"){
   var b=UI.B(c.label,()=>Execute(c),true);b.FontSize=txt.FontSize;b.FontFamily=txt.FontFamily;b.FontStyle=txt.FontStyle;b.FontWeight=c.bold?FontWeights.Bold:FontWeights.SemiBold;
   b.HorizontalContentAlignment=c.align=="left"?HorizontalAlignment.Left:c.align=="right"?HorizontalAlignment.Right:HorizontalAlignment.Center;
   b.Background=Brushes.Transparent;border.Background=UI.C(c.bg,UI.Gold);b.Margin=new Thickness(0);b.Foreground=UI.C(c.color,UI.Base);Buttons[c.id]=b;border.Child=b;
  }else if(c.kind=="image"&&c.data!=null)border.Child=new Image{Source=UI.ImageFrom(c.data),Stretch=Stretch.Uniform};
  else if(c.kind=="chart"||c.kind=="table"||c.kind=="tabs"){
   var rows=c.label.Split('\n').Take(80).Select(x=>x.Split(';')).ToList();
   var panel=new StackPanel();var tab=new TabControl();
   double max=1;
   foreach(var line in rows){double x;if(line.Length>1&&Engine.TryNum(line[1],out x))max=Math.Max(max,x);}
   foreach(var line in rows){
    if(c.kind=="table"){var g=new UniformGrid{Rows=1};foreach(var col in line)g.Children.Add(UI.T(col));panel.Children.Add(g);}
    if(c.kind=="chart"){double n=0;if(line.Length>1)Engine.TryNum(line[1],out n);var bar=new Grid();bar.Children.Add(new Rectangle{Width=Math.Max(0,n/max)*a.w,Fill=UI.C("#80591A"),HorizontalAlignment=HorizontalAlignment.Left});bar.Children.Add(UI.T(string.Join("   ",line)));panel.Children.Add(bar);}
    if(c.kind=="tabs")tab.Items.Add(new TabItem{Header=line[0],Content=UI.T(string.Join(" ",line.Skip(1)),14,UI.Base)});
   }
   border.Child=c.kind=="tabs"?(UIElement)tab:UI.Scroll(panel);
  }
  if(c.shadow=="soft"||c.shadow=="deep")border.Effect=new System.Windows.Media.Effects.DropShadowEffect{Direction=270,ShadowDepth=c.shadow=="soft"?6:14,BlurRadius=c.shadow=="soft"?18:40,Opacity=c.shadow=="soft"?.35:.55};
  if(!design&&(c.hover!=null||c.pressed!=null)){
   var original=border.Background;
   Action refresh=()=>border.Background=border.IsMouseOver?(Mouse.LeftButton==MouseButtonState.Pressed&&c.pressed!=null?UI.C(c.pressed):c.hover!=null?UI.C(c.hover):original):original;
   border.MouseEnter+=(s,e)=>refresh();border.MouseLeave+=(s,e)=>refresh();
   border.PreviewMouseLeftButtonDown+=(s,e)=>refresh();border.PreviewMouseLeftButtonUp+=(s,e)=>refresh();
  }
  return border;
 }
 sealed class Job{public CancellationTokenSource Stop=new CancellationTokenSource();public bool Again;public object Face;}
 readonly Dictionary<int,Job> jobs=new Dictionary<int,Job>();
 public bool Busy{get{return jobs.Count>0;}}
 public void StopAll(){foreach(var j in jobs.Values){j.Again=false;j.Stop.Cancel();}}
 // Fluxos leves respondem na hora. Arquivo, banco e áudio saem da thread da tela.
 public void Execute(Item b,bool automatic=false){
  Job job;
  if(jobs.TryGetValue(b.id,out job)){job.Again=automatic;job.Stop.Cancel();return;}
  if(!Engine.Heavy(b)){
   try{Finish(b,Logic.Eval(b,Values),null);}catch(Exception ex){Finish(b,null,ex);}
   return;
  }
  job=new Job{Face=Buttons[b.id].Content};jobs[b.id]=job;
  Buttons[b.id].Content="Processando…   Cancelar";
  Parts[b.to].Child=UI.T("Processando…",14,UI.Muted);
  var input=new Dictionary<int,Val>(Values);var token=job.Stop.Token;
  Task.Run(()=>Logic.Eval(b,input,token)).ContinueWith(t=>Surface.Dispatcher.BeginInvoke(new Action(()=>{
   jobs.Remove(b.id);Buttons[b.id].Content=job.Face;
   var error=t.IsCanceled?new OperationCanceledException():t.Exception==null?null:t.Exception.InnerException;
   if(job.Again){Execute(b,true);return;}
   Finish(b,error==null?t.Result:null,error);
  })));
 }
 void Finish(Item b,Val v,Exception error){
  var dest=Parts[b.to];
  if(error is OperationCanceledException){dest.Child=UI.T("Cancelado",14,UI.Muted);if(Log!=null)Log("Cancelado · "+b.label);return;}
  try{
   if(error!=null)throw error;
   dest.Child=Show(P.Find(b.to),v);
   if(Log!=null)Log("Concluído · "+b.label+" · "+v.Preview());
  }catch(Exception ex){
   var t=UI.T(ex.Message,13,"#FF9595");t.TextWrapping=TextWrapping.Wrap;dest.Child=t;if(Log!=null)Log("Erro · "+b.label+" · "+ex.Message);
  }
 }
 UIElement Show(Item spec,Val v){
  if(spec.kind=="progress")return Progress(spec,v.Number);
  string ink=spec.color??UI.Gold;
  if(v.Bars){
   var can=new Canvas{Height=74,Background=Brushes.White};double x=10;bool dark=true;
   foreach(char ch in Engine.Bars(v.Text)){int w=ch-'0';if(dark)UI.At(can,new Rectangle{Width=w,Height=54,Fill=Brushes.Black},x,4);x+=w;dark=!dark;}
   can.Width=x+10;UI.At(can,UI.T(v.Text,9,UI.Base),6,54);return new Viewbox{Child=can};
  }
  if(v.Type==Kind.Table)return TableView(v.Table,ink);
  if(v.Type==Kind.Audio)return AudioView(v.Audio,ink);
  if(v.Type==Kind.File){
   var path=v.Text;var name=UI.T(Path.GetFileName(path),14,ink,true);name.ToolTip=path;if(path=="")return name;
   var show=UI.B("Mostrar na pasta",()=>{if(File.Exists(path))System.Diagnostics.Process.Start("explorer.exe","/select,\""+path+"\"");});DockPanel.SetDock(show,Dock.Right);show.VerticalAlignment=VerticalAlignment.Center;
   var row=new DockPanel();row.Children.Add(show);row.Children.Add(name);return row;
  }
  var label=UI.Input(v.Text);label.IsReadOnly=true;label.TextWrapping=TextWrapping.Wrap;label.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
  label.FontFamily=UI.Plain;label.Background=Brushes.Transparent;label.BorderThickness=new Thickness(0);label.Foreground=UI.C(ink,UI.Gold);label.FontSize=Math.Min(96,Math.Max(8,spec.font??17));
  return label;
 }
 public static UIElement TableView(Sheet t,string ink,int max=200){
  var g=new Grid();int n=Math.Min(t.columns.Count,24);
  for(int i=0;i<n;i++)g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star),MinWidth=74});
  Action<int,string[],bool> line=(r,cells,head)=>{
   g.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
   for(int i=0;i<n;i++){
    var c=new Border{BorderBrush=UI.C("#7F8088"),BorderThickness=new Thickness(0,0,0,head?1:.35),Child=UI.T(i<cells.Length?cells[i]??"":"",13,ink,head)};
    if(!head)c.Opacity=.9;Grid.SetRow(c,r);Grid.SetColumn(c,i);g.Children.Add(c);
   }
  };
  line(0,t.columns.ToArray(),true);for(int r=0;r<Math.Min(max,t.rows.Count);r++)line(r+1,t.rows[r],false);
  var all=new StackPanel();all.Children.Add(g);
  if(t.rows.Count>max||t.limited)all.Children.Add(UI.T(t.rows.Count>max?"Mostrando "+max+" de "+t.rows.Count+" linhas":"Mostrando as primeiras "+t.rows.Count+" linhas",12,UI.Muted));
  return UI.Scroll(all,true);
 }
 System.Media.SoundPlayer speaker;
 void Silence(){if(speaker!=null){speaker.Stop();speaker.Dispose();speaker=null;}}
 UIElement AudioView(Wave.Sound sound,string ink){
  var row=new DockPanel{Margin=new Thickness(4)};bool on=false;Button play=null;
  play=UI.B("Ouvir",()=>{Silence();on=!on;play.Content=on?"Parar":"Ouvir";if(on){speaker=new System.Media.SoundPlayer(new MemoryStream(sound.Bytes()));speaker.Play();}});
  play.VerticalAlignment=VerticalAlignment.Center;DockPanel.SetDock(play,Dock.Left);row.Children.Add(play);
  var info=UI.T(sound.ToString(),11,UI.Muted);DockPanel.SetDock(info,Dock.Bottom);row.Children.Add(info);
  row.Children.Add(new Scope{clip=sound.Measure(),ink=ink,position=-1,Margin=new Thickness(5,2,5,0),MinHeight=18});return row;
 }
 public Window Open(){
  Logic.Check();
  var win=UI.Shell(P.name,(int)Math.Min(SystemParameters.WorkArea.Width,Surface.Width+28),(int)Math.Min(SystemParameters.WorkArea.Height,Surface.Height+50));win.Background=UI.C(P.background,UI.Panel);
  win.Content=UI.Scroll(new Viewbox{Child=Surface,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly});
  win.Closed+=(s,e)=>{StopAll();Silence();};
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
