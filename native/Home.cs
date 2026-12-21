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
  workspace.Visibility=Visibility.Visible;Title=P.name+(saved==last?"":"  •")+" — Synapse Studio "+UI.Version;
 }
 // Dois modelos que mostram o fio com tipos: áudio de ponta a ponta e texto virando lista.
 static Item Flow(Project p,Item b,params string[] ops){
  b.graph=new List<Node>{new Node(1,"from",ops.Length>0?3:2,40,90),new Node(2,"to",0,40+252*(ops.Length+1),90)};
  for(int i=0;i<ops.Length;i++){
   var q=ops[i].Split(new[]{'='},2);b.graph.Add(new Node(3+i,q[0],i+1<ops.Length?4+i:2,40+252*(i+1),90){arg=q.Length>1?q[1]:""});
  }
  b.op=ops.Length>0?b.graph[2].key:"";return b;
 }
 public static Project VoiceLab(){
  var p=new Project{name="Tratador de voz",width=880,height=560,background="#17121C"};
  p.Add("rect","Faixa",0,0,880,6).bg="#E07BFF";
  Label(p,"Marca","TRATADOR DE VOZ",56,44,400,28,13,"#D9A6F2",true);
  Label(p,"Título","Deixe sua gravação limpa.",54,72,760,62,36,"#FFF8FF",true);
  var f=p.Add("file","Escolher ou soltar um WAV",56,160,768,64);f.color="#F0E6F5";f.bg="#231B2B";f.radius=12;f.font=16;
  var a=p.Add("button","Tratar e ouvir",56,248,376,54);a.bg="#E07BFF";a.color="#1B0F21";a.radius=12;a.font=16;a.from=f.id;
  var c=p.Add("button","Salvar cópia tratada",448,248,376,54);c.bg="#3A2C46";c.color="#F6E8FC";c.radius=12;c.font=16;c.from=f.id;
  var o=p.Add("out","O áudio tratado aparece aqui",56,328,768,112);o.bg="#231B2B";o.color="#E9B8FF";o.radius=12;a.to=o.id;
  var s=p.Add("out","Arquivo salvo",56,458,768,56);s.bg="#1F1826";s.color="#CFC0D8";s.radius=12;s.font=15;c.to=s.id;
  Flow(p,a,"wav","lowcut","squeeze","peak=-1");Flow(p,c,"wav","lowcut","squeeze","peak=-1","savewav=voz-tratada.wav");return p;
 }
 public static Project ListLab(){
  var p=new Project{name="Lista organizada",width=880,height=560,background="#0F1720"};
  Label(p,"Marca","LISTA ORGANIZADA",56,44,400,28,13,"#8FBBFF",true);
  Label(p,"Título","Cole a bagunça, leve em ordem.",54,72,770,62,36,"#F6FAFF",true);
  var f=p.Add("multiline","Um item por linha",56,158,376,290);f.color="#C5D6EC";f.font=16;
  var b=p.Add("button","Organizar",56,466,376,52);b.bg="#7FB0FF";b.color="#0B1420";b.radius=12;b.font=16;b.from=f.id;b.@event="input";
  var o=p.Add("out","A lista em ordem, sem repetidos",448,184,376,264);o.bg="#17222F";o.color="#DCE9FA";o.radius=12;b.to=o.id;
  var n=p.Add("button","Contar",448,466,120,52);n.bg="#22344A";n.color="#DCE9FA";n.radius=12;n.from=f.id;n.@event="input";
  var t=p.Add("out","Total",584,466,240,52);t.bg="#17222F";t.color="#8FBBFF";t.radius=12;t.font=16;n.to=t.id;
  Flow(p,b,"split=","unique","sort");Flow(p,n,"split=","unique","size","join= itens diferentes");return p;
 }
 static Button ActionCard(string icon,string title,string text,Action go,bool solid=false){
  var b=UI.B("",go);b.Background=UI.C("#17171A");b.BorderBrush=UI.C(Line);b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Padding=new Thickness(14);b.Margin=new Thickness(5);
  var chip=new Border{Width=42,Height=42,CornerRadius=new CornerRadius(10),Background=solid?(Brush)UI.Glow():UI.C("#26262C"),Child=Glyph(icon,solid?Night:Amber,20)};
  var words=new StackPanel{Margin=new Thickness(12,0,0,0),VerticalAlignment=VerticalAlignment.Center};var t=UI.T(title,14,UI.Ink,true);t.Margin=new Thickness(0);var d=UI.T(text,12,UI.Muted);d.Margin=new Thickness(0,3,0,0);words.Children.Add(t);words.Children.Add(d);
  var row=new DockPanel();row.Children.Add(chip);row.Children.Add(words);b.Content=row;
  b.MouseEnter+=(s,e)=>b.Background=UI.C(Lift);b.MouseLeave+=(s,e)=>b.Background=UI.C("#17171A");return b;
 }
 static TextBlock Eyebrow(string text){var t=UI.T(text,11.5,UI.Muted,true);t.Margin=new Thickness(6,26,0,8);return t;}
 public void Home(){
  if(welcome!=null)return;
  CloseModal();Title="Synapse Studio "+UI.Version;StopAudio();workspace.Visibility=Visibility.Collapsed;
  var stack=new Grid();welcome=new Border{Background=UI.C(Night),Child=stack};shell.Children.Add(welcome);
  var glow=new RadialGradientBrush{Center=new Point(.12,0),GradientOrigin=new Point(.12,0),RadiusX=.75,RadiusY=.8};glow.GradientStops.Add(new GradientStop(Color.FromArgb(52,255,180,40),0));glow.GradientStops.Add(new GradientStop(Color.FromArgb(0,255,180,40),1));
  stack.Children.Add(new Border{Background=glow,IsHitTestVisible=false});
  var body=new StackPanel{MaxWidth=1120,Margin=new Thickness(30,30,30,34)};stack.Children.Add(UI.Scroll(body));
  var hero=new Grid{Height=224};body.Children.Add(hero);
  var fade=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,0)};fade.GradientStops.Add(new GradientStop(Colors.Transparent,.18));fade.GradientStops.Add(new GradientStop(Colors.Black,.6));
  hero.Children.Add(new Border{CornerRadius=new CornerRadius(14),Background=new ImageBrush(Artwork(0)){Stretch=Stretch.UniformToFill,AlignmentX=AlignmentX.Right},OpacityMask=fade});
  var intro=new StackPanel{VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Left,MaxWidth=590,Margin=new Thickness(3,0,0,0)};hero.Children.Add(intro);
  var name=new TextBlock{FontSize=46,FontWeight=FontWeights.Bold,Foreground=UI.C(UI.Ink)};name.Inlines.Add(new System.Windows.Documents.Run("Synapse "));name.Inlines.Add(new System.Windows.Documents.Run("Studio"){Foreground=UI.Glow()});
  var badge=new Border{Child=UI.T("v"+UI.Version,11.5,Amber,true),BorderBrush=UI.C(Ring),BorderThickness=new Thickness(1),Background=UI.C(Tint),CornerRadius=new CornerRadius(6),VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(14,10,0,0)};
  var logo=Brand(58);logo.Margin=new Thickness(0,0,14,0);intro.Children.Add(UI.Row(logo,name,badge));
  var lead=UI.T("Desenhe a tela, ligue as Sinapses e exporte o programa pronto. Textos, listas, tabelas, arquivos e áudio correm pelo mesmo fio.",15,"#C9CAD0");lead.TextWrapping=TextWrapping.Wrap;lead.LineHeight=23;lead.Margin=new Thickness(3,14,0,0);intro.Children.Add(lead);
  var acts=new System.Windows.Controls.Primitives.UniformGrid{Columns=4,Margin=new Thickness(-5,12,-5,0)};body.Children.Add(acts);
  acts.Children.Add(ActionCard("monitor","Novo aplicativo","Windows, 960 × 640",()=>Blank(false),true));acts.Children.Add(ActionCard("html","Novo site","Página de 1440 px",()=>Blank(true)));
  acts.Children.Add(ActionCard("folder","Abrir projeto","Um arquivo .synapse",OpenFile));
  acts.Children.Add(hasDocument?ActionCard("undo","Voltar ao editor",P.name,HideHome):ActionCard("gear","Ferramentas","Servidor, banco e áudio",()=>{Blank(false);HideHome();page=3;Redraw();}));
  var paths=Recent().ToArray();
  if(paths.Length>0){
   body.Children.Add(Eyebrow("RECENTES"));var recent=new System.Windows.Controls.Primitives.UniformGrid{Columns=3,Margin=new Thickness(-1,0,-1,0)};body.Children.Add(recent);
   foreach(var file in paths){
    var b=ActionKey("","",()=>LoadPath(file),file);b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Height=50;b.Margin=new Thickness(4,2,4,2);b.BorderBrush=UI.C(Line);
    var words=new StackPanel{Margin=new Thickness(9,0,0,0),VerticalAlignment=VerticalAlignment.Center};var t=UI.T(Path.GetFileNameWithoutExtension(file),13,UI.Ink,true);t.Margin=new Thickness(0);var d=UI.T(Path.GetDirectoryName(file),11,Fade);d.Margin=new Thickness(0,2,0,0);words.Children.Add(t);words.Children.Add(d);
    var row=new DockPanel();var i=Glyph("ui",Amber,18);i.Margin=new Thickness(6,0,0,0);row.Children.Add(i);row.Children.Add(words);b.Content=row;recent.Children.Add(b);
   }
  }
  body.Children.Add(Eyebrow("MODELOS PARA ABRIR E MEXER"));
  var cards=new System.Windows.Controls.Primitives.UniformGrid{Columns=3,Margin=new Thickness(-5,0,-5,0)};body.Children.Add(cards);
  var notes=new[]{"Abre um WAV, corta os graves, comprime e salva a cópia.","Cola um texto e recebe a lista em ordem, sem repetidos.","Página responsiva com arte, tipografia e link.","Celsius em Fahrenheit com um clique.","Controle deslizante que muda a tela na hora.","Dois caminhos: aprovado ou recuperação."};int at=0;
  foreach(var q in new[]{VoiceLab(),ListLab(),Showcase(true),Showcase(false),ControlPad(),Project.Example(1)}){
   var tile=new StackPanel();var thumb=new Viewbox{Child=new Viewer(q,true).Surface,Stretch=Stretch.Uniform,IsHitTestVisible=false};
   var pic=new Grid{Height=186,ClipToBounds=true};pic.Children.Add(new Border{Background=UI.C(q.background),Child=thumb,CornerRadius=new CornerRadius(8,8,0,0)});
   var kind=UI.T(q.target=="site"?"SITE":"APP",10,Amber,true);kind.Margin=new Thickness(7,3,7,3);pic.Children.Add(new Border{Child=kind,Background=new SolidColorBrush(Color.FromArgb(225,16,16,18)),BorderBrush=UI.C(Ring),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(5),HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(10,10,0,0)});
   tile.Children.Add(pic);
   var t=UI.T(q.name,14.5,UI.Ink,true);t.Margin=new Thickness(13,12,10,0);tile.Children.Add(t);
   var d=UI.T(notes[at++],12.5,UI.Muted);d.TextWrapping=TextWrapping.Wrap;d.Margin=new Thickness(13,4,12,13);d.MinHeight=34;tile.Children.Add(d);
   var b=UI.B("",()=>StartProject(q));b.Background=UI.C(UI.Panel);b.BorderBrush=UI.C(Line);b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Content=tile;b.Padding=new Thickness(0);b.Margin=new Thickness(5);
   b.MouseEnter+=(s,e)=>b.Background=UI.C(Lift);b.MouseLeave+=(s,e)=>b.Background=UI.C(UI.Panel);cards.Children.Add(b);
  }
 }
 void Help(){
  var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Margin=new Thickness(14,4,14,16)};
  var sets=new[]{
   "PRANCHETA|V;Selecionar|H;Mão|T;Texto|R;Retângulo|O;Elipse|Espaço + arraste;Navegar|Roda;Zoom no cursor|Setas;Mover 1 px|Shift + setas;Mover 10 px|Alt + arraste;Ignorar encaixe",
   "SINAPSES|Puxar um pino;Ligar em outro nó|Soltar no vazio;Criar o próximo nó|Clique no fio;Desligar|Clique direito;Inserir operação|Shift + arraste;Selecionar vários|Shift + F;Enquadrar seleção|Esc;Cancelar",
   "EDITAR|Ctrl D;Duplicar|Ctrl G;Agrupar|Ctrl Shift G;Desagrupar|Ctrl Z;Desfazer|Ctrl Y;Refazer|Del;Excluir",
   "PROJETO|F5;Executar|Ctrl K;Buscar comandos|Ctrl S;Salvar|Ctrl N;Novo projeto|Ctrl O;Abrir|F;Enquadrar|Tab;Ocultar painéis"};
  foreach(var set in sets){
   var parts=set.Split('|');var col=new StackPanel{Margin=new Thickness(6,0,18,0)};Head(col,parts[0]);
   foreach(var line in parts.Skip(1)){var kv=line.Split(';');var row=new DockPanel{Height=27};var cap=KeyCap(kv[0]);DockPanel.SetDock(cap,Dock.Right);row.Children.Add(cap);row.Children.Add(UI.T(kv[1],12.5));col.Children.Add(row);}
   grid.Children.Add(col);
  }
  Modal("Atalhos",grid,680);
 }
 bool hasDocument=false;
 void StartProject(Project q){Reset(q,"");}
 void Blank(bool site){StartProject(new Project{target=site?"site":"app",name=site?"Site sem título":"Aplicativo sem título",width=site?1440:960,height=site?1024:640,background=site?"#FAFAF8":"#212328"});}
 void LoadPath(string path){
  Stash();int open=tabs.FindIndex(t=>string.Equals(t.File,path,StringComparison.OrdinalIgnoreCase));if(open>=0){Switch(open);return;}var text=File.ReadAllText(path);var q=Project.Parse(text);Reset(q,text.Contains("\"width\"")?path:"");Remember(path);
 }
}
}
