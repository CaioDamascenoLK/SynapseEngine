using System;
using System.IO;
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
   try{set(edit.Text);val=edit.Text;Commit(false);if(page==0||page==2)RenderDesign();if(page==1)RenderGraph();}
   catch(Exception err){Log(err.Message);edit.Text=val;}
  };
  if(!multi)edit.KeyDown+=(s,e)=>{if(e.Key==Key.Enter)Keyboard.ClearFocus();};
 }
 void Number(Panel p,string label,double v,double min,double max,Action<double> set){Field(p,label,Engine.F(v),s=>{double a=Engine.Num(s);if(a<min||a>max)throw new Exception(label+" · intervalo "+min+" a "+max);set(a);});}
 void ColorField(string label,string color,Action<string> set){Field(right,label,color,s=>{if(s!=""&&!System.Text.RegularExpressions.Regex.IsMatch(s,"^#[0-9a-fA-F]{6}$"))throw new Exception("Use #RRGGBB.");set(s==""?null:s);});}
 void Zoom(double factor){
  double z=page==1?graphZoom:zoom,n=Math.Min(1.8,Math.Max(.3,z*factor));
  double x=(viewport.HorizontalOffset+viewport.ViewportWidth/2)*n/z-viewport.ViewportWidth/2;
  double y=(viewport.VerticalOffset+viewport.ViewportHeight/2)*n/z-viewport.ViewportHeight/2;
  if(page==1)graphZoom=n;else zoom=n;Redraw();viewport.ScrollToHorizontalOffset(x);viewport.ScrollToVerticalOffset(y);
 }
 void ZoomTools(){
  tools.Children.Add(UI.B("−",()=>Zoom(1/1.2)));tools.Children.Add(UI.B(Math.Round(100*(page==1?graphZoom:zoom))+"%",()=>Zoom(1/(page==1?graphZoom:zoom))));tools.Children.Add(UI.B("+",()=>Zoom(1.2)));
 }
 void Remove(){
  if(Current==null)return;
  P.items.Remove(Current);
  foreach(var c in P.items){if(c.from==selected)c.from=0;if(c.to==selected)c.to=0;if(c.graph!=null)foreach(var n in c.graph)if(n.@ref==selected)n.@ref=0;}
  selected=0;Commit();
 }
 void Design(){
  Head(left,"COMPONENTES");var library=new UniformGrid{Columns=2};left.Children.Add(library);
  foreach(var pair in Types)library.Children.Add(UI.B("+ "+pair.Value,()=>{
   if(P.items.Count>=500)return;
   string k=pair.Key;string l=k=="table"?"Nome;Qtd.\nProduto;3":k=="chart"?"Janeiro;25\nFevereiro;73":k=="tabs"?"Início;Boas-vindas\nSobre;Meu projeto":pair.Value;
   double y=P.items.Select(x=>x.layout.y+x.layout.h+16).DefaultIfEmpty(40).Max();
   var c=P.Add(k,l,56,Math.Min(64000,y),k=="button"?248:560,k=="field"?80:new[]{"image","chart","table","tabs"}.Contains(k)?168:56);
   if(k=="button"){c.from=P.items.Where(x=>x.kind=="field").Select(x=>x.id).LastOrDefault();c.to=P.items.Where(x=>x.kind=="out").Select(x=>x.id).LastOrDefault();}
   selected=c.id;Commit();viewport.ScrollToBottom();
  }));
  Head(left,"HIERARQUIA");var search=UI.Input("");search.ToolTip="Filtrar componentes";left.Children.Add(search);
  var list=new StackPanel();left.Children.Add(list);
  Action refresh=()=>{list.Children.Clear();foreach(var c in P.items.Where(x=>(x.label+" "+x.kind).IndexOf(search.Text,StringComparison.OrdinalIgnoreCase)>=0)){
   var b=UI.B(c.id+"    "+c.label.Split('\n')[0],()=>{selected=c.id;Redraw();},c.id==selected);b.HorizontalContentAlignment=HorizontalAlignment.Left;list.Children.Add(b);
  }};refresh();search.TextChanged+=(s,e)=>refresh();
  ZoomTools();
  foreach(int width in new[]{800,640,360})tools.Children.Add(UI.B(width==800?"Desktop":width==640?"Tablet":"Celular",()=>{device=width;Redraw();},device==width));
  if(page==2)tools.Children.Add(UI.B("Gerar site",()=>Export(1),true));
  Field(right,"Projeto",P.name,s=>P.name=s);
  ColorField("Fundo da página",P.background,s=>P.background=s??UI.Panel);
  RenderDesign();var item=Current;if(item==null)return;
  Head(right,"#"+item.id+"   /   "+item.kind.ToUpperInvariant());var a=item.layout;
  Field(right,"Texto",item.label,s=>item.label=s,true);
  if(item.kind=="field")Field(right,"Dica",item.hint,s=>item.hint=s);
  if(item.kind=="image")right.Children.Add(UI.B("Importar imagem",()=>{
   var d=new OpenFileDialog{Filter="Imagem|*.png;*.jpg;*.jpeg"};
   if(d.ShowDialog()!=true)return;if(new FileInfo(d.FileName).Length>2000000)throw new Exception("Limite de 2 MB.");
   var data="data:image/"+(Path.GetExtension(d.FileName).ToLowerInvariant()==".png"?"png":"jpeg")+";base64,"+Convert.ToBase64String(File.ReadAllBytes(d.FileName));
   UI.ImageFrom(data);item.data=data;Commit();
  }));
  if(item.kind=="button"){right.Children.Add(UI.B("Editar sinapses  →",()=>{page=1;nodeId=2;Redraw();},true));Field(right,"Atalho · Alt +",item.hotkey,s=>item.hotkey=s);}
  var dim=new UniformGrid{Columns=2};right.Children.Add(dim);
  Number(dim,"X",a.x,0,800-a.w,v=>a.x=v);Number(dim,"Y",a.y,0,64000,v=>a.y=v);
  Number(dim,"Largura",a.w,24,800-a.x,v=>a.w=v);Number(dim,"Altura",a.h,24,4000,v=>a.h=v);
  Number(dim,"Fonte",item.font??(item.kind=="title"?28:16),8,96,v=>item.font=v);Number(dim,"Raio",item.radius??6,0,64,v=>item.radius=v);
  ColorField("Texto",item.color,s=>item.color=s);ColorField("Preenchimento",item.bg,s=>item.bg=s);ColorField("Contorno",item.border,s=>item.border=s);
  right.Children.Add(UI.B("Centralizar",()=>{a.x=(800-a.w)/2;Commit();}));
  right.Children.Add(UI.B("Trazer à frente",()=>{P.items.Remove(item);P.items.Add(item);Commit();}));
  right.Children.Add(UI.B("Excluir",Remove));
 }
 static double Snap(double n){return 8*Math.Round(n/8);}
 void Drag(FrameworkElement target,Canvas parent,Action<double,double> move,Action finish){
  target.Cursor=Cursors.SizeAll;
  target.MouseLeftButtonDown+=(s,e)=>{
   var start=e.GetPosition(parent);target.CaptureMouse();e.Handled=true;
   MouseEventHandler change=(o,m)=>{var d=m.GetPosition(parent)-start;move(d.X,d.Y);};
   MouseButtonEventHandler end=null;end=(o,m)=>{target.MouseMove-=change;target.MouseLeftButtonUp-=end;target.ReleaseMouseCapture();finish();};
   target.MouseMove+=change;target.MouseLeftButtonUp+=end;
  };
 }
 public void RenderDesign(){
  var view=new Viewer(P,true);var art=view.Surface;
  var scale=zoom*device/800;art.LayoutTransform=new ScaleTransform(scale,scale);
  art.HorizontalAlignment=HorizontalAlignment.Center;art.VerticalAlignment=VerticalAlignment.Top;
  foreach(var c in P.items){
   var a=c.layout;double x=a.x,y=a.y;
   var part=view.Parts[c.id];part.IsHitTestVisible=true;part.Child.IsHitTestVisible=false;
   if(c.id==selected){
    part.BorderBrush=UI.C(UI.Gold);part.BorderThickness=new Thickness(2);
    var handle=new Thumb{Width=15,Height=15,Background=UI.C(UI.Gold),Cursor=Cursors.SizeNWSE};
    Panel.SetZIndex(handle,99);UI.At(art,handle,x+a.w-9,y+a.h-9);
    double w=a.w,h=a.h;
    handle.DragDelta+=(s,e)=>{w+=e.HorizontalChange;h+=e.VerticalChange;a.w=part.Width=Math.Max(24,Math.Min(800-x,Snap(w)));a.h=part.Height=Math.Max(24,Math.Min(4000,Snap(h)));Canvas.SetLeft(handle,x+a.w-9);Canvas.SetTop(handle,y+a.h-9);};
    handle.DragCompleted+=(s,e)=>Commit();
   }
   Drag(part,art,(dx,dy)=>{a.x=Math.Max(0,Math.Min(800-a.w,Snap(x+dx)));a.y=Math.Max(0,Math.Min(64000,Snap(y+dy)));Canvas.SetLeft(part,a.x);Canvas.SetTop(part,a.y);},()=>{selected=c.id;Commit();});
  }
  viewport.Content=art;
 }
 Node pending;bool alternate;
 void Graph(){
  if(Current==null||Current.kind!="button")selected=P.items.Where(x=>x.kind=="button").Select(x=>x.id).FirstOrDefault();
  Head(left,"EVENTOS");foreach(var c in P.items.Where(x=>x.kind=="button"))left.Children.Add(UI.B(c.label,()=>{selected=c.id;pending=null;nodeId=2;Redraw();},selected==c.id));
  var b=Current;if(b==null){viewport.Content=UI.T("Crie um botão na Interface.");return;}
  ZoomTools();tools.Children.Add(UI.T("Saída → entrada    ·    Vermelho = senão",12,UI.Muted));
  Head(left,"OPERAÇÕES");
  foreach(var pair in Engine.Ops)left.Children.Add(UI.B("+  "+pair.Value,()=>{
   if(b.graph.Count>=64)return;
   var end=b.graph.First(x=>x.key=="to");var prev=b.graph.FirstOrDefault(x=>x.next==end.id);
   nodeId=b.graph.Max(x=>x.id)+1;var n=new Node(nodeId,pair.Key,end.id,end.x,end.y);
   if(prev!=null)prev.next=nodeId;
   if(n.key=="if")n.other=end.id;end.x=Math.Min(19750,end.x+250);b.graph.Add(n);Commit();viewport.ScrollToRightEnd();
  }));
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
 }
 void SelectField(Item b,bool input){
  var fields=P.items.Where(x=>input?(x.kind=="field"||x.kind=="file"):x.kind=="out").ToList();
  var box=new ComboBox{Margin=new Thickness(3)};box.Items.Add(input?"Escolher entrada":"Escolher saída");foreach(var f in fields)box.Items.Add(f.id+" · "+f.label);
  box.SelectedIndex=fields.FindIndex(x=>x.id==(input?b.from:b.to))+1;
  box.SelectionChanged+=(s,e)=>{int id=box.SelectedIndex==0?0:fields[box.SelectedIndex-1].id;if(input)b.from=id;else b.to=id;Commit();};right.Children.Add(box);
 }
 public void RenderGraph(){
  var b=Current;if(b==null)return;
  var board=new Canvas{Width=Math.Max(900,b.graph.Max(x=>x.x)+400),Height=Math.Max(550,b.graph.Max(x=>x.y)+300),LayoutTransform=new ScaleTransform(graphZoom,graphZoom),Background=UI.Dots()};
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