using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Input;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using Microsoft.Win32;
namespace Synapse {
public partial class Studio {
 List<Item> copied=new List<Item>();
 bool componentsTab;
 IEnumerable<Item> Family(Item item){
  return P.items.Where(i=>!i.locked&&!i.hidden&&(i==item||(!string.IsNullOrEmpty(item.group)&&i.group==item.group)));
 }
 void Pick(int id,bool more=false,bool draw=true){
  if(!more)selection.Clear();
  var c=P.Find(id);
  if(c!=null){
   bool off=more&&selection.Contains(id);
   foreach(var x in Family(c)){if(off)selection.Remove(x.id);else selection.Add(x.id);}
   selected=off?selection.LastOrDefault():id;
  }else selected=0;
  if(draw)Redraw();
 }
 void Group(bool enabled){
  if(!IsDesign||Chosen.Count<(enabled?2:1))return;
  var token=enabled?Guid.NewGuid().ToString("N"):"";foreach(var i in Chosen)i.group=token;Commit();
 }
 WeakReference copySource;
 void CopySelection(){if(!IsDesign)return;copySource=new WeakReference(P);copied=Project.Json().Deserialize<List<Item>>(Project.Json().Serialize(Chosen));}
 void Paste(){
  if(!IsDesign||copied.Count==0)return;
  if(P.items.Count+copied.Count>500)throw new Exception("Limite de 500 camadas.");
  var clone=Project.Json().Deserialize<List<Item>>(Project.Json().Serialize(copied));
  var next=P.items.Select(i=>i.id).DefaultIfEmpty().Max()+1;
  var ids=clone.ToDictionary(i=>i.id,i=>next++);var groups=clone.Select(i=>i.group).Where(x=>x!="").Distinct().ToDictionary(g=>g,g=>Guid.NewGuid().ToString("N"));
  bool same=copySource!=null&&object.ReferenceEquals(P,copySource.Target);
  selection.Clear();
  foreach(var c in clone){
   c.id=ids[c.id];if(c.group!="")c.group=groups[c.group];
   c.from=ids.ContainsKey(c.from)?ids[c.from]:same?c.from:0;
   c.to=ids.ContainsKey(c.to)?ids[c.to]:same?c.to:0;
   if(c.graph!=null)foreach(var n in c.graph)n.target=ids.ContainsKey(n.target)?ids[n.target]:same?n.target:0;
   if(c.graph!=null)foreach(var n in c.graph)if(n.@ref.HasValue)n.@ref=ids.ContainsKey(n.@ref.Value)?ids[n.@ref.Value]:same?n.@ref.Value:0;
   foreach(var a in new[]{c.layout,c.mobile,c.tablet}.Where(a=>a!=null)){a.x+=16;a.y+=16;}
   P.items.Add(c);selected=c.id;selection.Add(c.id);
  }
  if(P.tabletHeight>0)P.Adapt(1);if(P.mobileHeight>0)P.Adapt(2);Commit();
 }
 void Duplicate(){CopySelection();Paste();}
 // Rune's molde workflow, serialized as a subset of a native Synapse project.
 Project MakePart(){
  if(Chosen.Count==0)throw new Exception("Selecione as camadas que formarão o molde.");
  var part=new Project{items=Chosen,width=P.width,height=P.height,tabletHeight=P.tabletHeight,mobileHeight=P.mobileHeight};
  if(part.items.Any(c=>c.graph!=null&&c.graph.Any(n=>n.key=="call")))throw new Exception("Moldes precisam de nós internos, sem funções externas.");
  try{new Engine(part).Check();}catch(Exception ex){throw new Exception("Inclua as entradas, destinos e saídas do molde. "+ex.Message);}
  return Project.Parse(part.Save());
 }
 void SavePart(){
  var part=MakePart();
  var d=new SaveFileDialog{Filter="Molde Synapse|*.synpart",FileName="Componente.synpart"};
  if(d.ShowDialog()!=true)return;
  File.WriteAllText(d.FileName,part.Save());Log("Molde salvo · "+part.items.Count+" camadas");
 }
 void LoadPart(){
  var path=FilePick("Molde Synapse|*.synpart");if(path==null)return;
  if(new FileInfo(path).Length>32000000)throw new Exception("Molde acima do limite.");
  InsertPart(Project.Parse(File.ReadAllText(path)));
 }
 void InsertPart(Project part){
  new Engine(part).Check();
  if(part.items.Any(c=>c.graph!=null&&c.graph.Any(n=>n.key=="call")))throw new Exception("Funções externas não são aceitas em moldes.");
  foreach(var c in part.items)if(c.kind=="image"&&c.data!=null)UI.ImageFrom(c.data);
  if(part.Save().Length+P.Save().Length>15990000)throw new Exception("O projeto excederia o limite de tamanho.");
  for(int variant=0;variant<3;variant++){
   if(variant!=0&&P.H(variant)==0)continue;
   part.Adapt(variant);
   var r=Rect.Empty;
   foreach(var c in part.items){var a=c.Pos(variant);r.Union(new Rect(a.x,a.y,a.w,a.h));}
   foreach(var c in part.items){var a=c.Pos(variant);a.x+=Math.Max(0,(P.W(variant)-r.Width)/2)-r.X-16;a.y+=Math.Max(0,(P.H(variant)-r.Height)/2)-r.Y-16;}
  }
  var old=copied;var source=copySource;
  try{copied=part.items;copySource=null;Paste();Fit();}finally{copied=old;copySource=source;}
 }
 public static Project ControlPad(){
  var q=new Project{name="Pulso · Controles",width=800,height=550,background="#141822"};
  var card=q.Add("panel","Mesa",56,40,688,470);card.bg="#202736";card.radius=21;
  Label(q,"Marca","P U L S O      /      0 1",87,65,280,28,14,"#6AE4C6",true);
  Label(q,"Título","Luz ambiente",86,105,460,63,38,"#F8FCFF",true);
  var dot=q.Add("ellipse","Lâmpada",590,85,86,86);dot.bg="#75F8D1";dot.opacity=.64;dot.shadow="deep";
  q.Add("line","Divisor",91,194,609,2).bg="#415063";
  var f=q.Add("slider","Intensidade",88,219,371,81);f.value=64;
  var amount=q.Add("progress","Brilho",488,216,191,68);amount.value=64;amount.color="#7BF6D6";
  var b=q.Add("button","Aplicar brilho",91,321,298,53);b.bg="#7BF6D6";b.@event="input";b.from=f.id;b.to=amount.id;
  b.graph[1].key="alpha";b.graph[1].target=dot.id;
  var tick=q.Add("check","Mostrar luz",423,323,230,47);tick.value=1;
  var toggle=q.Add("button","Atualizar estado",91,400,298,53);toggle.bg="#BEC9F9";toggle.from=tick.id;toggle.@event="input";
  var state=q.Add("out","Estado da luz",420,400,256,53);state.bg="#161F2C";state.color="#D0DEFA";toggle.to=state.id;
  toggle.graph[1].key="show";toggle.graph[1].target=dot.id;toggle.graph[1].next=4;
  toggle.graph.Add(new Node(4,"if",5,525,70){arg="1",other=6});
  toggle.graph.Add(new Node(5,"join",3,770,6){arg="   /   Ligada"});
  toggle.graph.Add(new Node(6,"join",3,770,187){arg="   /   Desligada"});
  toggle.graph[2].x=1024;
  return q;
 }
 void Remove(){
  if(!IsDesign)return;var ids=new HashSet<int>(Chosen.Select(c=>c.id));P.items.RemoveAll(c=>ids.Contains(c.id));
  foreach(var c in P.items){if(ids.Contains(c.from))c.from=0;if(ids.Contains(c.to))c.to=0;if(c.graph!=null)foreach(var n in c.graph){if(ids.Contains(n.@ref??0))n.@ref=0;if(ids.Contains(n.target))n.target=0;}}
  selection.Clear();selected=0;Commit();
 }
 void Reorder(bool raise){
  var all=Chosen;if(raise)all.Reverse();
  foreach(var c in all){int pos=P.items.IndexOf(c)+(raise?1:-1);if(pos>=0&&pos<P.items.Count&&!all.Contains(P.items[pos])){P.items.Remove(c);P.items.Insert(pos,c);}}
  Commit();
 }
 void AlignTo(string op){
  var target=Union();var all=Chosen;if(all.Count==0)return;
  if(all.Count==1)target=new Rect(0,0,P.W(variant),P.H(variant));
  foreach(var c in all){
   var a=BoxOf(c);
   if(op=="l")a.x=target.Left;if(op=="r")a.x=target.Right-a.w;if(op=="cx")a.x=target.X+(target.Width-a.w)/2;
   if(op=="t")a.y=target.Top;if(op=="b")a.y=target.Bottom-a.h;if(op=="cy")a.y=target.Y+(target.Height-a.h)/2;
  }
  Commit();
 }
 void Distribute(bool horizontal){
  if(Chosen.Count<3)return;var rect=Union();
  var items=Chosen.Select(BoxOf).OrderBy(a=>horizontal?a.x:a.y).ToList();
  double start=horizontal?rect.Left:rect.Top,space=((horizontal?rect.Width:rect.Height)-items.Sum(a=>horizontal?a.w:a.h))/(items.Count-1);
  foreach(var a in items){if(horizontal)a.x=start;else a.y=start;start+=space+(horizontal?a.w:a.h);}Commit();
 }
 bool CanvasKey(KeyEventArgs e){
  var k=e.Key;
  bool shift=Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
  if(k==Key.Escape){Cancel();return true;}
  if(Keyboard.Modifiers.HasFlag(ModifierKeys.Control)){
   if(k==Key.A){selection=new HashSet<int>(P.items.Where(c=>!c.locked&&!c.hidden).Select(c=>c.id));selected=selection.LastOrDefault();Redraw();}
   else if(k==Key.C)CopySelection();else if(k==Key.V)Paste();else if(k==Key.D)Duplicate();else if(k==Key.G)Group(!shift);
   else if(k==Key.D0)Fit();else if(k==Key.D1)CameraZoom(1/zoom);else return false;return true;
  }
  if(k==Key.Delete)Remove();else if(k==Key.Tab)FocusMode();else if(k==Key.F)Fit();
  else if(k==Key.V||k==Key.H||k==Key.T||k==Key.R||k==Key.O){mode=k==Key.V?"cursor":k==Key.H?"hand":k==Key.R?"rect":k==Key.O?"ellipse":"text";Redraw();}
  else if(k==Key.Left||k==Key.Up||k==Key.Right||k==Key.Down){
   int d=shift?10:1;foreach(var c in Chosen){var a=BoxOf(c);a.x+=k==Key.Left?-d:k==Key.Right?d:0;a.y+=k==Key.Up?-d:k==Key.Down?d:0;}Commit();
  }else return false;
  return true;
 }
 void PopupAtPointer(){
  var box=new Popup{Placement=PlacementMode.MousePoint,AllowsTransparency=true,StaysOpen=false};var list=new StackPanel{Width=170};
  foreach(var key in new[]{"Copiar","Colar","Duplicar","Agrupar","Desagrupar","Excluir","Enquadrar"}){
   var b=ActionKey("",key,()=>{box.IsOpen=false;commands[key]();});b.HorizontalContentAlignment=HorizontalAlignment.Left;list.Children.Add(b);
  }
  box.Child=UI.Frame(list,Slate,6);box.IsOpen=true;
 }
 void EditText(Item c){
  if(c.kind=="image"){ImportImage();return;}
  var w=UI.Shell("Editar conteúdo",470,270);w.Owner=this;w.WindowStartupLocation=WindowStartupLocation.CenterOwner;
  var edit=UI.Input(c.label);edit.AcceptsReturn=true;edit.TextWrapping=TextWrapping.Wrap;edit.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
  var panel=new DockPanel();var save=UI.B("Aplicar",()=>{c.label=edit.Text;w.Close();Commit();},true);
  DockPanel.SetDock(save,Dock.Bottom);panel.Children.Add(save);panel.Children.Add(edit);w.Content=UI.Frame(panel);
  w.Loaded+=(s,e)=>{edit.SelectAll();edit.Focus();};w.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape)w.Close();};w.ShowDialog();
 }
 void CustomBoard(){
  var w=UI.Shell("Nova prancheta",380,340);w.Owner=this;w.WindowStartupLocation=WindowStartupLocation.CenterOwner;
  var name=UI.Input("Meu projeto");var width=UI.Input("1280");var height=UI.Input("800");var body=new StackPanel();
  Head(body,"NOME");body.Children.Add(name);Head(body,"LARGURA   /   ALTURA EM PX");body.Children.Add(width);body.Children.Add(height);
  foreach(var target in new[]{"app","site"}){
   body.Children.Add(UI.B(target=="site"?"Criar site":"Criar aplicativo",()=>{
    int x=int.Parse(width.Text),y=int.Parse(height.Text);if(x<180||x>8192||y<180||y>64000)throw new Exception("Largura 180–8192 e altura 180–64000.");
    w.Close();StartProject(new Project{width=x,height=y,target=target,name=name.Text});
   },target=="app"));
  }w.Content=UI.Frame(body,UI.Panel,15);w.ShowDialog();
 }
 void ImportImage(){
  var path=FilePick("Imagem PNG ou JPEG|*.png;*.jpg;*.jpeg");if(path!=null)LoadImage(path,null);
 }
 void LoadImage(string path,Point? pt){
  if(!new[]{".png",".jpg",".jpeg"}.Contains(Path.GetExtension(path).ToLowerInvariant())||new FileInfo(path).Length>2000000)throw new Exception("Escolha PNG ou JPEG até 2 MB.");
  string data="data:image/"+(Path.GetExtension(path).ToLowerInvariant()==".png"?"png":"jpeg")+";base64,"+Convert.ToBase64String(File.ReadAllBytes(path));
  var img=UI.ImageFrom(data);if(img==null)return;
  if(Chosen.Count==1&&Current!=null&&Current.kind=="image"&&pt==null&&!Current.locked){Current.data=data;Commit();return;}
  double width=Math.Min(460,P.W(variant)*.65);
  Add("image",pt,new Size(width,Math.Min(1200,width*img.Height/img.Width)),data);
 }
 void Add(string kind,Point? at=null,Size? size=null,string data=null){
  if(!Types.ContainsKey(kind)||P.items.Count>=500)return;
  if(kind=="image"&&data==null){ImportImage();return;}
  if(!IsDesign)page=DesignPage;
  var text=kind=="table"?"Produto;Quantidade\nLápis;12":kind=="chart"?"Janeiro;25\nFevereiro;73":kind=="tabs"?"Início;Olá\nSobre;Nosso projeto":Types[kind];
  double w=size.HasValue?size.Value.Width:Math.Min(P.W(variant)-30,kind=="button"?176:kind=="ellipse"?136:254);
  double h=size.HasValue?size.Value.Height:kind=="line"?3:kind=="multiline"?145:kind=="panel"?216:kind=="field"||kind=="slider"||kind=="select"?82:new[]{"rect","ellipse","table","chart","tabs"}.Contains(kind)?136:54;
  var loc=at??World(new Point(stage.ActualWidth/2,stage.ActualHeight/2));
  if(!at.HasValue){loc.X=Math.Max(0,Math.Min(P.W(variant)-w,loc.X-w/2));loc.Y=Math.Max(0,Math.Min(P.H(variant)-h,loc.Y-h/2));}
  var c=P.Add(kind,text,loc.X,loc.Y,Math.Max(w,4),Math.Max(2,h));c.data=data;
  if(kind=="panel"){c.bg=P.target=="site"?"#E2E4E9":"#303440";c.radius=14;c.shadow="soft";}
  if(kind=="line"){c.bg=Amber;c.radius=0;}
  if(kind=="slider"||kind=="progress")c.value=60;
  if(variant!=0){var a=c.layout.Copy();c.Put(variant,a);double k=(double)P.width/P.W(variant);c.layout.x*=k;c.layout.y*=k;c.layout.w*=k;c.layout.h*=k;}
  if(kind=="rect"||kind=="ellipse"){c.bg=Amber;c.radius=kind=="ellipse"?0:10;}
  if(kind=="link")c.href="https://example.com";
  if(P.target=="site"&&kind!="button"&&kind!="out")c.color="#222329";
  if(kind=="button"){
   c.from=P.items.Where(Engine.Input).Select(x=>x.id).LastOrDefault();
   c.to=P.items.Where(Engine.Output).Select(x=>x.id).LastOrDefault();
  }
  if(P.tabletHeight>0)P.Adapt(1);if(P.mobileHeight>0)P.Adapt(2);
  Pick(c.id,false,false);mode="cursor";Commit();
 }
 void InsertForm(){
  if(P.items.Count>496)throw new Exception("Faltam quatro camadas livres.");
  page=DesignPage;var x=Math.Max(12,(P.width-350)/2);var y=Math.Max(12,(P.height-252)/2);
  string group=Guid.NewGuid().ToString("N");
  var card=P.Add("panel","Painel",x,y,350,252);card.bg="#252832";card.radius=16;card.group=group;
  var f=P.Add("field","Entrada",x+22,y+16,306,78);f.group=group;
  var b=P.Add("button","Converter em maiúsculas",x+22,y+105,306,46);b.group=group;
  var o=P.Add("out","Resultado",x+22,y+169,306,58);o.group=group;
  b.from=f.id;b.to=o.id;if(P.tabletHeight>0)P.Adapt(1);if(P.mobileHeight>0)P.Adapt(2);
  Pick(b.id,false,false);Commit();
 }
 void WrapPanelContents(Item panel){
  var r=Area(panel);var children=P.items.Where(x=>x!=panel&&!x.locked&&!x.hidden&&r.Contains(Area(x))).ToList();
  if(children.Count==0){Log("Coloque as camadas inteiras dentro do painel.");return;}
  P.items.Remove(panel);P.items.Insert(children.Min(x=>P.items.IndexOf(x)),panel);
  panel.group=Guid.NewGuid().ToString("N");foreach(var child in children)child.group=panel.group;
  Pick(panel.id,false,false);Commit();
 }
 void Design(){
  selection.RemoveWhere(id=>P.Find(id)==null);
  if(!selection.Contains(selected)&&Current!=null&&!Current.locked&&!Current.hidden)selection.Add(selected);
  if(variant!=0&&P.H(variant)==0){variant=0;autoFit=true;}
  foreach(var key in new[]{"cursor","hand","-","text","title","rect","ellipse","image","-","field","button","out","link","-","focus"}){
   if(key=="-"){rail.Children.Add(Rule());continue;}
   var help=Types.ContainsKey(key)?Types[key]+" · desenhar":key=="focus"?"Enquadrar (F)":key=="hand"?"Mover (H)":"Seleção (V)";
   var b=ActionKey(Symbol(key),"",()=>{
    if(key=="focus")Fit();else if(key=="image")ImportImage();else{mode=key;Redraw();}
   },help,mode==key,false,18);b.Height=29;rail.Children.Add(b);
  }
  for(int j=0;j<3;j++){
   int v=j;tools.Children.Add(ActionKey(new[]{"monitor","tablet","phone"}[j],"",()=>{variant=v;P.Adapt(v);autoFit=true;Commit();},new[]{"Desktop","Tablet","Celular"}[j],variant==j));
  }
  tools.Children.Add(Rule(true));tools.Children.Add(ActionKey("minus","",()=>CameraZoom(.8),"Afastar"));
  zoomText=UI.T("100%",12);zoomText.Width=41;zoomText.TextAlignment=TextAlignment.Center;tools.Children.Add(zoomText);
  tools.Children.Add(ActionKey("plus","",()=>CameraZoom(1.25),"Aproximar"));
  tools.Children.Add(ActionKey("focus","",Fit,"Enquadrar (F)"));tools.Children.Add(Rule(true));
  tools.Children.Add(ActionKey("grid","",commands["Grade"],"Grade de 8 px",gridOn));
  tools.Children.Add(ActionKey("magnet","",commands["Guias"],"Alinhamento inteligente",smart));
  tools.Children.Add(ActionKey("panel","",FocusMode,"Modo foco (Tab)"));
  tools.Children.Add(ActionKey("book","",Help,"Atalhos"));
  if(page==2){
   tools.Children.Add(Rule(true));tools.Children.Add(ActionKey("html","HTML",()=>Export(1),"Exportar página"));
   tools.Children.Add(ActionKey("code","",ShowWebSource,"Ver HTML do site"));
  }
  Layers();Inspector();RenderDesign();
 }
 void Layers(){
  heads.Children.Add(ActionKey("layers","Camadas",()=>{componentsTab=false;Redraw();},"",!componentsTab,false,14));
  heads.Children.Add(ActionKey("plus","Inserir",()=>{componentsTab=true;Redraw();},"",componentsTab,false,14));
  if(componentsTab){left.Children.Add(ActionKey("group","Formulário pronto",InsertForm,"Inclui painel, entrada, botão e saída"));
   foreach(var k in Types){var b=ActionKey(Symbol(k.Key),k.Value,()=>Add(k.Key));b.HorizontalContentAlignment=HorizontalAlignment.Left;left.Children.Add(b);}return;
  }
  var find=UI.Input("");find.ToolTip="Filtrar camadas";var magnifier=Glyph("search",UI.Muted,14);
  var box=new Grid();find.Padding=new Thickness(27,5,6,5);magnifier.HorizontalAlignment=HorizontalAlignment.Left;magnifier.Margin=new Thickness(11,0,0,0);magnifier.IsHitTestVisible=false;box.Children.Add(find);box.Children.Add(magnifier);left.Children.Add(box);
  var art=ActionKey("ui",P.name,()=>Pick(0),"Editar prancheta",selection.Count==0);art.HorizontalContentAlignment=HorizontalAlignment.Left;left.Children.Add(art);
  var list=new StackPanel();left.Children.Add(list);
  Action show=()=>{
   list.Children.Clear();
   foreach(var item in P.items.AsEnumerable().Reverse()){
    string label=string.IsNullOrWhiteSpace(item.layer)?item.label.Split('\n')[0]:item.layer;
    if((label+" "+item.kind).IndexOf(find.Text,StringComparison.OrdinalIgnoreCase)<0)continue;
    var row=new DockPanel{Height=31,Background=UI.C(selection.Contains(item.id)?Tint:UI.Panel)};
    var icons=UI.Row(ActionKey(item.locked?"lock":"unlock","",()=>{item.locked=!item.locked;Pick(0,false,false);Commit();},"Bloquear",item.locked,false,12),ActionKey(item.hidden?"eyeoff":"eye","",()=>{item.hidden=!item.hidden;Pick(0,false,false);Commit();},"Visibilidade",false,false,13));
    foreach(Button k in icons.Children){k.Padding=new Thickness(3);k.Opacity=item.hidden||item.locked?.9:.56;}
    DockPanel.SetDock(icons,Dock.Right);row.Children.Add(icons);
    var icon=Glyph(item.group!=""?"group":Symbol(item.kind),selection.Contains(item.id)?Amber:UI.Muted,14);icon.Margin=new Thickness(9,0,4,0);row.Children.Add(icon);
    var title=UI.T(label,12,item.hidden?Fade:selection.Contains(item.id)?Amber:UI.Ink);
    title.ToolTip=label;row.Children.Add(title);
    Point a=new Point();
    row.MouseLeftButtonDown+=(s,e)=>{a=e.GetPosition(left);if(e.ClickCount==2&&!item.locked&&!item.hidden)EditText(item);};
    row.MouseMove+=(s,e)=>{if(e.LeftButton==MouseButtonState.Pressed&&e.OriginalSource==title&&(e.GetPosition(left)-a).Length>6&&!item.locked)DragDrop.DoDragDrop(row,new DataObject("synapse.layer",item.id),DragDropEffects.Move);};
    row.MouseLeftButtonUp+=(s,e)=>{if(!item.locked&&!item.hidden)Pick(item.id,Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));};
    row.AllowDrop=true;row.Drop+=(s,e)=>{if(!e.Data.GetDataPresent("synapse.layer"))return;var c=P.Find((int)e.Data.GetData("synapse.layer"));if(c==null||c==item)return;int idx=P.items.IndexOf(item);P.items.Remove(c);P.items.Insert(idx,c);Commit();};
    list.Children.Add(row);
   }
  };
  show();find.TextChanged+=(s,e)=>show();
  left.Children.Add(Rule());
  left.Children.Add(UI.Row(ActionKey("up","",()=>Reorder(true),"Subir"),ActionKey("down","",()=>Reorder(false),"Descer"),ActionKey("group","",()=>Group(true),"Agrupar"),ActionKey("copy","",Duplicate,"Duplicar"),ActionKey("trash","",Remove,"Excluir")));
 }
 void Swatch(string title,string hex,Action<string> setter){
  var row=new DockPanel{Margin=new Thickness(0,2,0,2)};var t=UI.T(title,12,UI.Muted);t.Width=70;row.Children.Add(t);
  var b=UI.B("",()=>{using(var d=new System.Windows.Forms.ColorDialog()){
   d.FullOpen=true;d.Color=System.Drawing.ColorTranslator.FromHtml(hex??"#FFFFFF");
   if(d.ShowDialog()==System.Windows.Forms.DialogResult.OK){setter("#"+(d.Color.ToArgb()&0xFFFFFF).ToString("X6"));Commit();}
  }});
  b.Width=32;b.Background=UI.C(hex,UI.Soft);b.ToolTip="Escolher cor";row.Children.Add(b);
  var edit=UI.Input(hex);edit.FontSize=12;edit.LostFocus+=(s,e)=>{
   if(edit.Text==(hex??""))return;
   if(!System.Text.RegularExpressions.Regex.IsMatch(edit.Text,"^#[0-9a-fA-F]{6}$")){edit.Text=hex??"";return;}
   hex=edit.Text;setter(hex);b.Background=UI.C(hex);Commit(false);RenderDesign();
  };
  edit.KeyDown+=(s,e)=>{if(e.Key==Key.Enter)Keyboard.ClearFocus();};
  row.Children.Add(edit);right.Children.Add(row);
 }
 void Inspector(){
  var chosen=Chosen;
  var c=Current;
  if(c==null||chosen.Count==0){
   Head(right,"PRANCHETA");
   Field(right,"Nome do projeto",P.name,s=>P.name=s);
   if(page==2)Field(right,"Descrição da página",P.description,s=>P.description=s,true);
   var sizes=new UniformGrid{Columns=2};right.Children.Add(sizes);
   if(variant==0)Number(sizes,"Largura",P.width,180,8192,v=>{P.width=(int)v;autoFit=true;});
   else sizes.Children.Add(UI.T(P.W(variant)+" px"));
   Number(sizes,"Altura",P.H(variant),180,64000,v=>{P.Height(variant,(int)v);autoFit=true;});
   Swatch("Fundo",P.background,v=>P.background=v);
   Head(right,"LAYOUT");right.Children.Add(UI.T(new[]{"Desktop","Tablet","Celular"}[variant]+"   /   "+P.W(variant)+" px",12));
   if(variant!=0)right.Children.Add(UI.B("Recalcular a partir do desktop",()=>{
    if(MessageBox.Show("Substituir as posições deste layout?","Layout",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
    P.Height(variant,0);foreach(var i in P.items)i.Put(variant,null);P.Adapt(variant);Commit();
   }));
   right.Children.Add(Rule());right.Children.Add(ActionKey("html","Exportar site",()=>Export(1)));
   right.Children.Add(ActionKey("monitor","Exportar aplicativo",()=>Export(0)));
   right.Children.Add(ActionKey("phone","Projeto Android",()=>Export(2)));
   return;
  }
  var head=UI.Row(Glyph(Symbol(c.kind),Amber,16),UI.T(chosen.Count>1?chosen.Count+" camadas":Types.ContainsKey(c.kind)?Types[c.kind]:c.kind,15,UI.Ink,true));
  right.Children.Add(head);right.Children.Add(Rule());
  var align=UI.Row();
  var aligns=new[]{"l","cx","r","t","cy","b"};int j=0;
  foreach(var op in aligns)align.Children.Add(ActionKey(op,"",()=>AlignTo(op),new[]{"Esquerda","Centro horizontal","Direita","Topo","Centro vertical","Base"}[j++]));
  right.Children.Add(align);
  if(chosen.Count>1){
   Head(right,"SELEÇÃO");
   right.Children.Add(UI.B("Agrupar   Ctrl+G",()=>Group(true)));right.Children.Add(UI.B("Desagrupar",()=>Group(false)));
   if(chosen.Count>=3){right.Children.Add(UI.B("Distribuir na horizontal",()=>Distribute(true)));right.Children.Add(UI.B("Distribuir na vertical",()=>Distribute(false)));}
   right.Children.Add(UI.B("Duplicar seleção",Duplicate));
   Swatch("Fundo",c.bg,value=>chosen.ForEach(i=>i.bg=value));Swatch("Texto",c.color,value=>chosen.ForEach(i=>i.color=value));
   return;
  }
  var a=BoxOf(c);
  Head(right,"TRANSFORMAÇÃO");var dims=new UniformGrid{Columns=2};right.Children.Add(dims);
  Number(dims,"X",a.x,-50000,50000,v=>a.x=v);Number(dims,"Y",a.y,-50000,100000,v=>a.y=v);
  Number(dims,"L",a.w,2,32000,v=>a.w=v);Number(dims,"A",a.h,2,64000,v=>a.h=v);
  Number(dims,"Raio",c.radius??6,0,300,v=>c.radius=v);Number(dims,"%",c.opacity*100,0,100,v=>c.opacity=v/100);
  if(c.kind=="button")right.Children.Add(ActionKey("rune","Editar fluxo",()=>{page=1;nodeId=2;Redraw();},"",false,true));
  if(c.kind=="image")right.Children.Add(ActionKey("import","Trocar imagem",ImportImage));
  if(c.kind=="link")Field(right,"Endereço HTTPS",c.href,s=>c.href=s);
  if(c.kind=="panel")right.Children.Add(UI.B("Agrupar conteúdo do painel",()=>WrapPanelContents(c)));
  if(c.kind=="select")Field(right,"Opções · uma por linha",c.options,s=>c.options=s,true);
  if(c.kind=="slider"||c.kind=="progress")Number(right,"Valor inicial",c.value,0,100,v=>c.value=v);
  if(c.kind=="check")right.Children.Add(UI.B(c.value==0?"Iniciar marcado":"Iniciar desmarcado",()=>{c.value=c.value==0?1:0;Commit();}));
  if(!new[]{"rect","ellipse","image","panel","line"}.Contains(c.kind)){
   Head(right,"TIPOGRAFIA");
   Field(right,"Conteúdo",c.label,s=>c.label=s,true);
   var family=new ComboBox{Margin=new Thickness(3),ItemsSource=new[]{"Segoe UI","Segoe UI Light","Segoe UI Black","Georgia","Times New Roman","Arial","Consolas","Verdana"},SelectedItem=c.family??"Segoe UI"};
   family.SelectionChanged+=(s,e)=>{c.family=(string)family.SelectedItem;Commit();};right.Children.Add(family);
   var styles=new UniformGrid{Columns=4};
   Number(styles,"px",c.Font(variant),8,150,v=>{if(variant==0)c.font=v;else if(variant==1)c.tabletFont=v;else c.mobileFont=v;});
   styles.Children.Add(ActionKey("","B",()=>{c.bold=!c.bold;Commit();},"Negrito",c.bold));styles.Children.Add(ActionKey("","I",()=>{c.italic=!c.italic;Commit();},"Itálico",c.italic));right.Children.Add(styles);
   right.Children.Add(UI.Row(ActionKey("l","",()=>{c.align="left";Commit();},"Esquerda",c.align=="left"),ActionKey("cx","",()=>{c.align="center";Commit();},"Centro",c.align=="center"),ActionKey("r","",()=>{c.align="right";Commit();},"Direita",c.align=="right")));
   Swatch("Texto",c.color,v=>c.color=v);
  }
  Head(right,"APARÊNCIA");
  Swatch("Fundo",c.bg,v=>c.bg=v);Swatch("Contorno",c.border,v=>c.border=v);
  right.Children.Add(UI.B("Remover fundo e contorno",()=>{c.bg=null;c.border=null;Commit();}));
  Number(right,"Espessura da borda",c.stroke,0,80,v=>c.stroke=v);
  right.Children.Add(Small("SOMBRA"));
  var shadow=new ComboBox{Margin=new Thickness(3),ItemsSource=new[]{"Nenhuma","Suave","Forte"},SelectedIndex=c.shadow=="deep"?2:c.shadow=="soft"?1:0};
  shadow.SelectionChanged+=(s,e)=>{c.shadow=new[]{"none","soft","deep"}[shadow.SelectedIndex];Commit();};right.Children.Add(shadow);
  Head(right,"ESTADOS INTERATIVOS");
  Swatch("Ponteiro",c.hover,v=>c.hover=v);Swatch("Pressão",c.pressed,v=>c.pressed=v);
  right.Children.Add(UI.B("Limpar estados",()=>{c.hover=c.pressed=null;Commit();}));
  Field(right,"Nome da camada",c.layer,s=>c.layer=s);
  if(c.kind=="button")Field(right,"Atalho · Alt +",c.hotkey,s=>c.hotkey=s);
  if(c.kind=="field")Field(right,"Dica",c.hint,s=>c.hint=s);
 }
}
}
