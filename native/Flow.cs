using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
namespace Synapse {
public partial class Studio {
 readonly Canvas flow=new Canvas{Focusable=true,Background=UI.Dots(),ClipToBounds=true,AllowDrop=true};
 readonly Canvas flowBoard=new Canvas(),wires=new Canvas();
 readonly Canvas map=new Canvas{Width=144,Height=80,ClipToBounds=true,Background=UI.C("#1A1C22"),Cursor=Cursors.Hand};
 readonly HashSet<int> nodesChosen=new HashSet<int>();
 readonly Dictionary<int,Border> blocks=new Dictionary<int,Border>();
 readonly Dictionary<int,Point> origins=new Dictionary<int,Point>();
 readonly Rectangle boxSelect=new Rectangle{IsHitTestVisible=false,Stroke=UI.C(Amber),Fill=UI.C(Tint),Opacity=.55};
 bool graphBound,showMap=true,snapNodes=true;
 double gx,gy,miniScale,mx,my;
 Point firstMouse,baseCamera,wireTip;
 string drag="";
 Item eventOwner;
 TextBlock flowScale;
 static bool Terminal(Node n){return n.key=="from"||n.key=="to";}
 Point GraphAt(Point pt){return new Point((pt.X-gx)/graphZoom,(pt.Y-gy)/graphZoom);}
 double LimitNode(double pos){return Math.Max(-1000000,Math.Min(1000000,pos));}
 void SetZoom(double k,Point? pivot=null){
  var p=pivot??new Point(flow.ActualWidth/2,flow.ActualHeight/2);
  var a=GraphAt(p);graphZoom=Math.Max(.025,Math.Min(3.5,graphZoom*k));
  gx=p.X-a.X*graphZoom;gy=p.Y-a.Y*graphZoom;frameGraph=false;TransformFlow();
 }
 Rect NodeBounds(IEnumerable<Node> nodes){
  var r=Rect.Empty;foreach(var n in nodes)r.Union(new Rect(n.x,n.y,200,116));return r;
 }
 // Port of Rune ed-graph.js frameAll and zoomBy. The graph origin is independent of its bounding box.
 void FitNodes(bool selectionOnly=false){
  if(Current==null||Current.graph==null||flow.ActualWidth<10||flow.ActualHeight<10)return;
  var r=NodeBounds(Current.graph.Where(n=>!selectionOnly||nodesChosen.Contains(n.id)));
  if(r.IsEmpty)return;
  graphZoom=Math.Max(.0001,Math.Min(1.18,Math.Min((flow.ActualWidth-86)/r.Width,(flow.ActualHeight-108)/r.Height)));
  gx=(flow.ActualWidth-r.Width*graphZoom)/2-r.X*graphZoom;
  gy=(flow.ActualHeight-r.Height*graphZoom)/2-r.Y*graphZoom;
  frameGraph=false;TransformFlow();
 }
 void TransformFlow(){
  flowBoard.RenderTransform=new MatrixTransform(graphZoom,0,0,graphZoom,gx,gy);
  if(flowScale!=null)flowScale.Text=Math.Round(graphZoom*100)+"%";
  if(page!=1||Current==null||Current.graph==null)return;
  map.Visibility=showMap&&flow.ActualWidth>550&&flow.ActualHeight>310?Visibility.Visible:Visibility.Collapsed;
  if(map.Visibility!=Visibility.Visible)return;
  Canvas.SetLeft(map,flow.ActualWidth-158);Canvas.SetTop(map,flow.ActualHeight-94);
  map.Children.Clear();
  var r=NodeBounds(Current.graph);
  var view=new Rect(GraphAt(new Point()),GraphAt(new Point(flow.ActualWidth,flow.ActualHeight)));
  r.Union(view);miniScale=Math.Min(132/r.Width,68/r.Height);
  mx=(144-r.Width*miniScale)/2-r.X*miniScale;my=(80-r.Height*miniScale)/2-r.Y*miniScale;
  foreach(var n in Current.graph)UI.At(map,new Rectangle{Width=Math.Max(2,200*miniScale),Height=Math.Max(1,116*miniScale),Fill=UI.C(nodesChosen.Contains(n.id)?Amber:"#788597")},mx+n.x*miniScale,my+n.y*miniScale);
  UI.At(map,new Rectangle{Width=view.Width*miniScale,Height=view.Height*miniScale,Stroke=UI.C("#D5D8DE")},mx+view.X*miniScale,my+view.Y*miniScale);
 }
 void AddNode(string key,Point? where){
  var b=Current;if(b==null||b.graph==null||!Engine.Ops.ContainsKey(key))return;
  if(b.graph.Count>=64)throw new Exception("Máximo de 64 nós por evento.");
  var end=b.graph.First(x=>x.key=="to");var prev=b.graph.FirstOrDefault(x=>x.id==nodeId&&!Terminal(x));
  bool other=pending!=null&&alternate;
  if(pending!=null&&b.graph.Contains(pending))prev=pending;
  if(prev==null)prev=b.graph.FirstOrDefault(x=>x.next==end.id);
  var dst=prev==null?end:b.graph.FirstOrDefault(x=>x.id==(other?prev.other:prev.next))??end;
  var pos=where??new Point(dst.x,dst.y);
  if(!where.HasValue)foreach(var x in b.graph.Where(x=>x.x>=dst.x-2).ToArray()){x.x=LimitNode(x.x+258);}
  var n=new Node(b.graph.Max(x=>x.id)+1,key,dst.id,LimitNode(pos.X),LimitNode(pos.Y));
  if(prev!=null){if(other)prev.other=n.id;else prev.next=n.id;}
  if(key=="if")n.other=0;
  if(key=="times"||key=="divide"||key=="repeat")n.arg="1";else if(new[]{"plus","minus","if"}.Contains(key))n.arg="0";
  b.graph.Add(n);pending=null;nodesChosen.Clear();nodesChosen.Add(nodeId=n.id);
  if(!where.HasValue){double sx=n.x*graphZoom+gx;if(sx<0||sx+215*graphZoom>flow.ActualWidth)gx=flow.ActualWidth/2-(n.x+100)*graphZoom;}
  Commit();
 }
 void DeleteNodes(){
  var b=Current;if(b==null||b.graph==null)return;
  var gone=b.graph.Where(t=>nodesChosen.Contains(t.id)&&!Terminal(t)).ToDictionary(n=>n.id);
  if(gone.Count==0)return;
  Func<int,int> skip=id=>{for(int i=0;i<=gone.Count;i++){if(!gone.ContainsKey(id))return id;id=gone[id].next;}return 0;};
  b.graph.RemoveAll(n=>gone.ContainsKey(n.id));
  foreach(var n in b.graph){n.next=skip(n.next);n.other=skip(n.other);}
  nodesChosen.Clear();nodeId=0;pending=null;Commit();
 }
 void DuplicateNodes(){
  var b=Current;if(b==null||b.graph==null)return;
  var src=b.graph.Where(n=>nodesChosen.Contains(n.id)&&!Terminal(n)).ToList();
  if(src.Count==0||b.graph.Count+src.Count>64)return;
  var next=b.graph.Max(n=>n.id)+1;var ids=src.ToDictionary(n=>n.id,n=>next++);
  nodesChosen.Clear();foreach(var n in src){
   var clone=Project.Json().Deserialize<Node>(Project.Json().Serialize(n));
   clone.id=ids[n.id];clone.x=LimitNode(n.x+32);clone.y=LimitNode(n.y+148);
   if(ids.ContainsKey(n.next))clone.next=ids[n.next];if(ids.ContainsKey(n.other))clone.other=ids[n.other];
   b.graph.Add(clone);nodesChosen.Add(nodeId=clone.id);
  }
  pending=null;Commit();status.Text="Cópia criada. Ligue uma saída aos novos nós.";
 }
 bool FlowKey(KeyEventArgs e){
  if(Current==null||Current.graph==null)return false;
  bool ctrl=Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
  if(e.Key==Key.Escape){CancelFlow();pending=null;Redraw();}
  else if(e.Key==Key.F&&!ctrl)FitNodes(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));
  else if(e.Key==Key.Tab)FocusMode();
  else if(e.Key==Key.Delete)DeleteNodes();
  else if(ctrl&&e.Key==Key.D)DuplicateNodes();
  else if(ctrl&&e.Key==Key.A){foreach(var n in Current.graph)nodesChosen.Add(n.id);MarkNodes();}
  else if(ctrl&&e.Key==Key.D0)FitNodes();
  else if(ctrl&&e.Key==Key.D1)SetZoom(1/graphZoom);
  else return false;
  return true;
 }
 void GraphTools(){
  tools.Children.Add(ActionKey("minus","",()=>SetZoom(1/1.2),"Afastar"));
  flowScale=UI.T("100%",12);flowScale.Width=42;flowScale.TextAlignment=TextAlignment.Center;tools.Children.Add(flowScale);
  tools.Children.Add(ActionKey("plus","",()=>SetZoom(1.2),"Aproximar"));
  tools.Children.Add(ActionKey("focus","",()=>FitNodes(),"Enquadrar tudo · F"));
  tools.Children.Add(Rule(true));
  tools.Children.Add(ActionKey("grid","",()=>{snapNodes=!snapNodes;Redraw();},"Encaixar na grade",snapNodes));
  tools.Children.Add(ActionKey("panel","Mapa",()=>{showMap=!showMap;Redraw();},"Minimapa",showMap));
  tools.Children.Add(ActionKey("copy","",DuplicateNodes,"Duplicar seleção · Ctrl+D"));
  tools.Children.Add(ActionKey("trash","",DeleteNodes,"Excluir nós · Del"));
  tools.Children.Add(Rule(true));
  tools.Children.Add(ActionKey("check","Validar",()=>{new Engine(P).Check();Log("Fluxos válidos.");status.Text="Fluxos válidos";}));
  status.Text="   Arraste o fundo para navegar     ·     Shift + arraste seleciona     ·     Clique direito insere     ·     F enquadra";
 }
 void MarkNodes(){
  foreach(var p in blocks)p.Value.BorderBrush=UI.C(nodesChosen.Contains(p.Key)?Amber:"#43464D");
  TransformFlow();
 }
 void CancelFlow(){
  if(drag=="node"&&Current!=null&&Current.graph!=null)foreach(var n in Current.graph)if(origins.ContainsKey(n.id)){n.x=origins[n.id].X;n.y=origins[n.id].Y;}
  drag="";flow.ReleaseMouseCapture();boxSelect.Visibility=Visibility.Collapsed;
 }
 void BindFlow(){
  graphBound=true;
  flow.Children.Add(flowBoard);flow.Children.Add(boxSelect);flow.Children.Add(map);
  boxSelect.Visibility=Visibility.Collapsed;
  flow.SizeChanged+=(s,e)=>{if(page==1){if(frameGraph)FitNodes();else TransformFlow();}};
  map.MouseLeftButtonDown+=(s,e)=>{var m=e.GetPosition(map);gx=flow.ActualWidth/2-(m.X-mx)*graphZoom/miniScale;gy=flow.ActualHeight/2-(m.Y-my)*graphZoom/miniScale;TransformFlow();e.Handled=true;};
  flow.MouseWheel+=(s,e)=>{if(drag=="")SetZoom(e.Delta>0?1.15:1/1.15,e.GetPosition(flow));e.Handled=true;};
  flow.Drop+=(s,e)=>{if(e.Data.GetDataPresent("synapse.op")){var a=GraphAt(e.GetPosition(flow));AddNode((string)e.Data.GetData("synapse.op"),new Point(a.X-100,a.Y-58));}};
  flow.PreviewMouseDown+=(s,e)=>{
   var a=e.GetPosition(flow);
   if(e.ChangedButton==MouseButton.Right){if(pending!=null){pending=null;DrawWires();}else OpPicker(GraphAt(a));e.Handled=true;return;}
   if(e.ChangedButton==MouseButton.Middle||Keyboard.IsKeyDown(Key.Space)){StartFlow(a,"pan");e.Handled=true;}
  };
  flow.MouseLeftButtonDown+=(s,e)=>{
   if(pending!=null){pending=null;DrawWires();return;}
   StartFlow(e.GetPosition(flow),Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)?"box":"pan");
  };
  flow.MouseMove+=(s,e)=>{
   var m=e.GetPosition(flow);var d=m-firstMouse;wireTip=GraphAt(m);
   if(drag=="pan"){gx=baseCamera.X+d.X;gy=baseCamera.Y+d.Y;TransformFlow();}
   if(drag=="box"){
    var r=new Rect(firstMouse,m);boxSelect.Visibility=Visibility.Visible;
    Canvas.SetLeft(boxSelect,r.X);Canvas.SetTop(boxSelect,r.Y);boxSelect.Width=r.Width;boxSelect.Height=r.Height;
   }
   if(drag=="node"&&d.Length>1){
    double dx=d.X/graphZoom,dy=d.Y/graphZoom;
    if(snapNodes&&!Keyboard.Modifiers.HasFlag(ModifierKeys.Alt)){dx=Snap(dx);dy=Snap(dy);}
    foreach(var n in Current.graph.Where(t=>origins.ContainsKey(t.id))){
     n.x=LimitNode(origins[n.id].X+dx);n.y=LimitNode(origins[n.id].Y+dy);
     Canvas.SetLeft(blocks[n.id],n.x);Canvas.SetTop(blocks[n.id],n.y);
    }
    TransformFlow();
   }
   if(pending!=null||drag=="node")DrawWires();
  };
  flow.MouseUp+=(s,e)=>{
   if(drag=="")return;
   var mode=drag;drag="";flow.ReleaseMouseCapture();boxSelect.Visibility=Visibility.Collapsed;
   if(mode=="box"){
    var area=new Rect(GraphAt(firstMouse),GraphAt(e.GetPosition(flow)));nodesChosen.Clear();
    foreach(var n in Current.graph)if(area.IntersectsWith(new Rect(n.x,n.y,200,116)))nodesChosen.Add(n.id);
    nodeId=nodesChosen.LastOrDefault();Redraw();
   }else if(mode=="node")Commit();
   else if((firstMouse-e.GetPosition(flow)).Length<3){nodesChosen.Clear();nodeId=0;Redraw();}
  };
  flow.LostMouseCapture+=(s,e)=>{if(drag!=""){CancelFlow();RenderGraph();}};
 }
 void StartFlow(Point pt,string kind){
  flow.Focus();firstMouse=pt;baseCamera=new Point(gx,gy);drag=kind;flow.CaptureMouse();
 }
 void OpPicker(Point pt){
  var popup=new Popup{Placement=PlacementMode.MousePoint,StaysOpen=false,AllowsTransparency=true};
  var list=new StackPanel{Width=218};list.Children.Add(Small("INSERIR AQUI",Amber));var filter=UI.Input("");list.Children.Add(filter);
  var entries=new StackPanel();var scroll=UI.Scroll(entries);scroll.MaxHeight=252;list.Children.Add(scroll);
  Action refresh=()=>{entries.Children.Clear();foreach(var op in Engine.Ops.Where(o=>o.Value.IndexOf(filter.Text,StringComparison.OrdinalIgnoreCase)>=0)){
   var btn=ActionKey("plus",op.Value,()=>{popup.IsOpen=false;AddNode(op.Key,pt);});btn.HorizontalContentAlignment=HorizontalAlignment.Left;entries.Children.Add(btn);
  }};
  filter.TextChanged+=(s,e)=>refresh();refresh();popup.Child=UI.Frame(list,Slate,6);popup.IsOpen=true;filter.Focus();
 }
 void DrawWires(){
  wires.Children.Clear();var b=Current;if(b==null||b.graph==null)return;
  foreach(var n in b.graph)foreach(var alt in new[]{false,true}){
   if(alt&&n.key!="if")continue;
   var dest=b.graph.Find(t=>t.id==(alt?n.other:n.next));
   bool ghost=n==pending&&alt==alternate;
   if(!ghost&&dest==null)continue;
   var a=new Point(n.x+189,n.y+(alt?89:61));
   var z=ghost?wireTip:new Point(dest.x+11,dest.y+61);
   double dx=Math.Max(40,Math.Abs(z.X-a.X)*.5);
   var f=new PathFigure{StartPoint=a};f.Segments.Add(new BezierSegment(new Point(a.X+dx,a.Y),new Point(z.X-dx,z.Y),z,true));
   var path=new Path{Data=new PathGeometry(new[]{f}),Stroke=UI.C(alt?"#FF8796":Amber),StrokeThickness=3,Cursor=Cursors.Hand,IsHitTestVisible=!ghost,ToolTip="Clique para desconectar"};
   if(ghost)path.StrokeDashArray=new DoubleCollection{4,3};
   path.MouseLeftButtonDown+=(s,e)=>{e.Handled=true;if(alt)n.other=0;else n.next=0;pending=null;Commit();};wires.Children.Add(path);
  }
 }
 void Port(Canvas body,Node n,bool input,bool alt){
  string ink=input?"#DAE2EF":alt?"#FF8796":Amber;
  var pin=new Border{Width=21,Height=22,Cursor=Cursors.Hand,Background=Brushes.Transparent,ToolTip=input?"Entrada":alt?"Senão":"Continuar"};
  var pad=new Ellipse{Width=11,Height=11,Fill=UI.C(Night),Stroke=UI.C(ink),StrokeThickness=2};pin.Child=pad;
  pin.MouseEnter+=(s,e)=>pad.Fill=UI.C(ink);pin.MouseLeave+=(s,e)=>pad.Fill=UI.C(Night);
  pin.MouseLeftButtonDown+=(s,e)=>{
   e.Handled=true;flow.Focus();
   if(!input){pending=n;alternate=alt;wireTip=GraphAt(e.GetPosition(flow));DrawWires();status.Text="   Clique na entrada de outro nó para conectar    ·    Esc cancela";return;}
   if(pending==null||pending==n||!Current.graph.Contains(pending))return;
   if(alternate)pending.other=n.id;else pending.next=n.id;
   pending=null;Commit();
  };UI.At(body,pin,input?0:178,alt?77:49);
 }
 public void RenderGraph(){
  var b=Current;if(b==null||b.graph==null)return;
  if(!graphBound)BindFlow();
  if(eventOwner!=b){
   bool switched=frameGraph||eventOwner==null||eventOwner.id!=b.id;
   eventOwner=b;pending=null;nodesChosen.Clear();if(switched)frameGraph=true;
   if(b.graph.Any(x=>x.id==nodeId))nodesChosen.Add(nodeId);
  }
  nodesChosen.RemoveWhere(id=>b.graph.All(n=>n.id!=id));
  blocks.Clear();flowBoard.Children.Clear();flowBoard.Children.Add(wires);
  foreach(var n in b.graph){
   var body=new Canvas{Width=198,Height=114,Background=Brushes.Transparent};
   var border=new Border{Width=200,Height=116,CornerRadius=new CornerRadius(9),BorderThickness=new Thickness(1.5),Background=UI.C("#222429"),Child=body,Tag=n.id};
   blocks[n.id]=border;UI.At(flowBoard,border,n.x,n.y);
   var ink=n.key=="from"?UI.Mint:n.key=="to"?"#8EB7FF":Engine.Effect(n.key)?"#CEAAFF":Amber;
   string name=n.key=="from"?"Entrada":n.key=="to"?"Saída":Engine.Ops.ContainsKey(n.key)?Engine.Ops[n.key]:n.key;
   var header=new DockPanel();var code=UI.T("#"+n.id,10,Fade);DockPanel.SetDock(code,Dock.Right);header.Children.Add(code);
   header.Children.Add(Glyph(Terminal(n)?"ui":Engine.Effect(n.key)?"layers":"rune",ink,15));header.Children.Add(UI.T(name,12,ink,true));
   UI.At(body,new Border{Width=196,Height=34,Background=UI.C("#2D3036"),Child=header,Padding=new Thickness(9,0,3,0),CornerRadius=new CornerRadius(7,7,0,0)},0,0);
   string value=Terminal(n)?(P.Find(n.key=="from"?b.from:b.to)??new Item()).label:n.@ref>0?"Campo #"+n.@ref:n.arg;
   string desc=n.key=="from"?"Origem":n.key=="to"?"Destino":n.key=="if"?"Sim":Engine.Effect(n.key)?"Camada #"+n.target:"Operação";
   var caption=UI.T(string.IsNullOrEmpty(value)?desc:value,13,UI.Ink,true);caption.Width=134;UI.At(body,caption,21,46);
   var note=UI.T(n.key=="if"?"Senão  →":string.IsNullOrEmpty(n.memo)?(string.IsNullOrEmpty(value)?"":desc):n.memo,11,n.key=="if"?"#FF8796":Fade);note.Width=140;if(n.key=="if")note.TextAlignment=TextAlignment.Right;UI.At(body,note,21,77);
   if(n.key!="from")Port(body,n,true,false);if(n.key!="to")Port(body,n,false,false);if(n.key=="if")Port(body,n,false,true);
   body.Cursor=Cursors.SizeAll;
   body.MouseLeftButtonDown+=(s,e)=>{
    e.Handled=true;pending=null;DrawWires();
    if(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)&&nodesChosen.Contains(n.id)){nodesChosen.Remove(n.id);nodeId=nodesChosen.LastOrDefault();Redraw();return;}
    if(!Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)&&!nodesChosen.Contains(n.id))nodesChosen.Clear();
    nodesChosen.Add(nodeId=n.id);origins.Clear();
    foreach(var q in b.graph.Where(t=>nodesChosen.Contains(t.id)))origins[q.id]=new Point(q.x,q.y);
    MarkNodes();StartFlow(e.GetPosition(flow),"node");
   };
  }
  DrawWires();if(frameGraph)FitNodes();MarkNodes();
 }
}
}
