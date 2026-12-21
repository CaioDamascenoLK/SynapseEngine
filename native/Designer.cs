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
 void Head(Panel p,string name){var t=UI.T(name,11,UI.Muted,true);t.Margin=new Thickness(6,14,4,7);p.Children.Add(t);}
 void Bind(TextBox edit,string val,Action<string> set){
  edit.LostFocus+=(s,e)=>{
   if(edit.Text==(val??""))return;
   try{set(edit.Text);val=edit.Text;Commit(false);if(IsDesign)RenderDesign();if(page==1)RenderGraph();}
   catch(Exception err){Toast(err.Message,true);edit.Text=val;}
  };
  if(!edit.AcceptsReturn)edit.KeyDown+=(s,e)=>{if(e.Key==Key.Enter)Keyboard.ClearFocus();};
 }
 void Field(Panel p,string label,string val,Action<string> set,bool multi=false,string tip=""){
  var edit=UI.Input(val);
  if(multi){
   edit.AcceptsReturn=true;edit.TextWrapping=TextWrapping.Wrap;edit.MinHeight=72;edit.VerticalContentAlignment=VerticalAlignment.Top;
   var t=UI.T(label,12,"#A9AAB3");t.Margin=new Thickness(1,6,0,3);p.Children.Add(t);p.Children.Add(edit);
  }else{edit.Height=31;Pair(p,label,edit,tip);}
  Bind(edit,val,set);
 }
 static Action<string> Within(string label,double min,double max,Action<double> set){return s=>{double a=Engine.Num(s);if(a<min||a>max)throw new Exception(label+" · use de "+min+" a "+max+".");set(a);};}
 void Number(Panel p,string label,double v,double min,double max,Action<double> set){Field(p,label,Engine.F(v),Within(label,min,max,set));}
 // Campo compacto com a letra dentro, para posição e tamanho.
 void Dim(Panel p,string mark,string ink,string name,double v,double min,double max,Action<double> set){
  var edit=UI.Input(Engine.F(v));edit.Height=31;edit.Padding=new Thickness(24,6,4,6);edit.ToolTip=name;
  var g=new Grid();var t=UI.T(mark,11,ink,true);t.IsHitTestVisible=false;t.Margin=new Thickness(12,0,0,0);g.Children.Add(edit);g.Children.Add(t);p.Children.Add(g);Bind(edit,edit.Text,Within(name,min,max,set));
 }
 bool frameGraph=true;
 Node pending;bool alternate;
 void Graph(){
  if(Current==null||Current.kind!="button")selected=P.items.Where(x=>x.kind=="button").Select(x=>x.id).FirstOrDefault();
  heads.Children.Add(Heading("Eventos",ActionKey("plus","",InsertForm,"Criar formulário com um evento novo",false,false,14)));
  foreach(var c in P.items.Where(x=>x.kind=="button")){
   var row=ActionKey("","",()=>{selected=c.id;selection.Clear();pending=null;nodeId=2;frameGraph=true;Redraw();},"",selected==c.id);row.HorizontalContentAlignment=HorizontalAlignment.Stretch;row.Height=40;
   var words=new StackPanel{Margin=new Thickness(9,0,0,0)};var name=UI.T(c.label,12.5,UI.Ink,selected==c.id);name.Margin=new Thickness(0);var when=UI.T(c.@event=="input"?"Ao alterar a entrada":"Ao clicar",11,UI.Muted);when.Margin=new Thickness(0,1,0,0);words.Children.Add(name);words.Children.Add(when);
   var line=new DockPanel();line.Children.Add(Glyph(c.@event=="input"?"bolt":"btn",Amber,16));line.Children.Add(words);row.Content=line;left.Children.Add(row);
  }
  var b=Current;
  if(b==null){
   rightHead.Children.Add(Heading("Fluxo"));Section("Como funciona","rune",Amber).Children.Add(Hint("Cada botão tem um fluxo. O valor sai de um campo, passa pelos nós e chega numa saída."));
   stageHost.Child=new Border{Background=UI.Dots(),Child=Blank("rune","Nenhum evento ainda","As Sinapses moram dentro dos botões. Crie um formulário pronto ou desenhe um botão no Design.",ActionKey("plus","Criar formulário",InsertForm,"",false,true),ActionKey("ui","Ir para o Design",()=>{page=DesignPage;Redraw();}))};
   return;
  }
  left.Children.Add(Rule());
  var search=UI.Input("");search.Margin=new Thickness(2,2,2,4);left.Children.Add(Searchable(search,"Buscar operação"));
  var lib=new StackPanel();left.Children.Add(lib);
  Action filter=()=>{
   lib.Children.Clear();
   foreach(var group in Op.Groups){
    var found=Op.All.Where(o=>o.group==group&&Match(o,search.Text)).ToList();if(found.Count==0)continue;
    var title=UI.Row(Glyph(GroupIcon(group),GroupInk(group),13));var t=Small(group.ToUpperInvariant(),GroupInk(group));t.Margin=new Thickness(7,0,0,0);title.Children.Add(t);title.Margin=new Thickness(8,13,0,5);lib.Children.Add(title);
    foreach(var o in found){
     var op=OpRow(o,()=>AddNode(o.key,null));
     Point press=new Point();
     op.PreviewMouseLeftButtonDown+=(s,e)=>press=e.GetPosition(this);
     op.PreviewMouseMove+=(s,e)=>{if(op.IsPressed&&e.LeftButton==MouseButtonState.Pressed&&(e.GetPosition(this)-press).Length>5){
       op.ReleaseMouseCapture();DragDrop.DoDragDrop(op,new DataObject("synapse.op",o.key),DragDropEffects.Copy);
     }};
     lib.Children.Add(op);
    }
   }
   if(lib.Children.Count==0)lib.Children.Add(Hint("Nenhuma operação com esse nome."));
  };
  search.TextChanged+=(s,e)=>filter();filter();
  rightHead.Children.Add(Heading("Fluxo · "+b.label));
  var n0=b.graph.Find(x=>x.id==nodeId);
  if(n0!=null&&!Terminal(n0))NodeInspector(b,n0);
  var ev=Section("Evento","bolt",Amber);
  Pair(ev,"Quando",Pick(new[]{"Ao clicar","Ao alterar a entrada"},b.@event=="input"?1:0,i=>{b.@event=i==1?"input":"click";Commit();}));
  SelectField(ev,b,true);SelectField(ev,b,false);
  if(Engine.Heavy(b))ev.Children.Add(Hint("Este fluxo roda em segundo plano. A janela continua respondendo e o botão vira Cancelar."));
  var fs=Section("Funções importadas","vars","#C9A6FF");
  foreach(var fn in P.functions)fs.Children.Add(Side("vars",fn.name,()=>{if(n0!=null&&!Terminal(n0)){n0.key="call";n0.arg=fn.name;n0.@ref=0;n0.other=0;Commit();}else Toast("Selecione um nó para usar a função.",true);}));
  fs.Children.Add(Side("import","Importar .synmod",()=>{
   var file=FilePick("Função Synapse|*.synmod");if(file==null)return;
   var f=Project.Json().Deserialize<Fn>(File.ReadAllText(file));
   if(f==null||string.IsNullOrWhiteSpace(f.name)||f.steps==null||f.steps.Count==0||f.steps.Count>16||P.functions.Any(t=>t.name==f.name)||P.functions.Count>=50||f.steps.Any(t=>t==null||!new[]{"trim","upper","lower","count","url","plus","minus","times","divide","join","repeat"}.Contains(t.key)))throw new Exception("Função inválida, repetida ou incompatível.");
   P.functions.Add(f);Commit();
  }));
  GraphTools();RenderGraph();
 }
 static bool Match(Op o,string text){
  var c=System.Globalization.CultureInfo.CurrentCulture.CompareInfo;var how=System.Globalization.CompareOptions.IgnoreCase|System.Globalization.CompareOptions.IgnoreNonSpace;
  return c.IndexOf(o.name,text,how)>=0||c.IndexOf(o.group,text,how)>=0||c.IndexOf(o.help,text,how)>=0;
 }
 static string GroupInk(string g){
  switch(g){case "Interface":return "#B79CFF";case "Lógica":return "#FF8A9B";case "Matemática":return Kinds.Ink(Kind.Number);case "Texto":return Amber;case "Lista":return Kinds.Ink(Kind.List);case "Tabela":case "Banco":return Kinds.Ink(Kind.Table);case "Arquivo":return Kinds.Ink(Kind.File);case "Áudio":return Kinds.Ink(Kind.Audio);default:return "#B9BBC2";}
 }
 static string GroupIcon(string g){
  switch(g){case "Interface":return "layers";case "Lógica":return "rune";case "Matemática":return "sigma";case "Texto":return "text";case "Lista":return "list";case "Tabela":return "grid";case "Banco":return "database";case "Arquivo":return "folder";case "Áudio":return "audio";default:return "bolt";}
 }
 static UIElement Dot(Kind k,int size=8){return new System.Windows.Shapes.Ellipse{Width=size,Height=size,Fill=UI.C(Kinds.Ink(k)),VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(2,0,2,0),ToolTip=Kinds.Name(k)};}
 static Button OpRow(Op o,Action run){
  var b=ActionKey("","",run);b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Height=29;b.Margin=new Thickness(1,0,1,0);
  b.ToolTip=o.help+"\n"+(o.from==o.to?Kinds.Name(o.from):Kinds.Name(o.from)+"  →  "+Kinds.Name(o.to));
  var d=new DockPanel();var ends=UI.Row(Dot(o.from),UI.T("→",9,Fade),Dot(o.to));((TextBlock)ends.Children[1]).Margin=new Thickness(0);DockPanel.SetDock(ends,Dock.Right);d.Children.Add(ends);
  var t=UI.T(o.name,12.5);t.Margin=new Thickness(3,0,0,0);d.Children.Add(t);b.Content=d;return b;
 }
 static UIElement Searchable(TextBox box,string hint){
  box.Padding=new Thickness(28,5,6,5);box.Height=31;var g=new Grid();g.Children.Add(box);
  var i=Glyph("search",UI.Muted,14);i.HorizontalAlignment=HorizontalAlignment.Left;i.Margin=new Thickness(12,0,0,0);i.IsHitTestVisible=false;g.Children.Add(i);
  var t=UI.T(hint,12.5,Fade);t.Margin=new Thickness(33,0,0,0);t.IsHitTestVisible=false;g.Children.Add(t);
  box.TextChanged+=(s,e)=>t.Visibility=box.Text==""?Visibility.Visible:Visibility.Collapsed;return g;
 }
 void NodeInspector(Item b,Node n){
  var o=Op.Get(n.key);
  var box=Section("Nó selecionado",o==null?"rune":GroupIcon(o.group),o==null?Amber:GroupInk(o.group));
  var all=Op.All.OrderBy(x=>Array.IndexOf(Op.Groups,x.group)).ToList();
  Pair(box,"Operação",Pick(all.Select(x=>x.name),all.FindIndex(x=>x.key==n.key),i=>{n.key=all[i].key;n.arg=all[i].start;n.@ref=0;n.other=0;n.target=0;Commit();}));
  if(o!=null)box.Children.Add(Hint(o.help));
  if(Engine.Effect(n.key)){
   var layers=P.items.Where(t=>Engine.Accepts(n.key,t)).ToList();
   Pair(box,"Camada",Pick(new[]{"Escolher camada"}.Concat(layers.Select(LayerName)),layers.FindIndex(t=>t.id==n.target)+1,i=>{n.target=i>0?layers[i-1].id:0;Commit();}));
  }
  if(o!=null&&o.arg!=null){
   if(!(n.@ref>0))Field(box,o.arg,n.arg,s=>n.arg=s,n.key=="sql");
   if(Engine.Effect(n.key))box.Children.Add(Hint("Vazio usa o valor do fluxo."));
   if(new[]{"times","minus","plus","divide","if","join","eq","has","split","glue","item","keep","column"}.Contains(n.key)){
    var fields=P.items.Where(x=>Engine.Input(x)).ToList();
    if(fields.Count>0)Pair(box,"Vem de",Pick(new[]{"Valor fixo"}.Concat(fields.Select(f=>f.label)),fields.FindIndex(x=>x.id==n.@ref)+1,i=>{n.@ref=i>0?fields[i-1].id:0;Commit();}),"Use um campo da tela no lugar do valor fixo");
   }
  }
  Field(box,"Comentário",n.memo,s=>n.memo=s);
  Result last;if(results.TryGetValue(b.id+":"+n.id,out last))Pair(box,"Último valor",new TextBlock{Text=last.Text,TextWrapping=TextWrapping.Wrap,FontSize=12.5,Foreground=UI.C(Kinds.Ink(last.Type)),Margin=new Thickness(6,6,2,6)});
  var kill=ActionKey("trash","Remover nó",()=>{nodesChosen.Clear();nodesChosen.Add(n.id);DeleteNodes();},"Del");kill.HorizontalAlignment=HorizontalAlignment.Left;kill.Margin=new Thickness(0,7,0,0);box.Children.Add(kill);
 }
 static string PlainName(Item t){return (string.IsNullOrWhiteSpace(t.layer)?t.label:t.layer).Split('\n')[0];}
 // O número só aparece quando duas camadas têm o mesmo nome.
 string LayerName(Item t){var s=PlainName(t);return P.items.Any(x=>x!=t&&PlainName(x)==s)?s+"  ·  "+t.id:s;}
 void SelectField(Panel p,Item b,bool input){
  var fields=P.items.Where(x=>input?(Engine.Input(x)||x.kind=="file"):Engine.Output(x)).ToList();
  Pair(p,input?"Entrada":"Saída",Pick(new[]{input?"Escolher entrada":"Escolher saída"}.Concat(fields.Select(LayerName)),fields.FindIndex(x=>x.id==(input?b.from:b.to))+1,i=>{int id=i<=0?0:fields[i-1].id;if(input)b.from=id;else b.to=id;Commit();}));
 }
}
}
