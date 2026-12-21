using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
namespace Synapse {
public partial class Studio:Window {
 public static readonly string Root=AppDomain.CurrentDomain.BaseDirectory;
 public Project P=Project.Example(0);
 public int selected=4,page=0,nodeId=2,device=800;
 string filename="",saved="",last="";
 public double zoom=1,graphZoom=1;
 Stack<string> undo=new Stack<string>(),redo=new Stack<string>();
 public StackPanel left=new StackPanel(),right=new StackPanel(),nav=new StackPanel{Orientation=Orientation.Horizontal},tools=new StackPanel{Orientation=Orientation.Horizontal};
 public ScrollViewer viewport=UI.Scroll(null,true);
 TextBlock status=UI.T("Pronto",12,UI.Muted),projectName=UI.T("",14,UI.Ink,true);
 public TextBox console=UI.Input("");
 Window preview;
 Dictionary<string,Action> commands=new Dictionary<string,Action>();
 public Item Current{get{return P.Find(selected);}}
 public static readonly Dictionary<string,string> Types=new Dictionary<string,string>{{"title","Título"},{"text","Texto"},{"field","Campo"},{"button","Botão"},{"out","Saída"},{"image","Imagem"},{"table","Tabela"},{"chart","Gráfico"},{"tabs","Abas"},{"file","Arquivo"},{"rect","Retângulo"},{"ellipse","Elipse"},{"link","Link"},{"panel","Painel"},{"multiline","Área de texto"},{"select","Lista"},{"slider","Deslizante"},{"check","Seleção"},{"progress","Progresso"},{"line","Linha"}};
 [STAThread] public static void Main(){
  var app=new Application();UI.Theme();
  app.DispatcherUnhandledException+=(s,e)=>{UI.Fail(e.Exception.Message);e.Handled=true;};
  app.Run(new Studio());
 }
 static void Place(Grid parent,UIElement el,int r,int col,int span=1){
  Grid.SetRow(el,r);Grid.SetColumn(el,col);Grid.SetColumnSpan(el,span);parent.Children.Add(el);
 }
 public Studio(){
  Width=Math.Min(SystemParameters.WorkArea.Width,1500);Height=Math.Min(SystemParameters.WorkArea.Height,950);
  MinWidth=990;MinHeight=640;WindowStartupLocation=WindowStartupLocation.CenterScreen;
  Background=UI.C(UI.Base);Foreground=UI.C(UI.Ink);FontFamily=UI.Font;
  commands.Add("Novo projeto",NewProject);commands.Add("Abrir arquivo",OpenFile);commands.Add("Salvar",()=>Save(false));commands.Add("Salvar como",()=>Save(true));
  commands.Add("Executar prévia",Play);commands.Add("Desfazer",()=>Travel(undo,redo));commands.Add("Refazer",()=>Travel(redo,undo));
  commands.Add("Exportar Windows",()=>Export(0));commands.Add("Exportar site",()=>Export(1));commands.Add("Exportar Android",()=>Export(2));
  commands["Copiar"]=CopySelection;commands["Colar"]=Paste;commands["Duplicar"]=()=>{if(page==1)DuplicateNodes();else if(IsDesign)Duplicate();};commands["Excluir"]=()=>{if(page==1)DeleteNodes();else Remove();};
  commands["Agrupar"]=()=>Group(true);commands["Desagrupar"]=()=>Group(false);commands["Enquadrar"]=()=>{if(page==1)FitNodes();else Fit();};commands["Zoom 100%"]=()=>{if(page==1)SetZoom(1/graphZoom);else CameraZoom(1/zoom);};
  commands["Grade"]=()=>{if(page==1)snapNodes=!snapNodes;else gridOn=!gridOn;Redraw();};commands["Guias"]=()=>{smart=!smart;Redraw();};commands["Ocultar painéis"]=FocusMode;
  commands["Moldes"]=()=>{page=DesignPage;dockMode=3;Redraw();};commands["Biblioteca"]=()=>DockMode(0);commands["Console"]=()=>DockMode(2);commands["Atalhos"]=Help;
  for(int j=0;j<sections.Length;j++){int ix=j;commands[sections[ix]]=()=>{page=ix;Redraw();};}
  BuildChrome();BindStage();
  PreviewKeyDown+=(s,e)=>{
   if(overlay!=null){if(e.Key==Key.Escape){CloseModal();e.Handled=true;}return;}
   if(welcome!=null){
    if(e.Key==Key.Escape&&hasDocument)HideHome();
    if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key==Key.O)OpenFile();
    if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key==Key.N)NewProject();return;
   }
   if(page==1&&!(Keyboard.FocusedElement is TextBox)&&!(Keyboard.FocusedElement is ComboBox)&&FlowKey(e)){e.Handled=true;return;}
   if(!(Keyboard.FocusedElement is TextBox)&&IsDesign&&CanvasKey(e)){e.Handled=true;return;}
     if(e.Key==Key.F5){Keyboard.ClearFocus();Play();e.Handled=true;return;}
   if(Keyboard.Modifiers.HasFlag(ModifierKeys.Control)){
    if(e.Key==Key.W){CloseCurrent();return;}
    if(e.Key==Key.S){Keyboard.ClearFocus();Save(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));}
    else if(e.Key==Key.K)Palette();else if(e.Key==Key.O)OpenFile();else if(e.Key==Key.N)NewProject();
    else if(Keyboard.FocusedElement is TextBox)return;
    else if(e.Key==Key.Z)Travel(undo,redo);else if(e.Key==Key.Y)Travel(redo,undo);else return;e.Handled=true;
   }else if(e.Key==Key.Delete&&page==0&&!(Keyboard.FocusedElement is TextBox))Remove();
  };
  Closing+=(s,e)=>{if(!CloseAll())e.Cancel=true;};Closed+=(s,e)=>{StopAudio();server.Dispose();script.Dispose();CleanSession();};
  Reset(P,"");hasDocument=false;Home();Log("Synapse Studio "+UI.Version+"   ·   Ctrl+K busca comandos   ·   F5 testa o aplicativo");
 }
 void Caption(){
  DocumentTabs();projectName.Text=P.name;projectName.ToolTip=filename==""?"Ainda não salvo":filename;
  bool dirty=saved!=last;saveState.Text=dirty?"●  Alterações não salvas":filename==""?"Novo projeto":"Salvo";saveState.Foreground=UI.C(dirty?Amber:Fade);saveState.Margin=new Thickness(0,0,8,0);
  Title=P.name+(dirty?"  •":"")+" — Synapse Studio "+UI.Version;
 }
 public void Log(string line){
  if(!Dispatcher.CheckAccess()){Dispatcher.BeginInvoke(new Action(()=>Log(line)));return;}
  if(console.Text.Length>60000)console.Clear();
  console.AppendText(DateTime.Now.ToString("HH:mm:ss")+"    "+line.Substring(0,Math.Min(4000,line.Length))+Environment.NewLine);console.ScrollToEnd();
 }
 public void Reset(Project next,string path){
  if(preview!=null)preview.Close();
  if(hasDocument)Stash();
  if(hasDocument||tabs.Count==0){tabs.Add(new Document());tab=tabs.Count-1;}
  undo=new Stack<string>();redo=new Stack<string>();
  P=next;if(P.height==0)P=Project.Parse(P.Save());filename=path;page=DesignPage;selected=0;
  selection.Clear();variant=0;autoFit=true;mode="cursor";frameGraph=true;HideHome();hasDocument=true;pending=null;
  nodeId=2;results.Clear();undo.Clear();redo.Clear();last=saved=P.Save();zoom=graphZoom=1;Redraw();
 }
 public void Commit(bool draw=true){
  var state=P.Save();if(state!=last){undo.Push(last);int cap=Math.Max(2,Math.Min(60,30000000/Math.Max(1,state.Length)));if(undo.Count>cap)undo=new Stack<string>(undo.Take(cap).Reverse());last=state;redo.Clear();}
  Caption();if(draw)Redraw();
 }
 void Travel(Stack<string> a,Stack<string> b){if(a.Count==0)return;var next=Project.Parse(a.Peek());b.Push(last);last=a.Pop();P=next;if(variant>0&&P.H(variant)==0){variant=0;autoFit=true;}Redraw();}
 bool CanLeave(){
  Keyboard.ClearFocus();if(saved==last)return true;
  var r=MessageBox.Show("Salvar alterações em "+P.name+"?","Synapse",MessageBoxButton.YesNoCancel);
  return r==MessageBoxResult.No||r==MessageBoxResult.Yes&&Save(false);
 }
 bool Save(bool other){
  var path=filename;
  if(other||path==""){
   var d=new SaveFileDialog{Filter="Projeto Synapse|*.synapse",FileName="Projeto.synapse"};
   if(d.ShowDialog()!=true)return false;path=d.FileName;
  }
  if(tabs.Where((t,i)=>i!=tab).Any(t=>string.Equals(t.File,path,StringComparison.OrdinalIgnoreCase)))throw new Exception("Arquivo aberto em outra aba.");
  string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";var data=P.Save();Project.Parse(data);File.WriteAllText(tmp,data);
  if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
  saved=last=data;filename=path;Remember(path);Caption();Log("Salvo · "+path);Toast("Projeto salvo.");return true;
 }
 void OpenFile(){
  var d=new OpenFileDialog{Filter="Projeto Synapse|*.synapse"};
  if(d.ShowDialog()==true)LoadPath(d.FileName);
 }
 public void Play(){
  if(preview!=null)preview.Close();
  var v=new Viewer(Project.Parse(P.Save()),false,variant);v.Log=Log;results.Clear();if(page==1)RenderGraph();
  v.Logic.Trace=(b,n,val)=>{var text=val.Preview();Dispatcher.BeginInvoke(new Action(()=>Passed(b.id,n.id,text,val.Type)));};
  preview=v.Open();preview.Owner=this;preview.Closed+=(s,e)=>preview=null;preview.Show();Log("Prévia iniciada.");
 }
 void Choose(string title,Dictionary<string,Action> list,Dictionary<string,string> icons=null){
  var box=new StackPanel{Margin=new Thickness(6)};var t=UI.Input("");t.FontSize=14.5;t.Margin=new Thickness(0);t.BorderThickness=new Thickness(0);t.Background=Brushes.Transparent;t.Padding=new Thickness(9,10,8,10);t.ToolTip=null;
  var rows=new List<KeyValuePair<Button,Action>>();int at=0;
  Action mark=()=>{for(int i=0;i<rows.Count;i++){bool on=i==at;rows[i].Key.Background=on?UI.C(Tint):(Brush)Brushes.Transparent;rows[i].Key.BorderBrush=on?UI.C(Ring):Brushes.Transparent;}if(at<rows.Count)rows[at].Key.BringIntoView();};
  Action update=()=>{
   box.Children.Clear();rows.Clear();at=0;
   foreach(var cmd in list.Where(x=>System.Globalization.CultureInfo.CurrentCulture.CompareInfo.IndexOf(x.Key,t.Text,System.Globalization.CompareOptions.IgnoreCase|System.Globalization.CompareOptions.IgnoreNonSpace)>=0)){
    Action go=()=>{CloseModal();cmd.Value();};string icon=null;if(icons!=null)icons.TryGetValue(cmd.Key,out icon);
    var b=MenuRow(cmd.Key,go,icon);b.MinHeight=35;rows.Add(new KeyValuePair<Button,Action>(b,go));box.Children.Add(b);
    int mine=rows.Count-1;b.MouseMove+=(s,e)=>{if(at!=mine){at=mine;mark();}};b.MouseLeave+=(s,e)=>mark();
   }
   if(rows.Count==0)box.Children.Add(Hint("Nada com esse nome."));mark();
  };
  t.TextChanged+=(s,e)=>update();
  t.PreviewKeyDown+=(s,e)=>{
   if(e.Key==Key.Down||e.Key==Key.Up){if(rows.Count>0)at=(at+(e.Key==Key.Down?1:rows.Count-1))%rows.Count;mark();e.Handled=true;}
   if(e.Key==Key.Enter&&at<rows.Count){e.Handled=true;try{rows[at].Value();}catch(Exception ex){UI.Fail(ex.Message);}}
  };
  var top=new DockPanel();var glass=Glyph("search",Amber,17);glass.Margin=new Thickness(14,0,2,0);top.Children.Add(glass);var esc=KeyCap("Esc");esc.Margin=new Thickness(0,0,12,0);DockPanel.SetDock(esc,Dock.Right);top.Children.Add(esc);
  var field=new Grid();var ghost=UI.T(title,14.5,Fade);ghost.Margin=new Thickness(11,0,0,0);ghost.IsHitTestVisible=false;field.Children.Add(ghost);field.Children.Add(t);top.Children.Add(field);
  t.TextChanged+=(s,e)=>ghost.Visibility=t.Text==""?Visibility.Visible:Visibility.Collapsed;
  var content=new DockPanel();var bar=LineBox(top,"#17171A");bar.CornerRadius=new CornerRadius(10,10,0,0);DockPanel.SetDock(bar,Dock.Top);content.Children.Add(bar);
  var scroll=UI.Scroll(box);scroll.MaxHeight=420;content.Children.Add(scroll);
  update();Modal("",content,560,96);t.Loaded+=(s,e)=>t.Focus();
 }
 void Palette(){Choose("Buscar comandos",commands);}
 void NewProject(){
  Choose("O que você quer criar?",new Dictionary<string,Action>{
   {"Aplicativo em branco   ·   960 × 640",()=>Blank(false)},{"Site em branco   ·   1440 × 1024",()=>Blank(true)},
   {"Personalizar dimensões…",CustomBoard},{"Modelo   ·   Tratador de voz",()=>StartProject(VoiceLab())},{"Modelo   ·   Lista organizada",()=>StartProject(ListLab())},{"Modelo   ·   Prisma, conversor",()=>StartProject(Showcase(false))},{"Modelo   ·   Forma, portfólio",()=>StartProject(Showcase(true))},{"Modelo   ·   Pulso, controles",()=>StartProject(ControlPad())},{"Modelo   ·   Resultado da prova",()=>StartProject(Project.Example(1))}},
   new Dictionary<string,string>{{"Aplicativo em branco   ·   960 × 640","monitor"},{"Site em branco   ·   1440 × 1024","html"},{"Personalizar dimensões…","rect"},{"Modelo   ·   Tratador de voz","audio"},{"Modelo   ·   Lista organizada","list"},{"Modelo   ·   Prisma, conversor","shape"},{"Modelo   ·   Forma, portfólio","image"},{"Modelo   ·   Pulso, controles","bolt"},{"Modelo   ·   Resultado da prova","check"}});
 }
 void Exports(){Choose("Exportar projeto",commands.Where(x=>x.Key.StartsWith("Exportar")).ToDictionary(x=>x.Key,x=>x.Value));}
 void ResourcesView(){foreach(var c in P.items.Where(x=>x.data!=null))Log("Imagem #"+c.id+" · "+c.label+" · "+c.data.Length*3/4096+" KiB");Log(P.items.Count+" componentes · "+P.items.Count(x=>x.data!=null)+" imagens · "+P.functions.Count+" funções · "+P.items.Where(x=>x.graph!=null).Sum(x=>x.graph.Count)+" nós");}
 public void Redraw(){
  Caption();foreach(var s in new Panel[]{left,right,tools,nav,rail,heads,rightHead})s.Children.Clear();
  for(int j=0;j<sections.Length;j++){
   int ix=j;if(j==3)nav.Children.Add(Rule(true));
   nav.Children.Add(TabKey(sectionIcons[j],sections[j],()=>{page=ix;Redraw();},page==ix));
  }
  if(page!=5)StopAudio();if(page!=3&&pulse!=null)pulse.Stop();
  tools.IsEnabled=true;
  viewport.Content=null;
  right.Margin=page>=3?new Thickness(9,2,9,12):new Thickness(0,0,0,12);
  bool free=IsDesign;railHost.Visibility=free?Visibility.Visible:Visibility.Collapsed;
  stageHost.Child=free?(UIElement)stage:page==1?(UIElement)flow:viewport;
  dockBar.Visibility=Visibility.Visible;
  status.Text="    SYNAPSE     /     "+P.items.Count+" camadas     ·     "+(filename==""?"Projeto em memória":filename);
  DockMode(dockMode);
  if(free)Design();else if(page==1)Graph();else Services();
 }
}
}
