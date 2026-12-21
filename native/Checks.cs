using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
namespace Synapse {
public partial class Studio {
 public void Finish(){StopAudio();server.Dispose();CleanSession();}
 public void VerifyFlow(string folder,string root){
  var pad=ControlPad();
  var viewer=new Viewer(pad,false);viewer.Logic.Check();
  var light=viewer.Parts[4];var slider=(Slider)((DockPanel)viewer.Parts[6].Child).Children[1];slider.Value=27;
  if(Math.Abs(light.Opacity-.27)>.001)throw new Exception("event: alpha");
  var toggle=(CheckBox)viewer.Parts[9].Child;toggle.IsChecked=false;
  if(light.Visibility!=Visibility.Collapsed)throw new Exception("event: show");
  toggle.IsChecked=true;if(light.Visibility!=Visibility.Visible)throw new Exception("event: restore");
  Exporter.Write(pad,1,Path.Combine(folder,"controls"),root);
  Reset(pad,"");selected=8;page=1;Redraw();var view=(FrameworkElement)Content;
  view.Measure(new Size(1366,768));view.Arrange(new Rect(0,0,1366,768));view.UpdateLayout();
  var point=new Point(290,101);var before=GraphAt(point);SetZoom(1.3,point);
  if((GraphAt(point)-before).Length>.0001)throw new Exception("flow zoom anchor");
  var px=gx;var py=gy;AddNode("abs",new Point(-408,-160));
  if(gx!=px||gy!=py||Project.Parse(P.Save()).Find(8).graph.Last().x!=-408)throw new Exception("unbounded graph");
  new Engine(P).Check();DeleteNodes();new Engine(P).Check();
  if(P.Find(8).graph.Count!=3)throw new Exception("delete");
  FitNodes();view.Measure(new Size(1366,768));view.Arrange(new Rect(0,0,1366,768));view.UpdateLayout();
  var probe=new Point(gx+graphZoom*75,gy+graphZoom*90);
  var hit=VisualTreeHelper.HitTest(flow,probe);
  if(hit==null||hit.VisualHit==flow)throw new Exception("flow node hit · "+probe+" "+flow.RenderSize+" "+blocks[1].RenderSize+" "+flowBoard.RenderSize+" "+blocks[1].TranslatePoint(new Point(),flow));
  page=0;Redraw();selection.Clear();foreach(var q in P.items)selection.Add(q.id);
  var part=MakePart();InsertPart(part);new Engine(P).Check();
  if(P.Find(19).graph[1].target!=15||P.Find(19).from!=17||P.Find(19).to!=18)throw new Exception("part links");
  var data=new Database.Result();data.columns.Add("nome");data.rows.Add(new[]{"=1+2"});if(!Csv(data).Contains("'=1+2"))throw new Exception("CSV");
  var loud=Wave.Analyze(original.file,Path.Combine(folder,"loud.wav"),24);
  if(loud.clipped==0||loud.rate!=44100)throw new Exception("peak monitoring");
  Console.WriteLine("PASS · flow hit, zoom, effects, negative positions, parts, CSV, clip");
 }
 public void VerifyHost(){
  tabs.Clear();hasDocument=false;Reset(Showcase(true),"");page=3;Redraw();ProjectHost();
  try{
   for(int i=0;i<80&&!ready;i++){System.Threading.Thread.Sleep(50);Dispatcher.Invoke(DispatcherPriority.Background,new Action(()=>{}));}
   if(!ready)throw new Exception("Node not ready: "+console.Text);
   using(var client=new System.Net.WebClient()){
    client.Proxy=null;
    string html=client.DownloadString(url);
    if(!html.Contains("const model="))throw new Exception("bad site");
    client.DownloadString(url+"index.html");
    try{client.DownloadString(url+"ausente.html");throw new Exception("404 expected");}
    catch(System.Net.WebException ex){if(((System.Net.HttpWebResponse)ex.Response).StatusCode!=System.Net.HttpStatusCode.NotFound)throw;}
   }
   for(int i=0;i<20&&count<3;i++){System.Threading.Thread.Sleep(50);Dispatcher.Invoke(DispatcherPriority.Background,new Action(()=>{}));}
   if(count!=3||errors!=1||sent==0)throw new Exception("missing HTTP metrics: "+count+" / "+errors+" / "+sent);
   updateHost();var view=(FrameworkElement)Content;view.Measure(new Size(1440,900));view.Arrange(new Rect(0,0,1440,900));view.UpdateLayout();
   var image=new RenderTargetBitmap(1440,900,96,96,PixelFormats.Pbgra32);image.Render(view);
   var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(image));using(var stream=File.Create("screen7.png"))enc.Save(stream);
   Console.WriteLine("PASS · EZhost 200 + 404 + local metrics");
  }finally{StopHost();}
 }
 public void VerifyEditing(){
  Reset(Showcase(true),"");int index=tab;
  Pick(5);Pick(6,true);Group(true);Duplicate();
  if(Chosen.Count!=2||P.items.Count!=11||P.items[9].group==P.items[4].group)throw new Exception("group copy");
  Travel(undo,redo);if(P.items.Count!=9)throw new Exception("undo");
  Travel(redo,undo);if(P.items.Count!=11)throw new Exception("redo");
  variant=2;var a=P.Find(5);double before=a.layout.x;a.mobile.x+=10;Commit();
  if(Area(a).X!=25||a.layout.x!=before)throw new Exception("responsive isolation");
  var anchor=new Point(320,190);var center=World(anchor);CameraZoom(1.2,anchor);if((World(anchor)-center).Length>.001)throw new Exception("camera");
  var app=Showcase(false);Reset(app,"");
  Pick(7);Pick(8,true);Pick(9,true);Duplicate();
  var btn=P.Find(11);if(btn.from!=10||btn.to!=12)throw new Exception("cloned graph targets");
  new Engine(P).Check();Switch(index);if(P.items.Count!=11||variant!=2)throw new Exception("workspace tabs");
  Switch(index+1);Pick(8);CopySelection();Switch(index);Paste();
  if(Current.from!=0||Current.to!=0||Current.mobile==null)throw new Exception("cross-project references");
  Console.WriteLine("PASS · groups, clone bindings, tabs, breakpoints, camera, undo/redo");
 }
}
public class Checks {
 static void Test(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("OK "+name);}
 [STAThread] public static int Main(){
  try{
   var app=new Application();UI.Theme();
   var p=Project.Parse(Project.Example(0).Save());
   var engine=new Engine(p);engine.Check();
   var inputs=new Dictionary<int,string>{{3,"25"}};
   Test(engine.Run(p.Find(4),inputs)=="77 °F","Celsius");
   var grade=Project.Example(1);var check=new Engine(grade);check.Check();var b=grade.Find(4);
   Test(check.Run(b,inputs).EndsWith("Aprovado"),"IF");inputs[3]="4";Test(check.Run(b,inputs).EndsWith("Recuperação"),"ELSE");
   b.graph[1].other=2;bool blocked=false;try{check.Check();}catch{blocked=true;}Test(blocked,"cycle");
   Test(Engine.Bars("1234").StartsWith("211232"),"Code128C");
   var legacy=Project.Parse(@"{""version"":1,""items"":[{""kind"":""field"",""id"":1},{""kind"":""button"",""id"":2,""from"":1,""to"":3,""op"":""upper""},{""kind"":""out"",""id"":3}]}");
   new Engine(legacy).Check();
   Test(new Engine(legacy).Run(legacy.Find(2),new Dictionary<int,string>{{1,"abc"}})=="ABC","Legacy project");
   using(var db=new Database(":memory:")){
    db.Query("create table test(id integer)");db.Query("insert into test values (42)");Test(db.Query("select * from test").Contains("42"),"SQLite");
   }
   string f=Path.Combine(Environment.CurrentDirectory,"tests-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(f);File.WriteAllText("last-test.txt",f);
   var wav=Path.Combine(f,"tone.wav");var mix=Path.Combine(f,"mix.wav");
   using(var w=new BinaryWriter(File.Create(wav))){
    w.Write(Encoding.ASCII.GetBytes("RIFF"));w.Write(40);w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write(65537);w.Write(48000);w.Write(96000);w.Write(1048578);w.Write(Encoding.ASCII.GetBytes("data"));w.Write(4);w.Write((short)1000);w.Write((short)-1000);
   }
   Test(Wave.Process(wav,mix,6,false,false)==1995,"WAV gain");
   string root=Path.GetFullPath("out");
   for(int i=0;i<3;i++)Exporter.Write(p,i,Path.Combine(f,"target"+i),root);
   Test(File.Exists(Path.Combine(f,"target0","Aplicativo.exe"))&&File.Exists(Path.Combine(f,"target0","app.synapse")),"Windows export");
   Test(File.ReadAllText(Path.Combine(f,"target1","index.html")).Contains("const model="),"Web export");
   Test(File.Exists(Path.Combine(f,"target2","app/src/main/assets/project.json")),"Android project");
   var view=new Viewer(p,false);view.Values[3]="25";view.Execute(p.Find(4));Test(((System.Windows.Controls.TextBox)view.Parts[5].Child).Text=="77 °F","Native output");
   var editor=new Studio();
   for(int i=-1;i<7;i++){
    if(i==0)editor.Reset(Studio.Showcase(true),"");if(i==1)editor.Reset(Project.Example(1),"");
    if(i>=0){editor.page=i;editor.Redraw();}var grid=(FrameworkElement)editor.Content;grid.Measure(new Size(1440,900));grid.Arrange(new Rect(0,0,1440,900));grid.UpdateLayout();
    if(i!=2){
     var bitmap=new RenderTargetBitmap(1440,900,96,96,PixelFormats.Pbgra32);bitmap.Render(grid);
     var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));using(var stream=File.Create("screen"+i+".png"))png.Save(stream);
    }
   }
   var site=Studio.Showcase(true);site.Adapt(1);
   Exporter.Write(site,1,Path.Combine(f,"portfolio"),root);
   var appDemo=Studio.Showcase(false);Exporter.Write(appDemo,0,Path.Combine(f,"prisma"),root);
   Exporter.Write(appDemo,1,Path.Combine(f,"webapp"),root);
   editor.Reset(appDemo,"");editor.selected=8;editor.Redraw();
   var content=(FrameworkElement)editor.Content;
   content.Measure(new Size(1366,768));content.Arrange(new Rect(0,0,1366,768));content.UpdateLayout();
   var image=new RenderTargetBitmap(1366,768,96,96,PixelFormats.Pbgra32);image.Render(content);
   var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(image));using(var stream=File.Create("screen2.png"))enc.Save(stream);
   editor.VerifyEditing();editor.VerifyFlow(f,root);if(Environment.GetEnvironmentVariable("SYNAPSE_TEST_HOST")=="1")editor.VerifyHost();editor.Finish();
   Console.WriteLine("PASS · Studio Windows");return 0;
  }catch(Exception e){Console.Error.WriteLine(e);return 1;}
 }
}
}
