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
 readonly Canvas map=new Canvas{Width=144,Height=80,ClipToBounds=true,Background=UI.C("#131316"),Opacity=.94,Cursor=Cursors.Hand};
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
 bool pinMoved;
 Dictionary<int,Kind> sending=new Dictionary<int,Kind>(),arriving=new Dictionary<int,Kind>();
 // Último valor que passou por cada nó na prévia. Chave: evento:nó.
 sealed class Result{public string Text;public Kind Type;}
 readonly Dictionary<string,Result> results=new Dictionary<string,Result>();
 readonly Dictionary<int,TextBlock> readouts=new Dictionary<int,TextBlock>();
 const double NodeW=208;
 bool HasArg(Node n){var o=Op.Get(n.key);return o!=null&&o.arg!=null;}
 double NodeH(Node n){return 68+(Engine.Branch(n)?24:0)+(HasArg(n)||Terminal(n)?35:0)+(string.IsNullOrEmpty(n.memo)?0:20)+24;}
 void Passed(int owner,int node,string text,Kind type){
  results[owner+":"+node]=new Result{Text=text,Type=type};
  TextBlock t;if(page!=1||Current==null||Current.id!=owner||!readouts.TryGetValue(node,out t))return;
  t.Text=text;t.Foreground=UI.C(Kinds.Ink(type));blocks[node].BorderBrush=UI.C(Kinds.Ink(type));
 }
 static bool Terminal(Node n){return n.key=="from"||n.key=="to";}
 Point GraphAt(Point pt){return new Point((pt.X-gx)/graphZoom,(pt.Y-gy)/graphZoom);}
 double LimitNode(double pos){return Math.Max(-1000000,Math.Min(1000000,pos));}
 void SetZoom(double k,Point? pivot=null){
  var p=pivot??new Point(flow.ActualWidth/2,flow.ActualHeight/2);
  var a=GraphAt(p);graphZoom=Math.Max(.025,Math.Min(3.5,graphZoom*k));
  gx=p.X-a.X*graphZoom;gy=p.Y-a.Y*graphZoom;frameGraph=false;TransformFlow();
 }
 Rect NodeBounds(IEnumerable<Node> nodes){
  var r=Rect.Empty;foreach(var n in nodes)r.Union(new Rect(n.x,n.y,NodeW,NodeH(n)));return r;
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
  foreach(var n in Current.graph)UI.At(map,new Rectangle{Width=Math.Max(2,NodeW*miniScale),Height=Math.Max(1,NodeH(n)*miniScale),RadiusX=2,RadiusY=2,Fill=UI.C(nodesChosen.Contains(n.id)?Amber:"#5C5D68")},mx+n.x*miniScale,my+n.y*miniScale);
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
  n.arg=Op.Get(key).start;
  b.graph.Add(n);pending=null;nodesChosen.Clear();nodesChosen.Add(nodeId=n.id);
  if(!where.HasValue){double sx=n.x*graphZoom+gx;if(sx<0||sx+(NodeW+15)*graphZoom>flow.ActualWidth)gx=flow.ActualWidth/2-(n.x+100)*graphZoom;}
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
  string bad=Problem();
  tools.Children.Add(ActionKey(bad==""?"check":"warn",bad==""?"Fluxo pronto":bad.Length>74?bad.Substring(0,73)+"…":bad,()=>{new Engine(P).Check();Toast("Todos os fluxos estão prontos.");},bad==""?"Conferir todos os eventos do projeto":bad));
  ((TextBlock)((StackPanel)((Button)tools.Children[tools.Children.Count-1]).Content).Children[1]).Foreground=UI.C(bad==""?UI.Mint:UI.Rose);
  status.Text="   Puxe um pino até outro nó para ligar     ·     Solte no vazio para criar o próximo     ·     Clique direito insere     ·     Shift + arraste seleciona     ·     F enquadra";
 }
 // Só o que impede este evento de rodar, em uma frase.
 string Problem(){
  try{var only=new Project{items=P.items.Where(i=>i.kind!="button"||i.id==selected).ToList(),functions=P.functions};new Engine(only).Check();return "";}
  catch(Exception ex){var b=Current;string own=b==null?"":b.label+" · ";return own!=""&&ex.Message.StartsWith(own)?ex.Message.Substring(own.Length):ex.Message;}
 }
 bool Leads(Node a,Node b){
  var seen=new HashSet<int>();var todo=new Stack<Node>();todo.Push(a);
  while(todo.Count>0){var n=todo.Pop();if(n==b)return true;if(!seen.Add(n.id))continue;foreach(var x in Current.graph)if(x.id==n.next||Engine.Branch(n)&&x.id==n.other)todo.Push(x);}
  return false;
 }
 string Refusal(Node target){
  if(target==pending||target.key=="from")return "Ligue em outro nó.";
  if(Leads(target,pending))return "Essa ligação criaria um ciclo.";
  Kind k;sending.TryGetValue(pending.id,out k);var want=Engine.Wants(Current,target,P);
  return Kinds.Fits(k,want)?"":Engine.Mismatch(k,target,want);
 }
 void Connect(Node target){
  if(pending==null||!Current.graph.Contains(pending))return;
  var no=Refusal(target);
  if(no!=""){pending=null;DrawWires();MarkNodes();Toast(no,true);return;}
  if(alternate)pending.other=target.id;else pending.next=target.id;
  pending=null;Commit();
 }
 void MarkNodes(){
  foreach(var p in blocks){
   var n=Current.graph.Find(x=>x.id==p.Key);if(n==null)continue;
   p.Value.BorderBrush=UI.C(nodesChosen.Contains(p.Key)?Amber:"#34343B");
   p.Value.Opacity=pending!=null&&n!=pending&&Refusal(n)!=""?.32:1;
  }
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
   if(e.ChangedButton==MouseButton.Right){if(pending!=null){pending=null;DrawWires();MarkNodes();}else OpPicker(GraphAt(a));e.Handled=true;return;}
   if(e.ChangedButton==MouseButton.Middle||Keyboard.IsKeyDown(Key.Space)){StartFlow(a,"pan");e.Handled=true;}
  };
  flow.MouseLeftButtonDown+=(s,e)=>{
   if(pending!=null){pending=null;DrawWires();MarkNodes();return;}
   StartFlow(e.GetPosition(flow),Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)?"box":"pan");
  };
  flow.MouseMove+=(s,e)=>{
   var m=e.GetPosition(flow);var d=m-firstMouse;wireTip=GraphAt(m);
   if(pending!=null&&e.LeftButton==MouseButtonState.Pressed&&d.Length>6)pinMoved=true;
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
   if(drag==""){if(pending!=null&&pinMoved){pinMoved=false;OpPicker(GraphAt(e.GetPosition(flow)));}return;}
   var mode=drag;drag="";flow.ReleaseMouseCapture();boxSelect.Visibility=Visibility.Collapsed;
   if(mode=="box"){
    var area=new Rect(GraphAt(firstMouse),GraphAt(e.GetPosition(flow)));nodesChosen.Clear();
    foreach(var n in Current.graph)if(area.IntersectsWith(new Rect(n.x,n.y,NodeW,NodeH(n))))nodesChosen.Add(n.id);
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
  var from=pending;bool alt=alternate;Kind kind=Kind.Any;if(from!=null)sending.TryGetValue(from.id,out kind);
  var list=new StackPanel{Width=270};
  var filter=UI.Input("");filter.Margin=new Thickness(1,1,1,5);list.Children.Add(Searchable(filter,from==null?"Inserir operação":"O que fazer com "+(kind==Kind.Any?"o valor":Kinds.Name(kind).ToLowerInvariant())+"?"));
  var entries=new StackPanel();var scroll=UI.Scroll(entries);scroll.MaxHeight=330;list.Children.Add(scroll);
  Action first=null;
  Action refresh=()=>{
   entries.Children.Clear();first=null;
   foreach(var group in Op.Groups){
    var ops=Op.All.Where(o=>o.group==group&&Kinds.Fits(kind,o.from)&&Match(o,filter.Text)).ToList();if(ops.Count==0)continue;
    entries.Children.Add(Small(group.ToUpperInvariant(),GroupInk(group)));
    foreach(var o in ops){
     var key=o.key;Action go=()=>{popup.IsOpen=false;pending=from;alternate=alt;AddNode(key,new Point(pt.X,pt.Y-48));};
     if(first==null)first=go;entries.Children.Add(OpRow(o,go));
    }
   }
   if(entries.Children.Count==0)entries.Children.Add(Hint("Nada combina com esse nome e esse tipo."));
  };
  filter.TextChanged+=(s,e)=>refresh();filter.KeyDown+=(s,e)=>{if(e.Key==Key.Enter&&first!=null){e.Handled=true;try{first();}catch(Exception ex){UI.Fail(ex.Message);}}};
  popup.Closed+=(s,e)=>{if(pending==from&&from!=null){pending=null;DrawWires();MarkNodes();}};
  refresh();popup.Child=Floating(list);popup.IsOpen=true;filter.Focus();
 }
 static double PinY(bool alt){return alt?74:50;}
 void DrawWires(){
  wires.Children.Clear();var b=Current;if(b==null||b.graph==null)return;
  sending=new Engine(P).Types(b,out arriving);
  foreach(var n in b.graph)foreach(var alt in new[]{false,true}){
   if(alt&&!Engine.Branch(n))continue;
   var dest=b.graph.Find(t=>t.id==(alt?n.other:n.next));
   bool ghost=n==pending&&alt==alternate;
   if(!ghost&&dest==null)continue;
   var a=new Point(n.x+NodeW,n.y+PinY(alt));
   var z=ghost?wireTip:new Point(dest.x,dest.y+PinY(false));
   double dx=Math.Max(36,Math.Abs(z.X-a.X)*.5);
   var f=new PathFigure{StartPoint=a};f.Segments.Add(new BezierSegment(new Point(a.X+dx,a.Y),new Point(z.X-dx,z.Y),z,true));
   var shape=new PathGeometry(new[]{f});Kind kind;sending.TryGetValue(n.id,out kind);
   bool wrong=!ghost&&!Kinds.Fits(kind,Engine.Wants(b,dest,P));
   string ink=wrong?"#FF4D63":alt?UI.Rose:Kinds.Ink(kind);
   var path=new Path{Data=shape,Stroke=UI.C(ink),StrokeThickness=2.6,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,Opacity=.92,IsHitTestVisible=false};
   if(ghost||wrong)path.StrokeDashArray=new DoubleCollection{3,2.4};
   wires.Children.Add(path);if(ghost)continue;
   // Faixa invisível mais larga: fica fácil acertar o fio com o mouse.
   var grab=new Path{Data=shape,Stroke=Brushes.Transparent,StrokeThickness=13,Cursor=Cursors.Hand,ToolTip=(wrong?Engine.Mismatch(kind,dest,Engine.Wants(b,dest,P)):Kinds.Name(kind)+(alt?" · Senão":""))+"\nClique para desligar"};
   grab.MouseEnter+=(s,e)=>{path.StrokeThickness=4.2;path.Opacity=1;};grab.MouseLeave+=(s,e)=>{path.StrokeThickness=2.6;path.Opacity=.92;};
   grab.MouseLeftButtonDown+=(s,e)=>{e.Handled=true;if(alt)n.other=0;else n.next=0;pending=null;Commit();};wires.Children.Add(grab);
  }
 }
 void Port(Canvas body,Node n,bool input,bool alt){
  Kind kind;if(input)kind=Engine.Wants(Current,n,P);else sending.TryGetValue(n.id,out kind);
  if(input&&kind==Kind.Any)arriving.TryGetValue(n.id,out kind);
  string ink=alt?UI.Rose:Kinds.Ink(kind);bool live=input?Current.graph.Any(x=>x.next==n.id||Engine.Branch(x)&&x.other==n.id):Current.graph.Any(x=>x.id==(alt?n.other:n.next));
  var pin=new Border{Width=26,Height=24,Cursor=Cursors.Hand,Background=Brushes.Transparent,ToolTip=(input?"Recebe ":"Entrega ")+Kinds.Name(kind).ToLowerInvariant()+(input?"":"\nPuxe até outro nó")};
  var pad=new Ellipse{Width=12,Height=12,Fill=UI.C(live?ink:Night),Stroke=UI.C(ink),StrokeThickness=2.2};pin.Child=pad;
  pin.MouseEnter+=(s,e)=>{pad.Width=pad.Height=15;};pin.MouseLeave+=(s,e)=>{pad.Width=pad.Height=12;};
  pin.MouseLeftButtonDown+=(s,e)=>{
   e.Handled=true;flow.Focus();
   if(!input){pending=n;alternate=alt;pinMoved=false;firstMouse=e.GetPosition(flow);wireTip=GraphAt(firstMouse);DrawWires();MarkNodes();status.Text="   Solte em outro nó para ligar     ·     Solte no vazio para criar o próximo     ·     Esc cancela";return;}
   Connect(n);
  };
  UI.At(body,pin,input?-14.5:NodeW-14.5,PinY(alt)-13.5);
  string words=alt?"Senão":!input&&Engine.Branch(n)?"Sim":Kinds.Name(kind);
  var t=UI.T(words,11,alt?UI.Rose:!input&&Engine.Branch(n)?UI.Mint:"#9C9DA6");t.Margin=new Thickness(0);t.Width=84;t.TextAlignment=input?TextAlignment.Left:TextAlignment.Right;t.IsHitTestVisible=false;UI.At(body,t,input?15:NodeW-102,PinY(alt)-9.5);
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
  blocks.Clear();readouts.Clear();flowBoard.Children.Clear();flowBoard.Children.Add(wires);DrawWires();
  foreach(var n in b.graph){
   double h=NodeH(n);var o=Op.Get(n.key);
   string ink=n.key=="from"?UI.Mint:n.key=="to"?"#7FB0FF":o==null?Fade:GroupInk(o.group);
   var body=new Canvas{Width=NodeW-3,Height=h-3,Background=Brushes.Transparent};
   var border=new Border{Width=NodeW,Height=h,CornerRadius=new CornerRadius(10),BorderThickness=new Thickness(1.5),Background=UI.C("#17171A"),Child=body,Tag=n.id,
    Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=16,ShadowDepth=4,Direction=270,Opacity=.45}};
   blocks[n.id]=border;UI.At(flowBoard,border,n.x,n.y);
   var tint=((SolidColorBrush)UI.C(ink)).Color;
   var header=new DockPanel();var code=UI.T(n.id.ToString(),10,Fade);DockPanel.SetDock(code,Dock.Right);header.Children.Add(code);
   header.Children.Add(IconChip(Terminal(n)?(n.key=="from"?"ui":"out"):o==null?"rune":GroupIcon(o.group),ink,19));var title=UI.T(Engine.Title(n),12.5,UI.Ink,true);title.Margin=new Thickness(8,0,2,0);header.Children.Add(title);
   UI.At(body,new Border{Width=NodeW-3,Height=34,Background=new LinearGradientBrush(Color.FromArgb(62,tint.R,tint.G,tint.B),Color.FromArgb(16,tint.R,tint.G,tint.B),0),Child=header,Padding=new Thickness(8,0,4,0),CornerRadius=new CornerRadius(8,8,0,0)},0,0);
   if(n.key!="from")Port(body,n,true,false);if(n.key!="to")Port(body,n,false,false);if(Engine.Branch(n))Port(body,n,false,true);
   double y=66+(Engine.Branch(n)?24:0);
   if(Terminal(n)){
    var item=P.Find(n.key=="from"?b.from:b.to);var link=UI.T(item==null?"Escolha no painel ao lado":LayerName(item),12.5,item==null?UI.Rose:UI.Ink);link.Margin=new Thickness(9,0,6,0);
    UI.At(body,new Border{Width=NodeW-25,Height=28,CornerRadius=new CornerRadius(6),Background=UI.C(UI.Base),Child=link},11,y);y+=35;
   }else if(o!=null&&o.arg!=null){UI.At(body,NodeArg(n,o),11,y);y+=35;}
   if(!string.IsNullOrEmpty(n.memo)){var memo=UI.T(n.memo,11,Fade);memo.FontStyle=FontStyles.Italic;memo.Width=NodeW-30;memo.Margin=new Thickness(0);UI.At(body,memo,14,y-2);y+=20;}
   Result last;results.TryGetValue(b.id+":"+n.id,out last);
   var read=UI.T(last==null?Engine.Effect(n.key)?Target(n):"":last.Text,11,last==null?n.target>0?Fade:UI.Rose:Kinds.Ink(last.Type),last!=null);read.Width=NodeW-28;read.Margin=new Thickness(0);readouts[n.id]=read;UI.At(body,read,14,h-24);
   body.Cursor=Cursors.SizeAll;
   body.MouseLeftButtonUp+=(s,e)=>{if(pending!=null&&pinMoved&&drag==""){pinMoved=false;e.Handled=true;if(pending!=n)Connect(n);else{pending=null;DrawWires();MarkNodes();}}};
   body.MouseLeftButtonDown+=(s,e)=>{
    e.Handled=true;
    if(pending!=null&&pending!=n){Connect(n);return;}
    pending=null;DrawWires();
    if(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)&&nodesChosen.Contains(n.id)){nodesChosen.Remove(n.id);nodeId=nodesChosen.LastOrDefault();Redraw();return;}
    if(!Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)&&!nodesChosen.Contains(n.id))nodesChosen.Clear();
    nodesChosen.Add(nodeId=n.id);origins.Clear();
    foreach(var q in b.graph.Where(t=>nodesChosen.Contains(t.id)))origins[q.id]=new Point(q.x,q.y);
    MarkNodes();StartFlow(e.GetPosition(flow),"node");
   };
  }
  if(frameGraph)FitNodes();MarkNodes();
 }
 string Target(Node n){var t=P.Find(n.target);return t==null?"Escolha uma camada":"→ "+LayerName(t);}
 // O valor é editado no próprio nó.
 UIElement NodeArg(Node n,Op o){
  if(n.@ref>0){
   var f=P.Find(n.@ref.Value);var t=UI.T("↳ "+(f==null?"campo ausente":f.label),12.5,f==null?UI.Rose:UI.Mint);t.Margin=new Thickness(9,0,6,0);
   return new Border{Width=NodeW-25,Height=28,CornerRadius=new CornerRadius(6),Background=UI.C(UI.Base),Child=t,ToolTip="Vem de um campo da tela"};
  }
  var g=new Grid{Width=NodeW-25,Height=28};var edit=UI.Input(n.arg);edit.Margin=new Thickness(0);edit.Padding=new Thickness(6,4,6,4);edit.FontSize=12.5;edit.Cursor=Cursors.IBeam;edit.ToolTip=o.arg;
  if(n.key=="set"||n.key=="get"||n.key=="call"||n.key=="sql")edit.FontFamily=UI.Code;
  var ghost=UI.T(Engine.Effect(n.key)?o.arg+" · vazio usa o fluxo":n.key=="split"?"vazio separa por linha":n.key=="glue"?"vazio une direto":o.arg,12,Fade);ghost.Margin=new Thickness(9,0,4,0);ghost.IsHitTestVisible=false;ghost.Visibility=string.IsNullOrEmpty(n.arg)?Visibility.Visible:Visibility.Collapsed;
  edit.TextChanged+=(s,e)=>ghost.Visibility=edit.Text==""?Visibility.Visible:Visibility.Collapsed;
  Action keep=()=>{if(edit.Text==(n.arg??""))return;n.arg=edit.Text;Commit(false);Dispatcher.BeginInvoke(new Action(()=>{if(drag==""&&page==1)Redraw();}));};
  edit.LostFocus+=(s,e)=>keep();
  edit.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Enter){e.Handled=true;flow.Focus();}if(e.Key==Key.Escape){e.Handled=true;edit.Text=n.arg;flow.Focus();}};
  g.Children.Add(edit);g.Children.Add(ghost);return g;
 }
}
}
