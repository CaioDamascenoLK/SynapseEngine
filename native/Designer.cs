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
 bool frameGraph=true;
 Node pending;bool alternate;
 void Graph(){
  if(Current==null||Current.kind!="button")selected=P.items.Where(x=>x.kind=="button").Select(x=>x.id).FirstOrDefault();
  heads.Children.Add(Small("EVENTOS E OPERAÇÕES"));Head(left,"EVENTOS");foreach(var c in P.items.Where(x=>x.kind=="button"))left.Children.Add(UI.B(c.label,()=>{selected=c.id;selection.Clear();pending=null;nodeId=2;frameGraph=true;Redraw();},selected==c.id));
  var b=Current;if(b==null){stageHost.Child=UI.B("Voltar ao Design e criar um formulário",InsertForm,true);return;}

  var search=UI.Input("");search.ToolTip="Filtrar operações";left.Children.Add(search);
  var lib=new StackPanel();left.Children.Add(lib);
  Action filter=()=>{
   lib.Children.Clear();
   var categories=new Dictionary<string,string>{{"Interface","settext setcolor show alpha"},{"Lógica","if set get call repeat"},{"Matemática","plus minus times divide cf fc round abs"},{"Texto","join trim upper lower count url"},{"Recursos","read hash bars sonar db"}};
   foreach(var cat in categories){
    var matches=cat.Value.Split(' ').Where(k=>Engine.Ops[k].IndexOf(search.Text,StringComparison.OrdinalIgnoreCase)>=0).ToList();
    if(matches.Count>0)Head(lib,cat.Key.ToUpperInvariant());
    foreach(var key in matches){
  
     var op=ActionKey("plus",Engine.Ops[key],()=>AddNode(key,null));
     Point press=new Point();
     op.PreviewMouseLeftButtonDown+=(s,e)=>press=e.GetPosition(this);
     op.PreviewMouseMove+=(s,e)=>{if(op.IsPressed&&e.LeftButton==MouseButtonState.Pressed&&(e.GetPosition(this)-press).Length>5){
       op.ReleaseMouseCapture();DragDrop.DoDragDrop(op,new DataObject("synapse.op",key),DragDropEffects.Copy);
     }};
     op.HorizontalContentAlignment=HorizontalAlignment.Left;lib.Children.Add(op);
    }
   }
  };
  search.TextChanged+=(s,e)=>filter();filter();
  Head(right,"EVENTO");
  var trigger=new ComboBox{Margin=new Thickness(3),ItemsSource=new[]{"Ao clicar","Ao alterar a entrada"},SelectedIndex=b.@event=="input"?1:0};trigger.SelectionChanged+=(s,e)=>{b.@event=trigger.SelectedIndex==1?"input":"click";Commit();};right.Children.Add(trigger);
  right.Children.Add(Small("ENTRADA   /   DESTINO"));
  SelectField(b,true);SelectField(b,false);
  var n0=b.graph.Find(x=>x.id==nodeId);if(n0!=null&&n0.key!="from"&&n0.key!="to"){
   Head(right,"NÓ "+n0.id+"   /   "+n0.key);
   var choose=new ComboBox{Margin=new Thickness(3),ItemsSource=Engine.Ops.Values,SelectedItem=Engine.Ops.ContainsKey(n0.key)?Engine.Ops[n0.key]:null};
   choose.SelectionChanged+=(s,e)=>{n0.key=Engine.Ops.First(x=>x.Value==(string)choose.SelectedItem).Key;n0.@ref=0;n0.other=0;n0.target=0;Commit();};right.Children.Add(choose);
   if(Engine.Effect(n0.key)){
    var candidates=P.items.Where(t=>Engine.Accepts(n0.key,t)).ToList();
    var dest=new ComboBox{Margin=new Thickness(3)};dest.Items.Add("Escolher camada");
    foreach(var t in candidates)dest.Items.Add(t.id+" · "+(string.IsNullOrEmpty(t.layer)?t.label:t.layer));
    dest.SelectedIndex=candidates.FindIndex(t=>t.id==n0.target)+1;
    dest.SelectionChanged+=(s,e)=>{n0.target=dest.SelectedIndex>0?candidates[dest.SelectedIndex-1].id:0;Commit();};right.Children.Add(dest);
    Field(right,n0.key=="alpha"?"Opacidade de 0 a 100":n0.key=="show"?"Visível 1 · Oculto 0":n0.key=="setcolor"?"Fundo · #RRGGBB":"Texto",n0.arg,s=>n0.arg=s);
    right.Children.Add(Hint("Deixe vazio para usar o valor do fluxo."));
   }else if(new[]{"if","plus","minus","times","divide","join","set","get","call","repeat"}.Contains(n0.key))Field(right,"Valor, sufixo ou nome",n0.arg,s=>n0.arg=s);
   if(new[]{"times","minus","plus","divide","if","join"}.Contains(n0.key)){
    var choice=new ComboBox{Margin=new Thickness(3)};choice.Items.Add("Usar valor acima");var fields=P.items.Where(x=>Engine.Input(x)).ToList();
    foreach(var f in fields)choice.Items.Add(f.label);choice.SelectedIndex=fields.FindIndex(x=>x.id==n0.@ref)+1;
    choice.SelectionChanged+=(s,e)=>{n0.@ref=choice.SelectedIndex>0?fields[choice.SelectedIndex-1].id:0;Commit();};right.Children.Add(choice);
   }
   Field(right,"Comentário",n0.memo,s=>n0.memo=s);
   right.Children.Add(UI.B("Remover nó",()=>{nodesChosen.Clear();nodesChosen.Add(n0.id);DeleteNodes();}));
  }
  right.Children.Add(UI.B("Importar função .synmod",()=>{
   var file=FilePick("Função Synapse|*.synmod");if(file==null)return;
   var f=Project.Json().Deserialize<Fn>(File.ReadAllText(file));
   if(f==null||string.IsNullOrWhiteSpace(f.name)||f.steps==null||f.steps.Count==0||f.steps.Count>16||P.functions.Any(t=>t.name==f.name)||P.functions.Count>=50||f.steps.Any(t=>t==null||!new[]{"trim","upper","lower","count","url","plus","minus","times","divide","join","repeat"}.Contains(t.key)))throw new Exception("Função inválida, repetida ou incompatível.");
   P.functions.Add(f);Commit();
  }));
  foreach(var fn in P.functions)right.Children.Add(UI.B("ƒ  "+fn.name,()=>{if(n0!=null&&n0.key!="from"&&n0.key!="to"){n0.key="call";n0.arg=fn.name;n0.@ref=0;n0.other=0;Commit();}}));
  right.Children.Add(UI.B("Validar projeto",()=>{new Engine(P).Check();Log("Grafo válido.");}));
  GraphTools();RenderGraph();
 }
 void SelectField(Item b,bool input){
  var fields=P.items.Where(x=>input?(Engine.Input(x)||x.kind=="file"):Engine.Output(x)).ToList();
  var box=new ComboBox{Margin=new Thickness(3)};box.Items.Add(input?"Escolher entrada":"Escolher saída");foreach(var f in fields)box.Items.Add(f.id+" · "+f.label);
  box.SelectedIndex=fields.FindIndex(x=>x.id==(input?b.from:b.to))+1;
  box.SelectionChanged+=(s,e)=>{int id=box.SelectedIndex==0?0:fields[box.SelectedIndex-1].id;if(input)b.from=id;else b.to=id;Commit();};right.Children.Add(box);
 }
}
}
