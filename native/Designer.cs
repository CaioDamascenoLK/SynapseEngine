using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Microsoft.Win32;
using Wire=System.Windows.Shapes.Path;

namespace Synapse {
public partial class Studio {
 void Head(Panel p,string name){var t=UI.T(name,11,UI.Gold,true);t.Margin=new Thickness(5,14,4,7);p.Children.Add(t);}
 void Field(Panel p,string label,string val,Action<string> set,bool multi=false){
  p.Children.Add(UI.T(label,12,UI.Muted));var edit=UI.Input(val);p.Children.Add(edit);
  if(multi){edit.AcceptsReturn=true;edit.TextWrapping=TextWrapping.Wrap;edit.MinHeight=72;}
  edit.LostFocus+=(s,e)=>{
   if(edit.Text==(val??""))return;
   try{set(edit.Text);val=edit.Text;Commit(false);if(IsDesign)RenderDesign();if(page==1)RenderGraph();}
   catch(Exception err){Log(err.Message);edit.Text=val;}
  };
  if(!multi)edit.KeyDown+=(s,e)=>{if(e.Key==Key.Enter)Keyboard.ClearFocus();};
 }
 void Number(Panel p,string label,double v,double min,double max,Action<double> set){Field(p,label,Engine.F(v),s=>{double a=Engine.Num(s);if(a<min||a>max)throw new Exception(label+" · intervalo "+min+" a "+max);set(a);});}
 void ColorField(string label,string color,Action<string> set){Field(right,label,color,s=>{if(s!=""&&!System.Text.RegularExpressions.Regex.IsMatch(s,"^#[0-9a-fA-F]{6}$"))throw new Exception("Use #RRGGBB.");set(s==""?null:s);});}
 void Zoom(double factor){
  frameGraph=false;
  double z=page==1?graphZoom:zoom,n=Math.Min(1.8,Math.Max(.15,z*factor));
  double x=(viewport.HorizontalOffset+viewport.ViewportWidth/2)*n/z-viewport.ViewportWidth/2;
  double y=(viewport.VerticalOffset+viewport.ViewportHeight/2)*n/z-viewport.ViewportHeight/2;
  if(page==1)graphZoom=n;else zoom=n;Redraw();viewport.ScrollToHorizontalOffset(x);viewport.ScrollToVerticalOffset(y);
 }
 void ZoomTools(){
  tools.Children.Add(UI.B("−",()=>Zoom(1/1.2)));tools.Children.Add(UI.B(Math.Round(100*(page==1?graphZoom:zoom))+"%",()=>Zoom(1/(page==1?graphZoom:zoom))));tools.Children.Add(UI.B("+",()=>Zoom(1.2)));
 }
 void Drag(FrameworkElement target,Canvas parent,Action<double,double> move,Action finish){
  target.Cursor=Cursors.SizeAll;
  target.MouseLeftButtonDown+=(s,e)=>{
   var start=e.GetPosition(parent);target.CaptureMouse();e.Handled=true;
   MouseEventHandler change=(o,m)=>{var d=m.GetPosition(parent)-start;move(d.X,d.Y);};
   MouseButtonEventHandler end=null;end=(o,m)=>{target.MouseMove-=change;target.MouseLeftButtonUp-=end;target.ReleaseMouseCapture();finish();};
   target.MouseMove+=change;target.MouseLeftButtonUp+=end;
  };
 }
 bool frameGraph=true;
 Node pending;bool alternate;
 void Graph(){
  if(Current==null||Current.kind!="button")selected=P.items.Where(x=>x.kind=="button").Select(x=>x.id).FirstOrDefault();
  heads.Children.Add(Small("EVENTOS E OPERAÇÕES"));Head(left,"EVENTOS");foreach(var c in P.items.Where(x=>x.kind=="button"))left.Children.Add(UI.B(c.label,()=>{selected=c.id;selection.Clear();pending=null;nodeId=2;frameGraph=true;Redraw();},selected==c.id));
  var b=Current;if(b==null){viewport.Content=UI.T("Insira um botão em Design para começar.");return;}

  var search=UI.Input("");search.ToolTip="Filtrar operações";left.Children.Add(search);
  var lib=new StackPanel();left.Children.Add(lib);
  Action filter=()=>{
   lib.Children.Clear();
   var categories=new Dictionary<string,string>{{"Lógica","if set get call repeat"},{"Matemática","plus minus times divide cf fc"},{"Texto","join trim upper lower count url"},{"Recursos","read hash bars sonar db"}};
   foreach(var cat in categories){
    var matches=cat.Value.Split(' ').Where(k=>Engine.Ops[k].IndexOf(search.Text,StringComparison.OrdinalIgnoreCase)>=0).ToList();
    if(matches.Count>0)Head(lib,cat.Key.ToUpperInvariant());
    foreach(var key in matches){
     var pair=new System.Collections.Generic.KeyValuePair<string,string>(key,Engine.Ops[key]);
     var op=ActionKey("plus",pair.Value,()=>{
   if(b.graph.Count>=64)return;
   var end=b.graph.First(x=>x.key=="to");var prev=b.graph.FirstOrDefault(x=>x.next==end.id);
   nodeId=b.graph.Max(x=>x.id)+1;var n=new Node(nodeId,pair.Key,end.id,end.x,end.y);
   if(prev!=null)prev.next=nodeId;
   if(n.key=="if")n.other=end.id;end.x=Math.Min(19750,end.x+250);b.graph.Add(n);frameGraph=true;Commit();viewport.ScrollToRightEnd();
     });
     op.HorizontalContentAlignment=HorizontalAlignment.Left;lib.Children.Add(op);
    }
   }
  };
  search.TextChanged+=(s,e)=>filter();filter();
  Head(right,"AO CLICAR");
  SelectField(b,true);SelectField(b,false);
  var n0=b.graph.Find(x=>x.id==nodeId);if(n0!=null&&n0.key!="from"&&n0.key!="to"){
   Head(right,"NÓ "+n0.id+"   /   "+n0.key);
   var choose=new ComboBox{Margin=new Thickness(3),ItemsSource=Engine.Ops.Values,SelectedItem=Engine.Ops.ContainsKey(n0.key)?Engine.Ops[n0.key]:null};
   choose.SelectionChanged+=(s,e)=>{n0.key=Engine.Ops.First(x=>x.Value==(string)choose.SelectedItem).Key;n0.@ref=0;n0.other=0;Commit();};right.Children.Add(choose);
   Field(right,"Valor, sufixo ou nome",n0.arg,s=>n0.arg=s);
   if(new[]{"times","minus","plus","divide","if","join"}.Contains(n0.key)){
    var choice=new ComboBox{Margin=new Thickness(3)};choice.Items.Add("Usar valor acima");var fields=P.items.Where(x=>x.kind=="field").ToList();
    foreach(var f in fields)choice.Items.Add(f.label);choice.SelectedIndex=fields.FindIndex(x=>x.id==n0.@ref)+1;
    choice.SelectionChanged+=(s,e)=>{n0.@ref=choice.SelectedIndex>0?fields[choice.SelectedIndex-1].id:0;Commit();};right.Children.Add(choice);
   }
   Field(right,"Comentário",n0.memo,s=>n0.memo=s);
   right.Children.Add(UI.B("Remover nó",()=>{foreach(var x in b.graph){if(x.next==nodeId)x.next=n0.next;if(x.other==nodeId)x.other=n0.next;}b.graph.Remove(n0);pending=null;Commit();}));
  }
  right.Children.Add(UI.B("Importar função .synmod",()=>{
   var file=FilePick("Função Synapse|*.synmod");if(file==null)return;
   var f=Project.Json().Deserialize<Fn>(File.ReadAllText(file));
   if(f==null||string.IsNullOrWhiteSpace(f.name)||f.steps==null||f.steps.Count==0||f.steps.Count>16||P.functions.Any(t=>t.name==f.name)||P.functions.Count>=50||f.steps.Any(t=>t==null||!new[]{"trim","upper","lower","count","url","plus","minus","times","divide","join","repeat"}.Contains(t.key)))throw new Exception("Função inválida, repetida ou incompatível.");
   P.functions.Add(f);Commit();
  }));
  foreach(var fn in P.functions)right.Children.Add(UI.B("ƒ  "+fn.name,()=>{if(n0!=null&&n0.key!="from"&&n0.key!="to"){n0.key="call";n0.arg=fn.name;n0.@ref=0;n0.other=0;Commit();}}));
  right.Children.Add(UI.B("Validar projeto",()=>{new Engine(P).Check();Log("Grafo válido.");}));
  RenderGraph();
  ZoomTools();tools.Children.Add(ActionKey("focus","",()=>{frameGraph=true;Redraw();},"Enquadrar (F)"));tools.Children.Add(UI.T("Saída → entrada    ·    Vermelho = senão",12,UI.Muted));
 }
 void SelectField(Item b,bool input){
  var fields=P.items.Where(x=>input?(x.kind=="field"||x.kind=="file"):x.kind=="out").ToList();
  var box=new ComboBox{Margin=new Thickness(3)};box.Items.Add(input?"Escolher entrada":"Escolher saída");foreach(var f in fields)box.Items.Add(f.id+" · "+f.label);
  box.SelectedIndex=fields.FindIndex(x=>x.id==(input?b.from:b.to))+1;
  box.SelectionChanged+=(s,e)=>{int id=box.SelectedIndex==0?0:fields[box.SelectedIndex-1].id;if(input)b.from=id;else b.to=id;Commit();};right.Children.Add(box);
 }
 public void RenderGraph(){
  var b=Current;if(b==null)return;
  double viewW=stageHost.ActualWidth>200?stageHost.ActualWidth:Math.Max(390,Width-520);
  double viewH=stageHost.ActualHeight>150?stageHost.ActualHeight:400;
  double gw=b.graph.Max(x=>x.x)+222,gh=b.graph.Max(x=>x.y)+145;
  if(frameGraph)graphZoom=Math.Max(.15,Math.Min(1.12,Math.Min((viewW-52)/gw,(viewH-64)/gh)));
  var board=new Canvas{Width=gw,Height=gh,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,LayoutTransform=new ScaleTransform(graphZoom,graphZoom),Background=UI.Dots()};
  var wires=new Canvas();board.Children.Add(wires);
  Action paint=()=>{
   wires.Children.Clear();
   foreach(var a in b.graph)foreach(bool second in new[]{false,true}){
    if(second&&a.key!="if")continue;
    var z=b.graph.Find(x=>x.id==(second?a.other:a.next));if(z==null)continue;
    var start=new Point(a.x+191,a.y+(second?96:67));var end=new Point(z.x+8,z.y+67);
    double dx=Math.Max(40,Math.Abs(end.X-start.X)*.5);
    var fig=new PathFigure{StartPoint=start};fig.Segments.Add(new BezierSegment(new Point(start.X+dx,start.Y),new Point(end.X-dx,end.Y),end,true));
    var wire=new Wire{Data=new PathGeometry(new[]{fig}),Stroke=UI.C(second?"#FF838B":UI.Gold),StrokeThickness=3,Cursor=Cursors.Hand};
    wire.MouseLeftButtonDown+=(s,e)=>{if(second)a.other=0;else a.next=0;Commit();};wires.Children.Add(wire);
   }
  };
  foreach(var n in b.graph){
   double x=n.x,y=n.y;var block=new Canvas{Width=198,Height=116};
   var border=new Border{Background=UI.C(UI.Panel),BorderBrush=UI.C(n.id==nodeId?UI.Gold:"#393E49"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(9),Child=block};
   UI.At(board,border,x,y);border.Tag=n.id;
   string name=n.key=="from"?"Entrada":n.key=="to"?"Saída":Engine.Ops.ContainsKey(n.key)?Engine.Ops[n.key]:n.key;
   var title=UI.T(name,13,UI.Gold,true);title.Width=180;
   var grip=UI.Frame(title,n.key=="from"?"#21453D":n.key=="to"?"#273853":UI.Soft,3);UI.At(block,grip,3,3);
   Drag(grip,board,(dx,dy)=>{n.x=Math.Min(19999,Math.Max(0,Snap(x+dx)));n.y=Math.Min(19999,Math.Max(0,Snap(y+dy)));Canvas.SetLeft(border,n.x);Canvas.SetTop(border,n.y);paint();},()=>{nodeId=n.id;Commit();});
   string info=n.key=="from"?(P.Find(b.from)??new Item()).label:n.key=="to"?(P.Find(b.to)??new Item()).label:n.arg;
   var t=UI.T(string.IsNullOrEmpty(info)?"#"+n.id:info,12);t.Width=128;UI.At(block,t,30,53);t.MouseDown+=(s,e)=>{nodeId=n.id;Redraw();};
   var note=UI.T(n.memo,11,UI.Muted);note.Width=128;UI.At(block,note,30,82);
   if(n.key!="from")UI.At(block,UI.B("●",()=>{if(pending!=null&&pending!=n&&b.graph.Contains(pending)){if(alternate)pending.other=n.id;else pending.next=n.id;pending=null;Commit();}}),-6,49);
   if(n.key!="to")foreach(bool other in new[]{false,true}){
    if(other&&n.key!="if")continue;
    var pin=UI.B("●",()=>{pending=n;alternate=other;status.Text="Selecione a entrada do próximo nó.";});
    pin.Foreground=UI.C(other?"#FF838B":UI.Gold);UI.At(block,pin,171,other?79:49);
   }
  }
  paint();viewport.Content=board;
 }
}
}
