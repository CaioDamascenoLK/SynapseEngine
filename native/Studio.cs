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
  app.DispatcherUnhandledException+=(s,e)=>{MessageBox.Show(e.Exception.Message,"Synapse Studio");e.Handled=true;};
  app.Run(new Studio());
 }
 static void Place(Grid parent,UIElement el,int r,int col,int span=1){
  Grid.SetRow(el,r);Grid.SetColumn(el,col);Grid.SetColumnSpan(el,span);parent.Children.Add(el);
 }
 public Studio(){
  Width=Math.Min(SystemParameters.WorkArea.Width,1500);Height=Math.Min(SystemParameters.WorkArea.Height,950);
  MinWidth=990;MinHeight=640;WindowStartupLocation=WindowStartupLocation.CenterScreen;
  Background=UI.C(UI.Base);Foreground=UI.C(UI.Ink);FontFamily=new FontFamily("Segoe UI");
  commands.Add("Novo projeto",NewProject);commands.Add("Abrir arquivo",OpenFile);commands.Add("Salvar",()=>Save(false));commands.Add("Salvar como",()=>Save(true));
  commands.Add("Executar prévia",Play);commands.Add("Desfazer",()=>Travel(undo,redo));commands.Add("Refazer",()=>Travel(redo,undo));
  commands.Add("Exportar Windows",()=>Export(0));commands.Add("Exportar site",()=>Export(1));commands.Add("Exportar Android",()=>Export(2));
  commands["Copiar"]=CopySelection;commands["Colar"]=Paste;commands["Duplicar"]=()=>{if(page==1)DuplicateNodes();else if(IsDesign)Duplicate();};commands["Excluir"]=()=>{if(page==1)DeleteNodes();else Remove();};
  commands["Agrupar"]=()=>Group(true);commands["Desagrupar"]=()=>Group(false);commands["Enquadrar"]=()=>{if(page==1)FitNodes();else Fit();};commands["Zoom 100%"]=()=>{if(page==1)SetZoom(1/graphZoom);else CameraZoom(1/zoom);};
  commands["Grade"]=()=>{if(page==1)snapNodes=!snapNodes;else gridOn=!gridOn;Redraw();};commands["Guias"]=()=>{smart=!smart;Redraw();};commands["Ocultar painéis"]=FocusMode;
  commands["Moldes"]=()=>{page=DesignPage;dockMode=3;Redraw();};commands["Biblioteca"]=()=>DockMode(0);commands["Console"]=()=>DockMode(2);
  for(int j=0;j<sections.Length;j++){int ix=j;commands[sections[ix]]=()=>{page=ix;Redraw();};}
  BuildChrome();BindStage();
  PreviewKeyDown+=(s,e)=>{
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
  Reset(P,"");hasDocument=false;Home();Log("Studio 3.2   /   Windows x64   ·   Ctrl+K para comandos   ·   F5 para testar");
 }
 void Caption(){
  DocumentTabs();projectName.Text=P.name+(saved==last?"":"  •");Title=projectName.Text+" — Synapse Studio 3.2";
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
  nodeId=2;undo.Clear();redo.Clear();last=saved=P.Save();zoom=graphZoom=1;Redraw();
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
  saved=last=data;filename=path;Remember(path);Caption();Log("Salvo · "+path);return true;
 }
 void OpenFile(){
  var d=new OpenFileDialog{Filter="Projeto Synapse|*.synapse"};
  if(d.ShowDialog()==true)LoadPath(d.FileName);
 }
 public void Play(){
  if(preview!=null)preview.Close();
  var v=new Viewer(Project.Parse(P.Save()),false,variant);v.Log=Log;v.Logic.Trace=n=>{
   Log("Nó "+n.id+"   /   "+n.key);
   var board=flowBoard;
   if(page==1&&board!=null)foreach(var b in board.Children.OfType<Border>())if(object.Equals(b.Tag,n.id))b.BorderBrush=UI.C(UI.Mint);
  };
  preview=v.Open();preview.Owner=this;preview.Closed+=(s,e)=>preview=null;preview.Show();Log("Prévia iniciada.");
 }
 void Choose(string title,Dictionary<string,Action> list){
  var w=UI.Shell(title,460,440);w.Owner=this;w.WindowStartupLocation=WindowStartupLocation.CenterOwner;
  var box=new StackPanel();var t=UI.Input("");var content=new DockPanel();DockPanel.SetDock(t,Dock.Top);content.Children.Add(t);content.Children.Add(UI.Scroll(box));w.Content=UI.Frame(content);
  Action update=()=>{box.Children.Clear();foreach(var cmd in list.Where(x=>x.Key.IndexOf(t.Text,StringComparison.CurrentCultureIgnoreCase)>=0)){var b=UI.B(cmd.Key,()=>{w.Close();cmd.Value();});b.HorizontalContentAlignment=HorizontalAlignment.Left;box.Children.Add(b);}};
  t.TextChanged+=(s,e)=>update();w.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape)w.Close();if(e.Key==Key.Enter&&box.Children.Count>0)((Button)box.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));};
  update();w.Loaded+=(s,e)=>t.Focus();w.ShowDialog();
 }
 void Palette(){Choose("Comandos",commands);}
 void NewProject(){
  Choose("Novo projeto",new Dictionary<string,Action>{
   {"Aplicativo em branco   ·   960 × 640",()=>Blank(false)},{"Site em branco   ·   1440 × 1024",()=>Blank(true)},
   {"Personalizar dimensões…",CustomBoard},{"Prisma   /   Conversor",()=>StartProject(Showcase(false))},{"Forma   /   Portfólio",()=>StartProject(Showcase(true))},{"Pulso   /   Controles interativos",()=>StartProject(ControlPad())},{"Condição   /   Dois caminhos",()=>StartProject(Project.Example(1))}});
 }
 void Exports(){Choose("Exportar",commands.Where(x=>x.Key.StartsWith("Exportar")).ToDictionary(x=>x.Key,x=>x.Value));}
 void ResourcesView(){foreach(var c in P.items.Where(x=>x.data!=null))Log("Imagem #"+c.id+" · "+c.label+" · "+c.data.Length*3/4096+" KiB");Log(P.items.Count+" componentes · "+P.items.Count(x=>x.data!=null)+" imagens · "+P.functions.Count+" funções · "+P.items.Where(x=>x.graph!=null).Sum(x=>x.graph.Count)+" nós");}
 public void Redraw(){
  Caption();foreach(var s in new[]{left,right,tools,nav,rail,heads})s.Children.Clear();
  for(int j=0;j<sections.Length;j++){
   int ix=j;if(j==3)nav.Children.Add(Rule(true));
   nav.Children.Add(ActionKey(sectionIcons[j],sections[j],()=>{page=ix;Redraw();},sections[j],page==ix,false,15));
  }
  if(page!=5)StopAudio();if(page!=3&&pulse!=null)pulse.Stop();
  tools.IsEnabled=true;
  viewport.Content=null;
  bool free=IsDesign;railHost.Visibility=free?Visibility.Visible:Visibility.Collapsed;
  stageHost.Child=free?(UIElement)stage:page==1?(UIElement)flow:viewport;
  dockBar.Visibility=Visibility.Visible;
  status.Text="    SYNAPSE     /     "+P.items.Count+" camadas     ·     "+(filename==""?"Projeto em memória":filename);
  DockMode(dockMode);
  if(free)Design();else if(page==1)Graph();else Services();
 }
}
}
