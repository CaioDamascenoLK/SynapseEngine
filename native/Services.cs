using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using System.Collections.Generic;
using System.Windows.Media;
using System.Windows.Controls.Primitives;
using System.Windows.Shapes;
using System.Windows.Threading;
using Path=System.IO.Path;
namespace Synapse {
public partial class Studio {
 Runner server=new Runner(),script=new Runner();
 public static string Folder(){
  using(var d=new System.Windows.Forms.FolderBrowserDialog{Description="Escolha uma pasta dedicada."})return d.ShowDialog()==System.Windows.Forms.DialogResult.OK?d.SelectedPath:null;
 }
 static string FilePick(string filter){var d=new OpenFileDialog{Filter=filter};return d.ShowDialog()==true?d.FileName:null;}
 string sessionRoot;
 string Scratch(){
  if(sessionRoot==null)sessionRoot=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"Synapse-"+Guid.NewGuid().ToString("N"))).FullName;
  return sessionRoot;
 }
 void CleanSession(){
  if(sessionRoot==null)return;
  try{
   foreach(string f in Directory.GetFiles(sessionRoot))File.Delete(f);
   foreach(var dir in Directory.GetDirectories(sessionRoot,"web-*")){File.Delete(Path.Combine(dir,"index.html"));Directory.Delete(dir);}
   Directory.Delete(sessionRoot);
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 static TextBlock Hint(string text,string ink=UI.Muted){
  var t=UI.T(text,12,ink);t.TextWrapping=TextWrapping.Wrap;t.LineHeight=18;return t;
 }
 static Border Card(UIElement content,string bg=UI.Panel,int pad=12){
  return new Border{Background=UI.C(bg),Padding=new Thickness(pad),CornerRadius=new CornerRadius(8),BorderThickness=new Thickness(1),BorderBrush=UI.C(Line),Child=content,Margin=new Thickness(4)};
 }
 static TextBlock Mono(string text,int size=12,string color=UI.Ink){
  var t=UI.T(text,size,color);t.FontFamily=UI.Code;return t;
 }
 static Button Side(string icon,string label,Action action,bool selected=false){
  var b=ActionKey(icon,label,action,label,selected);b.HorizontalContentAlignment=HorizontalAlignment.Left;b.Height=31;return b;
 }
 static Grid Rows(params double[] heights){
  var g=new Grid();foreach(double h in heights)g.RowDefinitions.Add(new RowDefinition{Height=h<0?new GridLength(-h,GridUnitType.Star):h==0?GridLength.Auto:new GridLength(h)});return g;
 }
 static DockPanel Titled(string title,UIElement content,UIElement trailing=null){
  var d=new DockPanel();var head=new DockPanel{Margin=new Thickness(0,0,0,6)};
  if(trailing!=null){DockPanel.SetDock(trailing,Dock.Right);head.Children.Add(trailing);}
  head.Children.Add(UI.T(title,14,UI.Ink,true));DockPanel.SetDock(head,Dock.Top);d.Children.Add(head);d.Children.Add(content);return d;
 }
 static string SizeLabel(long v){return v>1048575?(v/1048576d).ToString("0.0")+" MB":v>1023?(v/1024d).ToString("0.0")+" KB":v+" B";}
 void LogDock(){
  dockBar.Children.Add(TabKey("code",page==1?"Console de execução":"Console",()=>console.ScrollToEnd(),true));
  dockBar.Children.Add(Rule(true));dockBar.Children.Add(ActionKey("copy","Copiar",()=>{if(console.Text.Length>0)Clipboard.SetText(console.Text);}));
  dockBar.Children.Add(ActionKey("trash","Limpar",()=>console.Clear()));dockBody.Child=console;
 }
 void Services(){
  var panel=new Grid{Margin=new Thickness(11),MinWidth=410,MinHeight=340};
  viewport.Padding=new Thickness(0);viewport.Background=UI.C(UI.Base);viewport.Content=panel;
  var name=new[]{"EZhost","SQLite","EZvoice","Scripts"}[page-3];
  heads.Children.Add(Heading(name,Glyph(sectionIcons[page],Amber,16)));rightHead.Children.Add(Heading("Detalhes"));
  if(page==3)ServerDesk(panel);else if(page==4)DataDesk(panel);else if(page==5)AudioDesk(panel);else {
   Head(left,"INTERPRETADORES");left.Children.Add(Hint("Node.js  ·  .js, .mjs, .cjs\nPython  ·  .py"));
   Head(right,"SESSÃO");right.Children.Add(Side("x","Parar script",()=>{script.Dispose();Redraw();}));
   var info=new StackPanel{VerticalAlignment=VerticalAlignment.Center,MaxWidth=475};
   info.Children.Add(UI.T("Executar um script local",21,UI.Ink,true));info.Children.Add(Hint("O arquivo executa com os acessos da sua conta. Revise o código antes de confirmar. A saída aparece no console."));
   var choose=ActionKey("folder","Selecionar arquivo",()=>{
    var f=FilePick("Script|*.py;*.js;*.mjs;*.cjs");if(f==null)return;
    string program=Path.GetExtension(f).ToLowerInvariant()==".py"?"python":"node";
    if(MessageBox.Show("Executar este arquivo com "+program+"?\n"+f,"Revisar script",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
    script.Start(program,f,null,Log);Redraw();
   },"",false,true);choose.HorizontalAlignment=HorizontalAlignment.Left;choose.Margin=new Thickness(5,10,0,0);info.Children.Add(choose);panel.Children.Add(Card(info,UI.Panel,22));
  }
 }
 const string url="http://127.0.0.1:8788/";
 string hostDir,hostLabel;
 bool ready;
 int serverRun;
 DateTime started;
 class HttpVisit {
  public DateTime when;public int code;public string verb,path;public long size;
 }
 readonly List<HttpVisit> requests=new List<HttpVisit>();
 int count,errors;
 long sent;
 Action updateHost;
 DispatcherTimer pulse;
 void HostReport(string line,int run){
  if(!Dispatcher.CheckAccess()){Dispatcher.BeginInvoke(new Action(()=>HostReport(line,run)));return;}
  if(run!=serverRun)return;
  if(line=="READY"){ready=true;started=DateTime.Now;Log("Ouvindo em "+url);if(page==3)Redraw();return;}
  var fields=line.Split('\t');int code;long size;
  if(fields.Length==5&&fields[0]=="REQUEST"&&int.TryParse(fields[1],out code)&&long.TryParse(fields[4],out size)){
   count++;sent+=size;if(code>=400)errors++;
   requests.Insert(0,new HttpVisit{when=DateTime.Now,code=code,verb=fields[2],path=fields[3],size=size});
   if(requests.Count>120)requests.RemoveAt(120);
  }else {Log(line);if(line=="Processo encerrado."){ready=false;if(page==3)Redraw();}}
 }
 void StartHost(string dir,string label){
  if(server.Running)throw new Exception("Pare o servidor para trocar a pasta.");
  if(!File.Exists(Path.Combine(dir,"index.html")))throw new Exception("A pasta precisa conter index.html.");
  int run=++serverRun;ready=false;requests.Clear();count=errors=0;sent=0;
  hostDir=dir;hostLabel=label;
  server.Start("node",Path.Combine(Root,"Preview.cjs"),dir,s=>HostReport(s,run));Redraw();
 }
 void ProjectHost(){
  var dir=Path.Combine(Scratch(),"web-"+Guid.NewGuid().ToString("N"));
  Exporter.Write(P,1,dir,Root);if(server.Running)StopHost();StartHost(dir,P.name);
 }
 void StopHost(){serverRun++;server.Dispose();ready=false;Log("Servidor local desligado.");Redraw();}
 static void Cols(Grid g,params double[] widths){
  foreach(var w in widths)g.ColumnDefinitions.Add(new ColumnDefinition{Width=w<0?new GridLength(-w,GridUnitType.Star):new GridLength(w)});
 }
 void ServerDesk(Grid panel){
  bool running=server.Running,online=running&&ready;
  var lamp=online?UI.Mint:running?Amber:Fade;
  tools.Children.Add(Small(online?"●  NO AR":running?"●  INICIANDO":"●  PARADO",lamp));
  tools.Children.Add(Rule(true));
  if(running)tools.Children.Add(ActionKey("x","Parar",StopHost));
  if(online){
   tools.Children.Add(ActionKey("link","Abrir no navegador",()=>System.Diagnostics.Process.Start(url)));
   tools.Children.Add(ActionKey("copy","Copiar URL",()=>Clipboard.SetText(url)));
   tools.Children.Add(ActionKey("refresh","Usar projeto ativo",ProjectHost,"Gerar a versão atual no lugar da prévia"));
  }else if(!running)tools.Children.Add(Small("PRÉVIA LOCAL"));
  Head(left,"ORIGEM");left.Children.Add(Side("html",P.name,ProjectHost));
  left.Children.Add(Side("folder","Escolher pasta…",()=>{var d=Folder();if(d!=null)StartHost(d,new DirectoryInfo(d).Name);}));
  foreach(var b in left.Children.OfType<Button>())b.IsEnabled=!running;
  left.Children.Add(Rule());Head(left,running?"PRÉVIA ATIVA":"ÚLTIMA SESSÃO");
  left.Children.Add(Hint(hostLabel??"Nenhum site iniciado.",UI.Ink));
  if(hostDir!=null){var path=Mono("index.html");path.ToolTip=hostDir;left.Children.Add(path);}
  left.Children.Add(Hint("A prévia usa uma cópia do site. Clique em Usar projeto ativo para atualizar."));
  Head(right,"CONEXÃO");right.Children.Add(Mono("127.0.0.1   :   8788",15,UI.Ink));right.Children.Add(Hint("Acesso somente neste PC."));
  Head(right,"TEMPO NO AR");var uptime=Mono("00:00:00",20,lamp);right.Children.Add(uptime);
  Head(right,"AMBIENTE");right.Children.Add(Hint("Requer Node.js no PATH. Para sites externos, selecione uma pasta dedicada, sem arquivos privados."));
  if(!running&&hostDir!=null)right.Children.Add(Side("play","Reabrir última pasta",()=>StartHost(hostDir,hostLabel)));
  var root=Rows(0,0,-1);panel.Children.Add(root);
  var head=new StackPanel();
  head.Children.Add(Mono(online?url:running?"Iniciando…":"Servidor local",21,online?UI.Mint:UI.Ink));
  head.Children.Add(Hint(online?"Servindo "+hostLabel:running?"Aguardando resposta do Node.js.":"Inicie o projeto aberto ou escolha uma pasta que contenha index.html."));
  var start=ActionKey("play","Iniciar projeto",ProjectHost,"",false,true);start.Height=33;start.Margin=new Thickness(5);start.HorizontalAlignment=HorizontalAlignment.Left;
  if(!running)head.Children.Add(start);
  var header=Card(head);Place(root,header,0,0);
  var stats=new UniformGrid{Columns=3};var nums=new TextBlock[3];
  for(int i=0;i<3;i++){
   var group=new StackPanel();group.Children.Add(Small(new[]{"REQUISIÇÕES","TRANSFERÊNCIA","ERROS"}[i]));
   nums[i]=Mono("0",21,i==0?Amber:UI.Ink);group.Children.Add(nums[i]);stats.Children.Add(Card(group,UI.Panel,7));
  }
  Place(root,stats,1,0);
  var history=new StackPanel();
  var clear=ActionKey("trash","Limpar",()=>{requests.Clear();count=errors=0;sent=0;updateHost();});
  Place(root,Card(Titled("Tráfego HTTP",UI.Scroll(history),clear)),2,0);
  status.Text="   EZhost   /   Somente local     ·     Até 120 requisições recentes     ·     Transferência estimada, com cabeçalhos";
  int drawn=-1;
  updateHost=()=>{
   uptime.Text=online?(DateTime.Now-started).ToString(@"hh\:mm\:ss"):"00:00:00";
   if(drawn==count)return;drawn=count;history.Children.Clear();
   nums[0].Text=count.ToString();nums[1].Text=SizeLabel(sent);nums[2].Text=errors.ToString();nums[2].Foreground=UI.C(errors>0?"#FF8A93":UI.Ink);
   if(count==0)history.Children.Add(Hint(online?"Abra o endereço no navegador para acompanhar as requisições.":"As requisições vão aparecer aqui quando o site receber acessos."));
   foreach(var q in requests){
    var row=new Grid{Height=31};Cols(row,79,53,60,-1,76);int j=0;
    foreach(var cell in new[]{Mono(q.when.ToString("HH:mm:ss"),12,Fade),Mono(q.code.ToString(),12,q.code<400?UI.Mint:"#FF8892"),Mono(q.verb,12,Amber),Mono(q.path),Mono(SizeLabel(q.size),12,Fade)})Place(row,cell,0,j++);
    history.Children.Add(LineBox(row,Slate,0));
   }
  };
  if(pulse==null){pulse=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(500)};pulse.Tick+=(s,e)=>{if(page==3&&updateHost!=null)updateHost();};}
  pulse.Start();updateHost();
 }
}
}
