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
 public static readonly Dictionary<string,string> Types=new Dictionary<string,string>{{"title","Título"},{"text","Texto"},{"field","Campo"},{"button","Botão"},{"out","Saída"},{"image","Imagem"},{"table","Tabela"},{"chart","Gráfico"},{"tabs","Abas"},{"file","Arquivo"}};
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
  MinWidth=980;MinHeight=640;WindowStartupLocation=WindowStartupLocation.CenterScreen;
  Background=UI.C(UI.Base);Foreground=UI.C(UI.Ink);FontFamily=new FontFamily("Segoe UI");
  var grid=new Grid();Content=grid;
  foreach(int size in new[]{224,4,-1,4,256})grid.ColumnDefinitions.Add(new ColumnDefinition{Width=size<0?new GridLength(1,GridUnitType.Star):new GridLength(size),MinWidth=size<0?360:size==4?4:150});
  foreach(int size in new[]{62,48,-1,4,130,28})grid.RowDefinitions.Add(new RowDefinition{Height=size<0?new GridLength(1,GridUnitType.Star):new GridLength(size),MinHeight=size<0?200:size==130?50:0});
  commands.Add("Novo projeto",NewProject);commands.Add("Abrir arquivo",OpenFile);commands.Add("Salvar",()=>Save(false));commands.Add("Salvar como",()=>Save(true));
  commands.Add("Executar prévia",Play);commands.Add("Desfazer",()=>Travel(undo,redo));commands.Add("Refazer",()=>Travel(redo,undo));
  commands.Add("Exportar Windows",()=>Export(0));commands.Add("Exportar site",()=>Export(1));commands.Add("Exportar Android",()=>Export(2));
  var header=new DockPanel();
  var brand=UI.Row(new Image{Source=BitmapFrame.Create(new Uri(Path.Combine(Root,"synapse.ico"))).Decoder.Frames.Last(),Width=36,Height=36,Margin=new Thickness(6,0,6,0)},UI.T("SYNAPSE",17,UI.Gold,true),UI.T("3.0",12,UI.Muted),UI.B("Novo",NewProject),UI.B("Abrir",OpenFile),UI.B("Salvar",()=>Save(false)),UI.B("⋯",Palette));
  var actions=UI.Row(UI.B("↶",()=>Travel(undo,redo)),UI.B("↷",()=>Travel(redo,undo)),UI.B("Exportar",Exports),UI.B("▶   Executar   F5",Play,true));
  DockPanel.SetDock(actions,Dock.Right);header.Children.Add(actions);header.Children.Add(brand);projectName.TextAlignment=TextAlignment.Center;header.Children.Add(projectName);
  Place(grid,UI.Frame(header,UI.Panel,9),0,0,5);
  Place(grid,UI.Frame(UI.T("PROJETO",11,UI.Muted,true)),1,0);
  Place(grid,UI.Frame(UI.T("INSPETOR",11,UI.Muted,true)),1,4);
  Place(grid,UI.Frame(UI.Scroll(nav,true),UI.Base,3),1,2);
  Place(grid,UI.Frame(UI.Scroll(left)),2,0);Place(grid,UI.Frame(UI.Scroll(right)),2,4);
  foreach(int col in new[]{1,3})Place(grid,new GridSplitter{HorizontalAlignment=HorizontalAlignment.Stretch,ResizeDirection=GridResizeDirection.Columns,Background=UI.C(UI.Base)},2,col);
  var center=new DockPanel();
  tools.Background=UI.C(UI.Panel);var strip=UI.Scroll(tools,true);strip.Height=49;DockPanel.SetDock(strip,Dock.Top);center.Children.Add(strip);
  center.Children.Add(viewport);viewport.Padding=new Thickness(12);viewport.Background=UI.Dots();
  Place(grid,center,2,2);
  Place(grid,new GridSplitter{HorizontalAlignment=HorizontalAlignment.Stretch,ResizeDirection=GridResizeDirection.Rows,Background=UI.C(UI.Soft)},3,0,5);
  var bottom=new DockPanel();
  var line=UI.Row(UI.T("CONSOLE",11,UI.Gold,true),UI.B("Limpar",()=>console.Clear()),UI.B("Recursos",ResourcesView),UI.B("Comandos   Ctrl+K",Palette));
  DockPanel.SetDock(line,Dock.Top);bottom.Children.Add(line);
  console.IsReadOnly=true;console.FontFamily=new FontFamily("Consolas");console.FontSize=12;console.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;console.HorizontalScrollBarVisibility=ScrollBarVisibility.Auto;bottom.Children.Add(console);
  Place(grid,UI.Frame(bottom,UI.Panel,2),4,0,5);Place(grid,status,5,0,5);
  viewport.PreviewMouseWheel+=(s,e)=>{if(Keyboard.Modifiers==ModifierKeys.Control&&page<2){Zoom(e.Delta>0?1.2:1/1.2);e.Handled=true;}};
  viewport.PreviewMouseDown+=(s,e)=>{if(e.ChangedButton!=MouseButton.Middle)return;
   var a=e.GetPosition(viewport);double x=viewport.HorizontalOffset,y=viewport.VerticalOffset;viewport.CaptureMouse();
   MouseEventHandler move=(o,m)=>{var b=m.GetPosition(viewport);viewport.ScrollToHorizontalOffset(x+a.X-b.X);viewport.ScrollToVerticalOffset(y+a.Y-b.Y);};
   MouseButtonEventHandler up=null;up=(o,m)=>{viewport.ReleaseMouseCapture();viewport.MouseMove-=move;viewport.MouseUp-=up;};viewport.MouseMove+=move;viewport.MouseUp+=up;};
  PreviewKeyDown+=(s,e)=>{
   if(e.Key==Key.F5){Keyboard.ClearFocus();Play();e.Handled=true;return;}
   if(Keyboard.Modifiers.HasFlag(ModifierKeys.Control)){
    if(e.Key==Key.S){Keyboard.ClearFocus();Save(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));}
    else if(e.Key==Key.K)Palette();else if(e.Key==Key.O)OpenFile();else if(e.Key==Key.N)NewProject();
    else if(Keyboard.FocusedElement is TextBox)return;
    else if(e.Key==Key.Z)Travel(undo,redo);else if(e.Key==Key.Y)Travel(redo,undo);else return;e.Handled=true;
   }else if(e.Key==Key.Delete&&page==0&&!(Keyboard.FocusedElement is TextBox))Remove();
  };
  Closing+=(s,e)=>{if(!CanLeave())e.Cancel=true;};Closed+=(s,e)=>{server.Dispose();script.Dispose();};
  Reset(P,"");Log("Studio 3.0   /   Windows x64   ·   Ctrl+K para comandos   ·   F5 para testar");
 }
 void Caption(){projectName.Text=P.name+(saved==last?"":"  •");Title=projectName.Text+"  —  Synapse Studio 3.0";}
 public void Log(string line){
  if(!Dispatcher.CheckAccess()){Dispatcher.BeginInvoke(new Action(()=>Log(line)));return;}
  if(console.Text.Length>60000)console.Clear();
  console.AppendText(DateTime.Now.ToString("HH:mm:ss")+"    "+line.Substring(0,Math.Min(4000,line.Length))+Environment.NewLine);console.ScrollToEnd();
 }
 public void Reset(Project next,string path){
  if(preview!=null)preview.Close();
  P=next;filename=path;page=0;selected=P.items.Where(i=>i.kind=="button").Concat(P.items).Select(i=>i.id).FirstOrDefault();
  nodeId=2;undo.Clear();redo.Clear();last=saved=P.Save();zoom=graphZoom=1;Redraw();
 }
 public void Commit(bool draw=true){
  var state=P.Save();if(state!=last){undo.Push(last);if(undo.Count>40)undo=new Stack<string>(undo.Take(40).Reverse());last=state;redo.Clear();}
  Caption();if(draw)Redraw();
 }
 void Travel(Stack<string> a,Stack<string> b){if(a.Count==0)return;var next=Project.Parse(a.Peek());b.Push(last);last=a.Pop();P=next;Redraw();}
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
  string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";var data=P.Save();Project.Parse(data);File.WriteAllText(tmp,data);
  if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
  saved=last=data;filename=path;Caption();Log("Salvo · "+path);return true;
 }
 void OpenFile(){
  var d=new OpenFileDialog{Filter="Projeto Synapse|*.synapse"};
  if(d.ShowDialog()!=true||!CanLeave())return;
  var data=File.ReadAllText(d.FileName);var copy=Project.Parse(data);
  Reset(copy,"");Log("Importado · salve como uma nova cópia para preservar o original.");
 }
 public void Play(){
  if(preview!=null)preview.Close();
  var v=new Viewer(Project.Parse(P.Save()),false);v.Log=Log;v.Logic.Trace=n=>{
   Log("Nó "+n.id+"   /   "+n.key);
   var board=viewport.Content as Canvas;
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
  var options=new Dictionary<string,Action>();int i=0;
  foreach(var name in new[]{"Conversor de temperatura","Condição e dois caminhos","Página de apresentação","Projeto em branco"}){int id=i++;options[name]=()=>{if(CanLeave())Reset(Project.Example(id),"");};}
  Choose("Novo projeto",options);
 }
 void Exports(){Choose("Exportar",commands.Where(x=>x.Key.StartsWith("Exportar")).ToDictionary(x=>x.Key,x=>x.Value));}
 void ResourcesView(){foreach(var c in P.items.Where(x=>x.data!=null))Log("Imagem #"+c.id+" · "+c.label+" · "+c.data.Length*3/4096+" KiB");Log(P.items.Count+" componentes · "+P.items.Count(x=>x.data!=null)+" imagens · "+P.functions.Count+" funções · "+P.items.Where(x=>x.graph!=null).Sum(x=>x.graph.Count)+" nós");}
 public void Redraw(){
  Caption();foreach(var s in new[]{left,right,tools,nav})s.Children.Clear();
  int i=0;foreach(var label in new[]{"Interface","Sinapses","Site","Servidor","Banco","Áudio","Scripts"}){
   int ix=i++;nav.Children.Add(UI.B(label,()=>{page=ix;Redraw();},page==ix));
  }
  viewport.Content=null;status.Text="   SYN   /   "+P.items.Count+" componentes     ·     "+(filename==""?"Projeto em memória":filename);
  if(page==0||page==2)Design();else if(page==1)Graph();else Services();
 }
}
}