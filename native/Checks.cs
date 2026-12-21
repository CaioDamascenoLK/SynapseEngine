using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
namespace Synapse {
public partial class Studio {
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
    if(i<2){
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
   editor.VerifyEditing();
   Console.WriteLine("PASS · Studio Windows");return 0;
  }catch(Exception e){Console.Error.WriteLine(e);return 1;}
 }
}
}
