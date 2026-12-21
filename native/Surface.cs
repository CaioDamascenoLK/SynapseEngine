using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Media.Effects;
using System.Globalization;

namespace Synapse {
public partial class Studio {
 readonly Canvas stage=new Canvas{ClipToBounds=true,Background=UI.Dots(),Focusable=true,AllowDrop=true};
 readonly Canvas glass=new Canvas{IsHitTestVisible=false};
 Viewer draft;
 HashSet<int> selection=new HashSet<int>();
 int variant;
 string mode="cursor",gesture="";
 bool gridOn=false,smart=true,autoFit=true,rulers=true,shiftDrag=false;
 double ox,oy,oldx,oldy;
 Point down,screenDown;
 Rect bounds,marquee;
 string handle;
 Dictionary<int,Box> seed=new Dictionary<int,Box>();
 double? guideX,guideY;
 TextBlock zoomText;
 bool IsDesign{get{return page==0||page==2;}}
 int DesignPage{get{return P.target=="site"?2:0;}}
 Box BoxOf(Item c){return c.Pos(variant);}
 List<Item> Chosen{get{return P.items.Where(c=>selection.Contains(c.id)&&!c.locked&&!c.hidden).ToList();}}
 public void Fit(){
  if(!IsDesign){page=DesignPage;Redraw();}
  autoFit=true;Position();
 }
 // Rune ed-ui.fit: uniform fit with an inset. ed-graph.zoomBy: cursor stays anchored.
 void Position(){
  if(!IsDesign||draft==null||stage.ActualWidth<2||stage.ActualHeight<2)return;
  if(autoFit){
   double w=stage.ActualWidth,h=stage.ActualHeight;
   zoom=Math.Max(.025,Math.Min(1.35,Math.Min((w-84)/P.W(variant),(h-108)/P.H(variant))));
   ox=Math.Round((w-P.W(variant)*zoom)/2)+8;oy=Math.Round((h-P.H(variant)*zoom)/2)+12;
  }
  draft.Surface.RenderTransform=new MatrixTransform(zoom,0,0,zoom,ox,oy);
  if(zoomText!=null)zoomText.Text=Math.Round(zoom*100)+"%";
  Overlay();
 }
 void CameraZoom(double k,Point? point=null){
  var a=point??new Point(stage.ActualWidth/2,stage.ActualHeight/2);
  var nz=Math.Max(.025,Math.Min(8,zoom*k));autoFit=false;
  ox=a.X-(a.X-ox)*nz/zoom;oy=a.Y-(a.Y-oy)*nz/zoom;zoom=nz;Position();
 }
 Point World(Point a){return new Point((a.X-ox)/zoom,(a.Y-oy)/zoom);}
 Rect Area(Item c){var a=BoxOf(c);return new Rect(a.x,a.y,a.w,a.h);}
 Rect Union(){
  Rect r=Rect.Empty;foreach(var c in Chosen)r.Union(Area(c));return r;
 }
 Rect ScreenRect(Rect r){return new Rect(ox+r.X*zoom,oy+r.Y*zoom,r.Width*zoom,r.Height*zoom);}
 void L(double x,double y,double a,double b,string color,double thick=1){
  glass.Children.Add(new Line{X1=x,X2=a,Y1=y,Y2=b,Stroke=UI.C(color),StrokeThickness=thick});
 }
 void R(Rect r,string color,string fill=null,double opacity=1){
  var a=new Rectangle{Width=r.Width,Height=r.Height,Stroke=UI.C(color),StrokeThickness=1,Fill=fill==null?Brushes.Transparent:UI.C(fill),Opacity=opacity};
  UI.At(glass,a,r.X,r.Y);
 }
 void TagAt(string name,double x,double y,bool solid=false){
  var txt=UI.T(name,10,solid?Night:"#B6BBC2",solid);txt.Margin=new Thickness(4,1,4,1);
  txt.FontFamily=UI.Code;
  UI.At(glass,new Border{Background=UI.C(solid?Amber:"#1C1C20"),Child=txt,CornerRadius=new CornerRadius(2)},x,y);
 }
 IEnumerable<Tuple<string,Point>> Handles(Rect r){
  foreach(var key in new[]{"nw","n","ne","e","se","s","sw","w"}){
   yield return Tuple.Create(key,new Point(key.Contains("w")?r.Left:key.Contains("e")?r.Right:r.X+r.Width/2,key.Contains("n")?r.Top:key.Contains("s")?r.Bottom:r.Y+r.Height/2));
  }
 }
 string Hit(Point a){
  var r=Union();if(r.IsEmpty)return "";
  foreach(var h in Handles(ScreenRect(r)))if((a-h.Item2).Length<=6)return h.Item1;
  return "";
 }
 void Overlay(){
  glass.Children.Clear();double w=stage.ActualWidth,h=stage.ActualHeight;
  var art=ScreenRect(new Rect(0,0,P.W(variant),P.H(variant)));
  if(gridOn&&zoom>=.55){
   for(double x=Math.Max(ox,ox%(zoom*8));x<Math.Min(w,art.Right);x+=zoom*8)if(x>0)L(x,Math.Max(0,oy),x,Math.Min(h,art.Bottom),"#767A81",.35);
   for(double y=Math.Max(oy,oy%(zoom*8));y<Math.Min(h,art.Bottom);y+=zoom*8)if(y>0)L(Math.Max(0,ox),y,Math.Min(w,art.Right),y,"#767A81",.35);
  }
  TagAt((P.target=="site"?"WEB":"APP")+"  /  "+P.W(variant)+" × "+P.H(variant),ox,oy-21);
  if(guideX.HasValue)L(ox+guideX.Value*zoom,0,ox+guideX.Value*zoom,h,"#FF59A3");
  if(guideY.HasValue)L(0,oy+guideY.Value*zoom,w,oy+guideY.Value*zoom,"#FF59A3");
  var group=Union();
  if(!group.IsEmpty){
   if(Chosen.Count>1)foreach(var c in Chosen)R(ScreenRect(Area(c)),Amber);
   var outer=ScreenRect(group);R(outer,Amber);
   foreach(var t in Handles(outer))R(new Rect(t.Item2.X-3.5,t.Item2.Y-3.5,7,7),Night,Amber);
   TagAt(Math.Round(group.Width)+" × "+Math.Round(group.Height),outer.X+outer.Width/2-32,outer.Bottom+7,true);
  }
  if(gesture=="select"||gesture=="paint"){var m=ScreenRect(marquee);R(m,Amber,Amber,.15);R(m,Amber);}
  if(P.items.Count==0&&art.Width>260){
   var tip=UI.T("Arraste um componente da Biblioteca até aqui\nou desenhe com as ferramentas ao lado.",14,P.target=="site"?"#777A82":UI.Muted);tip.TextAlignment=TextAlignment.Center;tip.Width=art.Width;tip.Margin=new Thickness(0);UI.At(glass,tip,art.X,art.Y+art.Height/2-18);
  }
  if(rulers){
   R(new Rect(0,0,w,18),Line,UI.Panel);R(new Rect(0,0,18,h),Line,UI.Panel);
   int step=1;while(step*zoom<56)step*=2;
   double span=step*zoom;
   for(double x=ox%span;x<w;x+=span){if(x<17)continue;TagAt(Math.Round((x-ox)/zoom).ToString(),x+2,1);for(int i=0;i<4;i++)L(x+i*span/4,i==0?8:14,x+i*span/4,18,"#61656A");}
   for(double y=oy%span;y<h;y+=span){if(y<18)continue;var label=UI.T(Math.Round((y-oy)/zoom).ToString(),9,UI.Muted);label.LayoutTransform=new RotateTransform(-90);label.Margin=new Thickness(0);UI.At(glass,label,2,y+3);for(int i=0;i<4;i++)L(i==0?8:14,y+i*span/4,18,y+i*span/4,"#61656A");}
  }
  status.Text="   "+(mode=="cursor"?"Seleção":mode=="hand"?"Mão":Types.ContainsKey(mode)?Types[mode]:"Desenho")+"    /    "+selection.Count+" selecionada(s)     ·     Roda: zoom     ·     Espaço: mover     ·     F: enquadrar     ·     Tab: painéis";
 }
 public void RenderDesign(){
  if(!IsDesign)return;
  stage.Children.Clear();draft=new Viewer(P,true,variant);
  stage.Children.Add(draft.Surface);stage.Children.Add(glass);Position();
 }
 void BindStage(){
  stage.SizeChanged+=(s,e)=>Position();
  stage.MouseWheel+=(s,e)=>{if(gesture=="")CameraZoom(e.Delta>0?1.15:1/1.15,e.GetPosition(stage));e.Handled=true;};
  stage.MouseDown+=Begin;stage.MouseMove+=Motion;stage.MouseUp+=End;
  stage.LostMouseCapture+=(s,e)=>{if(gesture!="")Cancel();};
  stage.DragOver+=(s,e)=>{e.Effects=e.Data.GetDataPresent("synapse.component")||e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;};
  stage.Drop+=(s,e)=>{
   Point p=World(e.GetPosition(stage));
   if(e.Data.GetDataPresent("synapse.component"))Add((string)e.Data.GetData("synapse.component"),p);
   if(e.Data.GetDataPresent(DataFormats.FileDrop))foreach(var path in ((string[])e.Data.GetData(DataFormats.FileDrop)).Take(8)){
    try{LoadImage(path,p);p.Offset(24,24);}catch(Exception ex){Log(ex.Message);}
   }
  };
 }
 void Begin(object s,MouseButtonEventArgs e){
  if(gesture!="")return;
  stage.Focus();screenDown=e.GetPosition(stage);down=World(screenDown);oldx=ox;oldy=oy;marquee=new Rect(down,down);
  shiftDrag=Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
  var c=P.items.LastOrDefault(i=>!i.hidden&&!i.locked&&Area(i).Contains(down));
  handle=Hit(screenDown);
  if(e.ChangedButton==MouseButton.Right){if(c!=null&&!selection.Contains(c.id))Pick(c.id);PopupAtPointer();return;}
  if(e.ChangedButton==MouseButton.Middle||mode=="hand"||Keyboard.IsKeyDown(Key.Space))gesture="pan";
  else if(mode!="cursor")gesture="paint";
  else if(handle!="")gesture="resize";
  else if(c!=null){
   if(e.ClickCount==2){Pick(c.id);EditText(c);return;}
   if(shiftDrag||!selection.Contains(c.id))Pick(c.id,shiftDrag,false);
   if(!selection.Contains(c.id)){Redraw();return;}
   gesture="move";
  }else{
   if(!shiftDrag){selected=0;selection.Clear();}gesture="select";
  }
  bounds=Union();seed=Chosen.ToDictionary(x=>x.id,x=>BoxOf(x).Copy());
  stage.CaptureMouse();Overlay();e.Handled=true;
 }
 static double Snap(double x){return 8*Math.Round(x/8);}
 double Magnet(double v,double length,bool horizontal,out double? guide){
  guide=null;
  if(Keyboard.Modifiers.HasFlag(ModifierKeys.Alt))return v;
  double delta=0,tolerance=5/zoom;
  double extent=horizontal?P.W(variant):P.H(variant);
  var marks=new List<double>{0,extent*.5,extent};
  if(smart){
   foreach(var i in P.items.Where(t=>!t.hidden&&!selection.Contains(t.id))){
    var a=BoxOf(i);double x=horizontal?a.x:a.y,w=horizontal?a.w:a.h;
    marks.Add(x);marks.Add(x+w/2);marks.Add(x+w);
   }
   foreach(var t in marks)foreach(var edge in new[]{v,v+length/2,v+length})if(Math.Abs(t-edge)<tolerance){guide=t;tolerance=Math.Abs(t-edge);delta=t-edge;}
  }
  if(guide!=null)return v+delta;
  return gridOn||Keyboard.Modifiers.HasFlag(ModifierKeys.Control)?Snap(v):Math.Round(v);
 }
 void Motion(object s,MouseEventArgs e){
  var point=e.GetPosition(stage);
  if(gesture==""){
   var k=Hit(point);
   stage.Cursor=mode=="hand"||Keyboard.IsKeyDown(Key.Space)?Cursors.Hand:mode!="cursor"?Cursors.Cross:k==""?Cursors.Arrow:k=="e"||k=="w"?Cursors.SizeWE:k=="n"||k=="s"?Cursors.SizeNS:k=="ne"||k=="sw"?Cursors.SizeNESW:Cursors.SizeNWSE;return;
  }
  var d=point-screenDown;
  if(gesture=="pan"){autoFit=false;ox=oldx+d.X;oy=oldy+d.Y;Position();return;}
  if(d.Length<2&&gesture=="move")return;
  if(gesture=="paint"||gesture=="select"){marquee=new Rect(down,World(point));Overlay();return;}
  var r=bounds;
  if(r.IsEmpty)return;
  double x=r.X,y=r.Y,w=r.Width,h=r.Height;
  if(gesture=="move"){
   x=Magnet(x+d.X/zoom,w,true,out guideX);y=Magnet(y+d.Y/zoom,h,false,out guideY);
  }else{
   if(handle.Contains("e"))w=Math.Max(8,Magnet(r.Right+d.X/zoom,0,true,out guideX)-x);
   if(handle.Contains("s"))h=Math.Max(8,Magnet(r.Bottom+d.Y/zoom,0,false,out guideY)-y);
   if(handle.Contains("w")){x=Math.Min(r.Right-8,Magnet(x+d.X/zoom,0,true,out guideX));w=r.Right-x;}
   if(handle.Contains("n")){y=Math.Min(r.Bottom-8,Magnet(y+d.Y/zoom,0,false,out guideY));h=r.Bottom-y;}
   if(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)&&handle.Length==2){h=w*r.Height/r.Width;if(handle.Contains("n"))y=r.Bottom-h;}
  }
  foreach(var c in Chosen){
   var a=BoxOf(c);var u=seed[c.id];var el=draft.Parts[c.id];
   a.x=x+(u.x-r.X)*w/r.Width;a.y=y+(u.y-r.Y)*h/r.Height;
   a.w=el.Width=Math.Max(2,u.w*w/r.Width);a.h=el.Height=Math.Max(2,u.h*h/r.Height);Canvas.SetLeft(el,a.x);Canvas.SetTop(el,a.y);
  }
  Overlay();
 }
 void End(object s,MouseButtonEventArgs e){
  if(gesture=="")return;
  var action=gesture;gesture="";stage.ReleaseMouseCapture();guideX=guideY=null;
  if(action=="pan")return;
  if(action=="paint"){
   var kind=mode;mode="cursor";
   if(marquee.Width>6&&marquee.Height>6)Add(kind,marquee.TopLeft,marquee.Size);else Add(kind,down);
   return;
  }
  if(action=="select"){
   if(marquee.Width>2&&marquee.Height>2)foreach(var c in P.items.Where(i=>!i.hidden&&!i.locked&&Area(i).IntersectsWith(marquee)))foreach(var part in Family(c))selection.Add(part.id);
   selected=selection.LastOrDefault();
  }
  Commit();
 }
 void Cancel(){
  if(gesture=="resize"||gesture=="move")foreach(var c in Chosen)if(seed.ContainsKey(c.id))c.Put(variant,seed[c.id]);
  gesture="";guideX=guideY=null;mode="cursor";stage.ReleaseMouseCapture();Redraw();
 }
}
}
