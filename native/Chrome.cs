using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Linq;
using System.IO;
namespace Synapse {
public partial class Studio {
 // Path geometry adapted from Rune's src/ed-base.js. Keep the original 24-unit coordinate space.
 static readonly Dictionary<string,string> glyphs=new Dictionary<string,string>{
  {"pause","M8 5v14M16 5v14"},{"stop","M5 5h14v14H5z"},{"refresh","M4 12a8 8 0 1 0 2-5M3 3v6h6"},{"unlock","M5 11h14v10H5zM8 11V7a4 4 0 0 1 8 0"},
  {"folder","M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"},
  {"save","M5 3h11l4 4v12a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V5a2 2 0 0 1 1-2z M8 3v5h7V3M8 21v-7h8v7"},
  {"play","M7 4.5v15l12-7.5z"},
  {"plus","M12 5v14M5 12h14"},
  {"minus","M5 12h14"},
  {"eye","M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7S2 12 2 12z M9 12 a3 3 0 1 0 6 0 a3 3 0 1 0 -6 0"},
  {"eyeoff","M3 3l18 18M10.6 5.1A10 10 0 0 1 12 5c6.5 0 10 7 10 7a17 17 0 0 1-3.2 4.2M6.6 6.6C3.9 8.4 2 12 2 12s3.5 7 10 7a9.6 9.6 0 0 0 5.4-1.6M9.9 9.9a3 3 0 0 0 4.2 4.2"},
  {"trash","M4 7h16M10 11v6M14 11v6M6 7l1 12a2 2 0 0 0 2 2h6a2 2 0 0 0 2-2l1-12M9 7V4h6v3"},
  {"copy","M9 9 h11 v11 h-11 Z M5 15V6a2 2 0 0 1 2-2h8"},
  {"undo","M9 14 4 9l5-5 M4 9h10a6 6 0 0 1 0 12h-3"},
  {"redo","m15 14 5-5-5-5 M20 9H10a6 6 0 0 0 0 12h3"},
  {"layers","M12 3l9 5-9 5-9-5z M3 12.5l9 5 9-5 M3 17l9 5 9-5"},
  {"audio","M9 18V6l11-2v12 M3 18 a3 3 0 1 0 6 0 a3 3 0 1 0 -6 0 M14 16 a3 3 0 1 0 6 0 a3 3 0 1 0 -6 0"},
  {"text","M5 7V4h14v3M12 4v16M9 20h6"},
  {"rect","M4 6 h16 v12 h-16 Z"},
  {"ellipse","M3 12 a9 6.5 0 1 0 18 0 a9 6.5 0 1 0 -18 0"},
  {"image","M3 4 h18 v16 h-18 Z M7 10 a2 2 0 1 0 4 0 a2 2 0 1 0 -4 0 M21 16l-5-5-9 9"},
  {"btn","M3 7 h18 v10 h-18 Z M9 12h6"},
  {"ui","M3 4 h18 v16 h-18 Z M7 9h6M7 13h10M7 17h4"},
  {"home","M3 11 12 3l9 8v9a1 1 0 0 1-1 1h-5v-6H9v6H4a1 1 0 0 1-1-1z"},
  {"search","M4 11 a7 7 0 1 0 14 0 a7 7 0 1 0 -14 0 M16 16l5 5"},
  {"export","M12 15V3M7 8l5-5 5 5 M5 14v5a2 2 0 0 0 2 2h10a2 2 0 0 0 2-2v-5"},
  {"import","M12 3v12M7 10l5 5 5-5 M5 15v4a2 2 0 0 0 2 2h10a2 2 0 0 0 2-2v-4"},
  {"cursor","M5 3.5l13.5 7.2-5.9 1.7-2.4 5.9z M12.6 12.4l5 5"},
  {"focus","M3 8V5a2 2 0 0 1 2-2h3M16 3h3a2 2 0 0 1 2 2v3M21 16v3a2 2 0 0 1-2 2h-3M8 21H5a2 2 0 0 1-2-2v-3 M9 12 a3 3 0 1 0 6 0 a3 3 0 1 0 -6 0"},
  {"grid","M3 3 h18 v18 h-18 Z M3 9h18M3 15h18M9 3v18M15 3v18"},
  {"gear","M9 12 a3 3 0 1 0 6 0 a3 3 0 1 0 -6 0 M12 2v3M12 19v3M4.9 4.9l2.1 2.1M17 17l2.1 2.1M2 12h3M19 12h3M4.9 19.1 7 17M17 7l2.1-2.1"},
  {"code","M8 7l-5 5 5 5M16 7l5 5-5 5M14 4l-4 16"},
  {"html","M4 3h16l-1.5 16L12 21l-6.5-2z M15.5 8h-7l.4 4h6.2l-.4 4-2.7.8-2.7-.8"},
  {"rune","M7 3v18M7 4l10 5-10 5M7 13l10 7"},
  {"link","M10 14a4 4 0 0 0 5.7 0l3-3a4 4 0 0 0-5.7-5.7l-1 1M14 10a4 4 0 0 0-5.7 0l-3 3a4 4 0 0 0 5.7 5.7l1-1"},
  {"lock","M5 11 h14 v10 h-14 Z M8 11V7a4 4 0 0 1 8 0v4"},
  {"book","M4 19.5V5a2 2 0 0 1 2-2h14v16H6.5A2.5 2.5 0 0 0 4 21.5z M8 7h8M8 11h6"},
  {"new","M14 3H6a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V9z M14 3v6h6M12 12v6M9 15h6"},
  {"x","M6 6l12 12M18 6 6 18"},
  {"move","M12 2v20M2 12h20M9 5l3-3 3 3M9 19l3 3 3-3M5 9l-3 3 3 3M19 9l3 3-3 3"},
  {"dots","M3.8 12 a1.2 1.2 0 1 0 2.4 0 a1.2 1.2 0 1 0 -2.4 0 M10.8 12 a1.2 1.2 0 1 0 2.4 0 a1.2 1.2 0 1 0 -2.4 0 M17.8 12 a1.2 1.2 0 1 0 2.4 0 a1.2 1.2 0 1 0 -2.4 0"},
  {"vars","M6 4c-2 4-2 12 0 16M18 4c2 4 2 12 0 16M9 9l6 6M15 9l-6 6"},
  {"cam","M2 7 h14 v11 h-14 Z M16 11l6-3v9l-6-3"},
  {"cube","M12 2 3 7v10l9 5 9-5V7z M3 7l9 5 9-5M12 12v10"},
  {"sparkle","M12 3v4M12 17v4M3 12h4M17 12h4M6 6l2.5 2.5M15.5 15.5 18 18M6 18l2.5-2.5M15.5 8.5 18 6"},
  {"shape","M3 8.5 a5.5 5.5 0 1 0 11 0 a5.5 5.5 0 1 0 -11 0 M11 11 h10 v10 h-10 Z"},
  {"check","M5 12.5l4.5 4.5L19 7.5"},
  {"monitor","M3 4 H21 V17 H3 Z M12 17 V21 M8 21 H16"},
  {"tablet","M4 2 H20 V22 H4 Z M11 19 H13"},
  {"phone","M6 2 H18 V22 H6 Z M11 19 H13"},
  {"hand","M7 13V6a1.5 1.5 0 0 1 3 0V12 M10 7V4a1.5 1.5 0 0 1 3 0V12 M13 7V6a1.5 1.5 0 0 1 3 0V12 M16 10a1.5 1.5 0 0 1 3 0v5q0 7 -7 7q-4 0 -6 -4l-3 -5q-1 -3 2 -2l2 2"},
  {"database","M3 6a9 4 0 1 0 18 0a9 4 0 1 0 -18 0 M3 6v12a9 4 0 0 0 18 0V6 M3 12a9 4 0 0 0 18 0"},
  {"server","M3 3 H21 V10 H3 Z M3 14 H21 V21 H3 Z M6 6H8 M6 17H8"},
  {"magnet","M4 4h5v10a3 3 0 0 0 6 0V4h5v10a8 8 0 0 1 -16 0Z M4 9h5 M15 9h5"},
  {"bolt","M13 2L4 14H11L10 22L20 9H13Z"},
  {"out","M4 3H20V21H4Z M8 8H16 M8 12H15 M8 16H12"},
  {"panel","M2 3H22V21H2Z M7 3V21 M17 3V21"},
  {"chart","M3 20H21 M6 16V11 M12 16V4 M18 16V8"},
  {"l","M4 3V21 M8 7H20 M8 12H15 M8 17H18"},
  {"r","M20 3V21 M4 7H16 M8 12H16 M6 17H16"},
  {"cx","M12 2V22 M3 7H21 M6 16H18"},
  {"t","M3 4H21 M7 8V20 M12 8V15 M17 8V18"},
  {"b","M3 20H21 M7 4V16 M12 8V16 M17 6V16"},
  {"cy","M2 12H22 M7 3V21 M16 6V18"},
  {"flip","M3 6H21 M3 18H21 M12 9V15 M10 11L12 9L14 11 M10 13L12 15L14 13"},
  {"group","M2 2H22V22H2Z M6 6H14V14H6Z M10 14V18H18V10H14"},
  {"up","M5 15L12 8L19 15"},
  {"down","M5 9L12 16L19 9"},
  {"palette","M3 12a9 9 0 1 0 18 0a9 9 0 1 0 -18 0 M3 12H21 M12 3V21"}
 };
 const string Line="#35373A",Fade="#8F949D",Slate="#24262A",Night="#151618",Amber="#FFBD31",Tint="#473921";
 public static FrameworkElement Glyph(string key,string color=UI.Ink,int size=16){
  var canvas=new Canvas{Width=24,Height=24};
  var path=new System.Windows.Shapes.Path{Data=Geometry.Parse(glyphs.ContainsKey(key)?glyphs[key]:glyphs["rect"]),Stroke=UI.C(color),StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round,StrokeThickness=1.65};
  if(key=="play")path.Fill=path.Stroke;
  canvas.Children.Add(path);return new Viewbox{Child=canvas,Width=size,Height=size,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
 }
 public static string Symbol(string key){
  switch(key){case "slider":return "minus";case "progress":return "btn";case "select":return "down";case "line":return "minus";case "multiline":case "field":return "ui";case "title":case "text":return "text";case "button":return "btn";case "table":return "grid";case "tabs":return "layers";case "file":return "folder";default:return key;}
 }
 static Button ActionKey(string icon,string label,Action fn,string help="",bool on=false,bool solid=false,int size=16){
  var b=UI.B("",fn);string ink=solid?Night:on?Amber:"#D3D6DD";
  b.Background=solid?UI.C(Amber):on?UI.C(Tint):(Brush)Brushes.Transparent;
  b.Foreground=UI.C(ink);b.Margin=new Thickness(1);b.Padding=new Thickness(6,4,6,4);b.MinHeight=26;
  var row=UI.Row();if(icon!="")row.Children.Add(Glyph(icon,ink,size));
  if(label!=""){var t=UI.T(label,12,ink,solid||on);t.Margin=new Thickness(icon==""?1:6,0,1,0);row.Children.Add(t);}
  b.Content=row;if(help!="")b.ToolTip=help;
  b.MouseEnter+=(s,e)=>{if(!solid&&!on)b.Background=UI.C("#36393F");};
  b.MouseLeave+=(s,e)=>{if(!solid&&!on)b.Background=Brushes.Transparent;};
  return b;
 }
 static Border Rule(bool vertical=false){
  var r=new Border{Background=UI.C(Line)};if(vertical){r.Width=1;r.Height=18;r.Margin=new Thickness(6,0,6,0);}else{r.Height=1;r.Margin=new Thickness(0,7,0,7);}return r;
 }
 static Border LineBox(UIElement inner,string bg,int pad=0){
  var r=UI.Frame(inner,bg,pad);r.BorderBrush=UI.C(Line);r.BorderThickness=new Thickness(0,0,0,1);return r;
 }
 static TextBlock Small(string name,string color=UI.Muted){
  var label=UI.T(name,11,color,true);label.Margin=new Thickness(7,5,5,5);return label;
 }
 static ScrollViewer Strip(Panel p){
  var sv=UI.Scroll(p,true);sv.VerticalScrollBarVisibility=ScrollBarVisibility.Disabled;sv.VerticalContentAlignment=VerticalAlignment.Center;return sv;
 }
 static Image Brand(int w){
  return new Image{Source=BitmapFrame.Create(new Uri(Path.Combine(Root,"synapse.ico"))).Decoder.Frames.Last(),Width=w,Height=w,Margin=new Thickness(5,0,5,0)};
 }
 Grid workspace=new Grid(),shell=new Grid();
 Grid center=new Grid();
 StackPanel rail=new StackPanel(),dockBar=UI.Row(),palette=UI.Row(),heads=UI.Row(),documents=UI.Row();
 Border dockBody=new Border(),stageHost=new Border(),railHost=new Border();
 ScrollViewer leftView,rightView;
 int dockMode=0;
 string[] sections={"Design","Sinapses","Site","Servidor","Banco","Áudio","Scripts"};
 string[] sectionIcons={"ui","rune","html","server","database","audio","code"};
 bool zen=false;
 class Document {
  public Project Data;
  public string File,Snapshot,Written;
  public double Zoom,Left,Top;
  public int Layout,Section,Picked;
  public bool Fit;
  public Stack<string> Undo,Redo;
 }
 readonly List<Document> tabs=new List<Document>();
 int tab;
 void Stash(){
  if(!hasDocument||tabs.Count==0)return;
  tabs[tab]=new Document{Data=P,File=filename,Snapshot=last,Written=saved,Zoom=zoom,Left=ox,Top=oy,Layout=variant,Section=page,Picked=selected,Fit=autoFit,Undo=undo,Redo=redo};
 }
 void Switch(int index){
  Keyboard.ClearFocus();if(preview!=null)preview.Close();Stash();
  tab=index;var doc=tabs[tab];P=doc.Data;filename=doc.File;last=doc.Snapshot;saved=doc.Written;
  zoom=doc.Zoom;ox=doc.Left;oy=doc.Top;autoFit=doc.Fit;variant=doc.Layout;page=doc.Section;
  undo=doc.Undo;redo=doc.Redo;selected=doc.Picked;selection.Clear();pending=null;mode="cursor";frameGraph=true;
  hasDocument=true;HideHome();Redraw();
 }
 void DocumentTabs(){
  Stash();documents.Children.Clear();documents.Children.Add(ActionKey("home","",Home,"Início"));documents.Children.Add(Rule(true));
  for(int i=0;i<tabs.Count;i++){
   int id=i;var t=tabs[i];if(t.Data==null)continue;
   var text=t.Data.name??"";if(text.Length>32)text=text.Substring(0,31)+"…";
   var b=ActionKey(t.Data.target=="site"?"html":"monitor",text+(t.Written==t.Snapshot?"":"  •"),()=>Switch(id),t.Data.name,id==tab);
   documents.Children.Add(b);
   if(id==tab)documents.Children.Add(ActionKey("x","",CloseCurrent,"Fechar aba   Ctrl+W",false,false,12));
  }
  documents.Children.Add(ActionKey("plus","",NewProject,"Novo projeto"));
 }
 void CloseCurrent(){
  if(!CanLeave())return;
  tabs.RemoveAt(tab);hasDocument=false;
  if(tabs.Count==0){Home();return;}
  Switch(Math.Min(tab,tabs.Count-1));
 }
 bool CloseAll(){
  if(!hasDocument)return true;
  Keyboard.ClearFocus();Stash();
  for(int i=0;i<tabs.Count;i++)if(tabs[i].Written!=tabs[i].Snapshot){Switch(i);if(!CanLeave())return false;}
  return true;
 }
 void Menu(Button anchor,params string[] keys){
  var pop=new Popup{PlacementTarget=anchor,Placement=PlacementMode.Bottom,StaysOpen=false,AllowsTransparency=true};
  var menu=new StackPanel{MinWidth=200};
  foreach(string key in keys){
   if(key=="-"){menu.Children.Add(Rule());continue;}
   var b=ActionKey("",key,()=>{pop.IsOpen=false;commands[key]();});b.HorizontalContentAlignment=HorizontalAlignment.Left;menu.Children.Add(b);
  }
  pop.Child=new Border{Background=UI.C(Slate),Child=menu,Padding=new Thickness(6),CornerRadius=new CornerRadius(6),BorderBrush=UI.C("#494C51"),BorderThickness=new Thickness(1)};
  pop.IsOpen=true;
 }
 Button MenuButton(string name,params string[] actions){
  Button b=null;b=ActionKey("",name,()=>Menu(b,actions));return b;
 }
 void BuildChrome(){
  Content=shell;shell.Children.Add(workspace);
  UseLayoutRounding=true;SnapsToDevicePixels=true;TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
  foreach(int size in new[]{218,4,-1,4,266})workspace.ColumnDefinitions.Add(new ColumnDefinition{Width=size<0?new GridLength(1,GridUnitType.Star):new GridLength(size),MinWidth=size<0?398:size==4?4:160});
  foreach(int size in new[]{48,35,-1,24})workspace.RowDefinitions.Add(new RowDefinition{Height=size<0?new GridLength(1,GridUnitType.Star):new GridLength(size)});
  var head=new DockPanel();
  Button home=ActionKey("","",Home,"Início");home.Content=UI.Row(Brand(28),UI.T("Synapse",15,UI.Ink,true));
  var leftMenu=UI.Row(home,Rule(true),
    MenuButton("Arquivo","Novo projeto","Abrir arquivo","Salvar","Salvar como","-","Exportar Windows","Exportar site","Exportar Android"),
    MenuButton("Editar","Desfazer","Refazer","-","Copiar","Colar","Duplicar","Excluir","Agrupar","Desagrupar"),
    MenuButton("Exibir","Enquadrar","Zoom 100%","Grade","Guias","Ocultar painéis","Biblioteca","Moldes","Console"),
    MenuButton("Ferramentas","Servidor","Banco","Áudio","Scripts"),ActionKey("search","",Palette,"Pesquisar comandos   Ctrl+K"));
  var actions=UI.Row(ActionKey("undo","",()=>Travel(undo,redo),"Desfazer   Ctrl+Z"),ActionKey("redo","",()=>Travel(redo,undo),"Refazer   Ctrl+Y"),ActionKey("save","",()=>Save(false),"Salvar   Ctrl+S"),Rule(true),ActionKey("export","Exportar",Exports),ActionKey("play","Executar",Play,"Prévia   F5",false,true));
  DockPanel.SetDock(actions,Dock.Right);head.Children.Add(actions);head.Children.Add(leftMenu);projectName.TextAlignment=TextAlignment.Center;head.Children.Add(projectName);
  Place(workspace,LineBox(head,UI.Panel,6),0,0,5);
  Place(workspace,LineBox(Strip(documents),Night,1),1,0,5);
  leftView=UI.Scroll(left);rightView=UI.Scroll(right);
  var l=new DockPanel();DockPanel.SetDock(heads,Dock.Top);l.Children.Add(heads);l.Children.Add(leftView);
  Place(workspace,UI.Frame(l,UI.Panel,6),2,0);
  Place(workspace,UI.Frame(rightView,UI.Panel,9),2,4);
  foreach(int col in new[]{1,3})Place(workspace,new GridSplitter{HorizontalAlignment=HorizontalAlignment.Stretch,ResizeDirection=GridResizeDirection.Columns,Background=UI.C("#101112")},2,col);
  foreach(int size in new[]{37,36,-1,4,118})center.RowDefinitions.Add(new RowDefinition{Height=size<0?new GridLength(1,GridUnitType.Star):new GridLength(size),MinHeight=size<0?200:size==118?34:0});
  Place(workspace,center,2,2);Place(center,LineBox(Strip(nav),UI.Panel,2),0,0);Place(center,LineBox(Strip(tools),Slate,2),1,0);
  var main=new DockPanel();var railView=UI.Scroll(rail);railView.VerticalScrollBarVisibility=ScrollBarVisibility.Hidden;railHost=UI.Frame(railView,UI.Panel,3);railHost.Width=44;DockPanel.SetDock(railHost,Dock.Left);main.Children.Add(railHost);main.Children.Add(stageHost);Place(center,main,2,0);
  viewport.Background=UI.Dots();viewport.Padding=new Thickness(10);
  Place(center,new GridSplitter{HorizontalAlignment=HorizontalAlignment.Stretch,ResizeDirection=GridResizeDirection.Rows,Background=UI.C("#0C0D0F")},3,0);
  var dock=new DockPanel();dockBar.Height=31;DockPanel.SetDock(dockBar,Dock.Top);dock.Children.Add(dockBar);dock.Children.Add(dockBody);
  Place(center,UI.Frame(dock,UI.Panel,1),4,0);Place(workspace,UI.Frame(status,Night,0),3,0,5);
  console.IsReadOnly=true;console.FontFamily=new FontFamily("Consolas");console.FontSize=12;console.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;console.HorizontalScrollBarVisibility=ScrollBarVisibility.Auto;
 }
 double lw=218,rw=266,dh=118;
 void FocusMode(){
  if(!zen){lw=workspace.ColumnDefinitions[0].ActualWidth;rw=workspace.ColumnDefinitions[4].ActualWidth;dh=center.RowDefinitions[4].ActualHeight;}
  zen=!zen;
  foreach(int col in new[]{0,4}){var def=workspace.ColumnDefinitions[col];def.MinWidth=zen?0:160;def.Width=new GridLength(zen?0:col==0?lw:rw);}
  center.RowDefinitions[4].MinHeight=zen?0:34;center.RowDefinitions[4].Height=new GridLength(zen?0:dh);
 }
 void DockMode(int mode){
  dockBar.Children.Clear();dockBody.Child=null;
  if(page>=3||page==1){LogDock();return;}
  dockMode=mode;
  dockBar.Children.Add(ActionKey("layers","Biblioteca",()=>DockMode(0),"",mode==0));
  dockBar.Children.Add(ActionKey("image","Recursos",()=>DockMode(1),"",mode==1));
  dockBar.Children.Add(ActionKey("code","Console",()=>DockMode(2),"",mode==2));
  dockBar.Children.Add(Rule(true));
  dockBar.Children.Add(ActionKey("cube","Moldes",()=>DockMode(3),"Conjuntos reutilizáveis",mode==3));
  if(mode==2){dockBar.Children.Add(ActionKey("trash","Limpar",()=>console.Clear()));dockBody.Child=console;return;}
  var grid=new WrapPanel{Margin=new Thickness(4)};
  dockBody.Child=UI.Scroll(grid);
  if(mode==3){
   grid.Children.Add(ActionKey("save","Salvar seleção",SavePart,"Salvar como .synpart",false,true));
   grid.Children.Add(ActionKey("import","Inserir molde",LoadPart,"Carregar .synpart"));
   grid.Children.Add(ActionKey("plus","Formulário",InsertForm,"Criar grupo editável"));
   grid.Children.Add(ActionKey("plus","Pulso · Controles",()=>InsertPart(ControlPad()),"Painel interativo"));
   return;
  }
  if(mode==0){
   foreach(var k in Types){
    var b=ActionKey(Symbol(k.Key),k.Value,()=>Add(k.Key),"Adicionar "+k.Value,false,false,15);
    b.Background=UI.C(Slate);b.Width=101;b.HorizontalContentAlignment=HorizontalAlignment.Left;b.Height=32;
    string kind=k.Key;
    b.PreviewMouseMove+=(s,e)=>{if(e.LeftButton==MouseButtonState.Pressed&&b.IsPressed){b.ReleaseMouseCapture();DragDrop.DoDragDrop(b,new DataObject("synapse.component",kind),DragDropEffects.Copy);}};
    grid.Children.Add(b);
   }
  }else{
   dockBar.Children.Add(ActionKey("import","Importar",ImportImage));
   foreach(var i in P.items.Where(i=>!string.IsNullOrEmpty(i.data))){
    var b=ActionKey("","",()=>{page=DesignPage;Pick(i.id);Fit();},i.layer);
    b.Content=new Image{Source=UI.ImageFrom(i.data),Height=48,Width=88,Stretch=Stretch.UniformToFill};grid.Children.Add(b);
   }
   if(grid.Children.Count==0)grid.Children.Add(UI.T("Importe imagens PNG ou JPEG para a prancheta.",12,UI.Muted));
  }
 }
}
}
