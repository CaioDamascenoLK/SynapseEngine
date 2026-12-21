using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Collections.Generic;
namespace Synapse {
public partial class Studio {
 Border welcome;
 static readonly string settings=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SynapseStudio","recent.txt");
 static IEnumerable<string> Recent(){
  try{return File.Exists(settings)?File.ReadAllLines(settings).Where(x=>Path.IsPathRooted(x)&&!x.StartsWith(@"\\")&&File.Exists(x)).Take(6).ToArray():new string[0];}
  catch{return new string[0];}
 }
 static void Remember(string f){
  try{Directory.CreateDirectory(Path.GetDirectoryName(settings));File.WriteAllLines(settings,new[]{f}.Concat(Recent()).Distinct(StringComparer.OrdinalIgnoreCase).Take(6));}catch(IOException){}catch(UnauthorizedAccessException){}
 }
 static Dictionary<int,BitmapSource> images=new Dictionary<int,BitmapSource>();
 static BitmapSource Artwork(int id){
  if(images.ContainsKey(id))return images[id];
  int w=id==0?1800:880,h=id==0?420:820;
  var vis=new DrawingVisual();
  using(var dc=vis.RenderOpen()){
   if(id==0){
    dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(30,31,34),Color.FromRgb(20,16,12),0),null,new Rect(0,0,w,h));
    for(int t=0;t<128;t++){
     double u=t/127.0;
     var geom=new StreamGeometry();
     using(var ctx=geom.Open()){
      ctx.BeginFigure(new Point(390,505-u*70),false,false);
      ctx.BezierTo(new Point(840,470-u*700),new Point(990,30+u*1080),new Point(1300,170-u*260),true,true);
      ctx.BezierTo(new Point(1530,-355+u*530),new Point(1560,110+u*580),new Point(1910,-60+u*130),true,true);
     }
     var brush=new LinearGradientBrush();brush.StartPoint=new Point(0,.5);brush.EndPoint=new Point(1,.5);
     brush.GradientStops.Add(new GradientStop(Colors.Transparent,0));brush.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(80+120*u),255,151,14),.47));brush.GradientStops.Add(new GradientStop(Color.FromArgb(235,255,219,128),.68));brush.GradientStops.Add(new GradientStop(Color.FromArgb(165,255,117,24),1));
     dc.DrawGeometry(null,new Pen(brush,t%6==0?2.1:1.1),geom);
    }
   }else{
    // A continuous folded ribbon, rendered with the same WPF primitives as the canvas.
    for(int i=0;i<216;i++){
     double u=i/215.0,theta=-.88+u*4.5;
     double x=433+199*Math.Sin(theta),y=430+225*Math.Cos(theta);
     var shade=new LinearGradientBrush();shade.StartPoint=new Point(0,0);shade.EndPoint=new Point(1,1);
     var a=id==1?Color.FromRgb(255,226,133):Color.FromRgb(185,253,228);
     var b=id==1?Color.FromRgb(250,88,35):Color.FromRgb(95,75,237);
     var c=id==1?Color.FromRgb(97,23,31):Color.FromRgb(34,22,104);
     shade.GradientStops.Add(new GradientStop(c,0));shade.GradientStops.Add(new GradientStop(b,.3));shade.GradientStops.Add(new GradientStop(a,.69));shade.GradientStops.Add(new GradientStop(b,1));
     dc.PushTransform(new RotateTransform(145*u+18,x,y));
     dc.DrawRoundedRectangle(shade,new Pen(new SolidColorBrush(Color.FromArgb(110,24,18,23)),1.8),new Rect(x-195,y-82,390,164),66,66);dc.Pop();
    }
   }
  }
  var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);bmp.Render(vis);bmp.Freeze();images[id]=bmp;return bmp;
 }
 static string Raster(BitmapSource src){
  using(var stream=new MemoryStream()){
   var e=new PngBitmapEncoder();e.Frames.Add(BitmapFrame.Create(src));e.Save(stream);return "data:image/png;base64,"+Convert.ToBase64String(stream.ToArray());
  }
 }
 static Item Label(Project p,string name,string title,double x,double y,double w,double h,int px,string color,bool bold=false){
  var i=p.Add("text",title,x,y,w,h);i.layer=name;i.font=px;i.color=color;i.bold=bold;return i;
 }
 public static Project Showcase(bool site){
  var p=new Project{width=site?1200:880,height=site?770:560,name=site?"Forma · Portfólio":"Prisma · Conversor",target=site?"site":"app",background=site?"#F3F1E9":"#141326"};
  if(site){
   string ink="#21221F";
   Label(p,"Marca","forma.",55,23,300,70,38,ink,true);
   Label(p,"Navegação","DESIGN      /      CULTURA      /      OBJETOS",680,43,451,36,14,ink,true).align="right";
   p.Add("rect","Divisor",60,102,1080,2).bg=ink;
   Label(p,"Categoria","01    —    ESTÚDIO INDEPENDENTE",60,196,524,34,15,"#AE3917",true);
   Label(p,"Manchete","Design em\nmovimento.",53,237,630,244,88,ink,true);
   Label(p,"Descrição","Identidades visuais e objetos digitais.\nDe São Paulo para o mundo.",60,497,540,85,25,ink);
   var link=p.Add("link","Conheça o estúdio   ↗",60,625,282,62);link.layer="Chamada";link.href="https://example.com";link.bg=ink;link.align="center";link.radius=31;link.color="#FFFFFF";link.hover="#9C3414";link.pressed="#5B2617";link.font=19;
   var art=p.Add("image","Escultura",580,139,612,580);art.data=Raster(Artwork(1));art.layer="Forma · Horizonte";
   Label(p,"Legenda","FIG. 01    /    HORIZONTE",844,710,275,32,14,ink).align="right";
   p.Adapt(2);p.mobileHeight=818;
   int[,] coords={{18,10,350,54},{18,64,351,36},{20,105,350,2},{19,130,350,32},{15,171,360,148},{18,328,355,72},{20,421,230,46},{27,481,333,295},{90,778,250,26}};
   for(int i=0;i<coords.GetLength(0);i++){var q=p.items[i];q.mobile=new Box{x=coords[i,0],y=coords[i,1],w=coords[i,2],h=coords[i,3]};q.mobileFont=new int[]{30,12,1,13,51,17,16,12,12}[i];}
  }else{
   p.Add("rect","Capa",0,0,345,560).bg="#262043";
   var image=p.Add("image","Forma",8,100,334,347);image.data=Raster(Artwork(2));
   Label(p,"Marca","◈   PRISMA",29,27,270,45,21,"#D3CDFD",true);
   Label(p,"Legenda","01    /    TEMPERATURA",30,485,257,42,13,"#BBB4EA",true);
   Label(p,"Unidades","CELSIUS      →      FAHRENHEIT",393,63,443,36,14,"#AFA2FF",true);
   Label(p,"Título","Temperatura",389,105,456,80,51,"#FAF8FF",true);
   var input=p.Add("field","Graus Celsius",393,213,430,87);input.color="#E6E1FA";input.hint="25";input.font=20;
   var b=p.Add("button","Converter   →",395,327,428,55);b.bg="#C9BEFF";b.hover="#DDD9FF";b.pressed="#A391EF";b.radius=12;b.color="#151225";b.font=18;
   var output=p.Add("out","Resultado em °F",395,408,428,78);output.bg="#24213D";output.color="#D8D1FF";output.font=20;
   b.from=input.id;b.to=output.id;b.op=b.graph[1].key="cf";
  }
  return p;
 }
 void HideHome(){
  if(welcome!=null){shell.Children.Remove(welcome);welcome=null;}
  workspace.Visibility=Visibility.Visible;Title=P.name+(saved==last?"":"  •")+" — Synapse Studio 3.2";
 }
 public void Home(){
  if(welcome!=null)return;
  Title="Synapse Studio 3.2 — Início";StopAudio();workspace.Visibility=Visibility.Collapsed;
  var dock=new DockPanel{Margin=new Thickness(22,12,22,16)};
  welcome=UI.Frame(dock,"#141517",0);shell.Children.Add(welcome);
  var top=new DockPanel{Height=53};
  top.Children.Add(UI.Row(Brand(32),UI.T("Synapse Studio",17,UI.Ink,true),Small("3.2",Amber)));
  var sub=UI.T("WINDOWS   /   EDIÇÃO NATIVA",11,UI.Muted);sub.HorizontalAlignment=HorizontalAlignment.Right;top.Children.Add(sub);DockPanel.SetDock(top,Dock.Top);dock.Children.Add(top);
  var side=new StackPanel{Width=194,Margin=new Thickness(0,20,22,0)};
  side.Children.Add(ActionKey("plus","Novo projeto",NewProject,"Ctrl+N",false,true));
  side.Children.Add(ActionKey("folder","Abrir projeto",OpenFile,"Ctrl+O"));
  side.Children.Add(Rule());side.Children.Add(Small("ÁREA DE TRABALHO"));
  if(hasDocument)side.Children.Add(ActionKey("ui","Voltar ao editor",HideHome));
  side.Children.Add(ActionKey("book","Atalhos e controles",Help));
  side.Children.Add(ActionKey("gear","Ferramentas",()=>{if(!hasDocument)Blank(false);HideHome();page=3;Redraw();}));
  foreach(var b in side.Children.OfType<Button>()){b.HorizontalContentAlignment=HorizontalAlignment.Left;b.Height=38;}
  DockPanel.SetDock(side,Dock.Left);dock.Children.Add(side);
  var body=new StackPanel{Margin=new Thickness(12,13,14,8)};
  dock.Children.Add(UI.Scroll(body));
  var hero=new Border{Height=205,CornerRadius=new CornerRadius(12),Background=new ImageBrush(Artwork(0)){Stretch=Stretch.UniformToFill,AlignmentX=AlignmentX.Center}};
  body.Children.Add(hero);
  var heroText=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(30,0,0,0)};
  heroText.Children.Add(UI.T("S Y N A P S E     /     S T U D I O",12,Amber,true));
  heroText.Children.Add(UI.T("O que vamos criar?",34,UI.Ink,true));
  var buttons=UI.Row(ActionKey("monitor","Aplicativo",()=>Blank(false),"",false,true),ActionKey("html","Site",()=>Blank(true),"",false,true));
  buttons.Margin=new Thickness(3,14,0,0);heroText.Children.Add(buttons);hero.Child=heroText;
  body.Children.Add(new Border{Height=19});body.Children.Add(UI.T("Comece com um modelo",18,UI.Ink,true));
  var cards=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Margin=new Thickness(0,9,0,0)};body.Children.Add(cards);
  foreach(var q in new[]{Showcase(true),Showcase(false),ControlPad(),Project.Example(1)}){
   var tile=new StackPanel();var thumb=new Viewbox{Child=new Viewer(q,true).Surface,Stretch=Stretch.Uniform};
   tile.Children.Add(new Border{Background=UI.C(q.background),Height=152,Child=thumb,Padding=new Thickness(7),CornerRadius=new CornerRadius(6)});
   tile.Children.Add(UI.T(q.name,14,UI.Ink,true));
   tile.Children.Add(UI.T(q.target=="site"?"Site  ·  Portfólio":q.name.StartsWith("Prisma")?"Aplicativo  ·  Conversor":q.name.StartsWith("Pulso")?"Controles  ·  Eventos":"Lógica  ·  Condição",12,UI.Muted));
   var b=UI.B("",()=>StartProject(q));b.Background=UI.C(UI.Panel);b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Content=tile;b.Padding=new Thickness(8);b.Margin=new Thickness(4);
   cards.Children.Add(b);
  }
  body.Children.Add(new Border{Height=16});body.Children.Add(UI.T("Recentes",17,UI.Ink,true));
  var paths=Recent().ToArray();
  foreach(var file in paths){var b=ActionKey("folder",Path.GetFileNameWithoutExtension(file),()=>LoadPath(file),file);b.HorizontalContentAlignment=HorizontalAlignment.Left;body.Children.Add(b);}
  if(paths.Length==0)body.Children.Add(UI.T("Os projetos abertos ou salvos neste computador aparecerão aqui.",13,UI.Muted));
 }
 void Help(){
  MessageBox.Show("V    Selecionar     /     H    Mão     /     T    Texto     /     R    Retângulo     /     O    Elipse\n\nArraste no fundo para selecionar. Shift inclui outras camadas.\nDuplo clique no texto para editar. Espaço + arraste para navegar.\nRoda para zoom no cursor. F enquadra a prancheta e Tab oculta painéis.\nCtrl+D duplica, Ctrl+G agrupa e Ctrl+Shift+G desagrupa.\nSetas movem 1 px, Shift + setas movem 10 px. Alt ignora encaixes.\nCtrl+K abre comandos. F5 executa a prévia.\n\nEm Sinapses, clique no pino de saída e depois no de entrada.\nClique no fio para remover a ligação. Arraste o fundo para navegar.\nShift + arraste seleciona. Clique direito insere nós. F enquadra o fluxo.","Synapse Studio   /   Atalhos");
 }
 bool hasDocument=false;
 void StartProject(Project q){Reset(q,"");}
 void Blank(bool site){StartProject(new Project{target=site?"site":"app",name=site?"Site sem título":"Aplicativo sem título",width=site?1440:960,height=site?1024:640,background=site?"#FAFAF8":"#212328"});}
 void LoadPath(string path){
  Stash();int open=tabs.FindIndex(t=>string.Equals(t.File,path,StringComparison.OrdinalIgnoreCase));if(open>=0){Switch(open);return;}var text=File.ReadAllText(path);var q=Project.Parse(text);Reset(q,text.Contains("\"width\"")?path:"");Remember(path);
 }
}
}
