using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Data;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using Microsoft.Win32;
namespace Synapse {
public partial class Studio {
 string databasePath,exampleDb,dbTable,dbQuery="",dbElapsed="",dbError;
 bool executing;
 Database.Result schema,cols,rows;
 const string schemaSql="SELECT name, type FROM sqlite_master WHERE type IN ('table','view') AND name NOT LIKE 'sqlite_%' ORDER BY name";
 static string Ident(string s){return "\""+s.Replace("\"","\"\"")+"\"";}
 void ExampleDb(){
  if(exampleDb==null){
   var path=Path.Combine(Scratch(),"catalogo.sqlite");
   using(var db=new Database(path)){
    db.Query("CREATE TABLE produtos (id INTEGER PRIMARY KEY, nome TEXT NOT NULL, categoria TEXT, estoque INTEGER, preco REAL)");
    db.Query("INSERT INTO produtos VALUES (1,'Suporte de fone','Mesa',14,34.9),(2,'Cubo infinito','Brinquedos',8,19.0),(3,'Organizador de cabos','Mesa',26,12.5),(4,'Suporte duplo','Controle',11,39.9),(5,'Porta-controles','Controle',5,49.0),(6,'Base para celular','Mesa',21,24.9)");
    db.Query("CREATE TABLE pedidos (id INTEGER PRIMARY KEY, produto INTEGER, unidades INTEGER)");
    db.Query("INSERT INTO pedidos VALUES (1,2,3),(2,1,1),(3,5,2)");
    db.Query("CREATE VIEW disponiveis AS SELECT nome, estoque FROM produtos WHERE estoque > 10");
   }
   exampleDb=path;
  }
  LoadDatabase(exampleDb,"produtos");
 }
 void LoadDatabase(string path,string preferred=null){
  if(executing)return;
  using(var db=new Database(path)){
   var listing=db.Read(schemaSql);databasePath=path;schema=listing;dbError=null;rows=null;cols=null;dbTable=null;dbElapsed="";
   dbQuery=schemaSql;
   string name=preferred??listing.rows.Select(r=>r[0]).FirstOrDefault();
   if(name!=null)ReadTable(name);else dbQuery="CREATE TABLE itens (id INTEGER PRIMARY KEY, nome TEXT NOT NULL)";
  }
 }
 void ReadTable(string table){
  using(var db=new Database(databasePath)){
   var timer=Stopwatch.StartNew();
   db.Query("PRAGMA query_only=ON");
   cols=db.Read("PRAGMA table_info("+Ident(table)+")");
   dbTable=table;dbQuery="SELECT * FROM "+Ident(table)+" LIMIT 500";
   rows=db.Read(dbQuery);dbElapsed=timer.ElapsedMilliseconds+" ms";dbError=null;
  }
 }
 async void RunQuery(){
  if(executing||string.IsNullOrWhiteSpace(dbQuery))return;
  var sql=dbQuery;var path=databasePath;
  if(MessageBox.Show("Executar a primeira instrução neste banco?\n"+path+"\n\n"+sql,"SQLite · alterações podem ser permanentes",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
  executing=true;dbError=null;rows=null;Redraw();
  try{
   var timer=Stopwatch.StartNew();
   var data=await Task.Run(()=>{using(var db=new Database(path)){var result=db.Read(sql);var list=db.Read(schemaSql);return Tuple.Create(result,list);}});
   rows=data.Item1;schema=data.Item2;dbElapsed=timer.ElapsedMilliseconds+" ms";
   if(dbTable!=null&&!schema.rows.Any(t=>t[0]==dbTable))dbTable=null;
   cols=null;if(dbTable!=null)using(var db=new Database(path))cols=db.Read("PRAGMA table_info("+Ident(dbTable)+")");
   Log("SQLite · "+dbElapsed+" · "+(rows.columns.Count>0?rows.rows.Count+" linhas":rows.ToString()));
  }catch(Exception ex){dbError=ex.Message;Log(dbError);}finally{executing=false;if(page==4)Redraw();}
 }
 static string Csv(Database.Result data){
  Func<string,string> quote=value=>{
   var t=value??"";double number;
   if(t.Length>0&&"=+-@\t\r\n".Contains(t[0])&&!double.TryParse(t,out number))t="'"+t;
   return "\""+t.Replace("\"","\"\"")+"\"";
  };
  return string.Join("\r\n",new[]{data.columns.ToArray()}.Concat(data.rows).Select(line=>string.Join(";",line.Select(quote))));
 }
 static DataGrid ResultGrid(Database.Result data){
  var g=new DataGrid{IsReadOnly=true,CanUserAddRows=false,AutoGenerateColumns=false,HeadersVisibility=DataGridHeadersVisibility.Column,SelectionUnit=DataGridSelectionUnit.CellOrRowHeader,
   GridLinesVisibility=DataGridGridLinesVisibility.Horizontal,HorizontalGridLinesBrush=UI.C(UI.Edge),Background=UI.C(UI.Base),BorderThickness=new Thickness(0),
   RowBackground=UI.C(UI.Panel),AlternatingRowBackground=UI.C("#17171A"),Foreground=UI.C(UI.Ink),RowHeight=31,ColumnHeaderHeight=32,EnableColumnVirtualization=data.columns.Count>32};
  var h=new Style(typeof(DataGridColumnHeader));h.Setters.Add(new Setter(Control.BackgroundProperty,UI.C("#1E1E22")));h.Setters.Add(new Setter(Control.ForegroundProperty,UI.C("#CBD3DF")));h.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(10,4,6,4)));g.ColumnHeaderStyle=h;
  var style=new Style(typeof(TextBlock));style.Setters.Add(new Setter(FrameworkElement.MarginProperty,new Thickness(9,5,5,3)));style.Setters.Add(new Setter(TextBlock.TextTrimmingProperty,TextTrimming.CharacterEllipsis));
  for(int i=0;i<data.columns.Count;i++){
   var col=new DataGridTextColumn{Header=data.columns[i],CanUserSort=false,Binding=new Binding("["+i+"]"){Mode=BindingMode.OneWay,TargetNullValue="NULL"},ElementStyle=style};
   col.MinWidth=data.columns[i]=="id"?52:data.columns[i]=="nome"?213:105;col.Width=new DataGridLength(col.MinWidth);g.Columns.Add(col);
  }
  g.SizeChanged+=(s,e)=>{
   if(g.Columns.Count==0||e.NewSize.Width<100)return;
   double remainder=Math.Max(0,e.NewSize.Width-24-g.Columns.Sum(c=>c.MinWidth));
   foreach(var c in g.Columns)c.Width=new DataGridLength(c.MinWidth+remainder/g.Columns.Count);
  };
  g.ItemsSource=data.rows;return g;
 }
 void DataDesk(Grid panel){
  if(databasePath==null)ExampleDb();
  bool sample=databasePath==exampleDb;
  var open=ActionKey("folder","Abrir SQLite",()=>{if(executing)return;var path=FilePick("SQLite|*.sqlite;*.sqlite3;*.db");if(path!=null){LoadDatabase(path);Redraw();}});
  tools.Children.Add(open);
  tools.Children.Add(ActionKey("new","Novo banco",()=>{
   if(executing)return;
   var save=new SaveFileDialog{Filter="SQLite|*.sqlite",FileName="dados.sqlite"};
   if(save.ShowDialog()!=true)return;
   if(File.Exists(save.FileName))throw new Exception("Escolha um novo arquivo.");
   using(var db=new Database(save.FileName))db.Query("PRAGMA user_version=1");
   LoadDatabase(save.FileName);Redraw();
  }));
  tools.Children.Add(Rule(true));tools.Children.Add(Small(sample?"EXEMPLO TEMPORÁRIO":Path.GetFileName(databasePath),sample?Amber:UI.Mint));
  Head(left,"EXPLORADOR");
  left.Children.Add(Side("database","Catálogo de exemplo",()=>{if(!executing){ExampleDb();Redraw();}},sample));
  left.Children.Add(Hint(sample?"Dados fictícios. Esta cópia é descartada ao fechar o Studio.":Path.GetFileName(databasePath)));
  var filter=UI.Input("");filter.ToolTip="Filtrar tabelas e visões";left.Children.Add(Searchable(filter,"Buscar tabela"));var listing=new StackPanel();left.Children.Add(listing);
  Action refresh=()=>{
   listing.Children.Clear();
   foreach(var kind in new[]{"table","view"}){
    var names=schema.rows.Where(q=>q[1]==kind&&q[0].IndexOf(filter.Text,StringComparison.OrdinalIgnoreCase)>=0).Select(q=>q[0]).ToList();
    if(names.Count==0)continue;
    Head(listing,(kind=="table"?"TABELAS":"VISÕES")+"   "+names.Count);
    foreach(var name in names)listing.Children.Add(Side(kind=="table"?"grid":"eye",name,()=>{if(!executing){ReadTable(name);Redraw();}},dbTable==name));
   }
  };filter.TextChanged+=(s,e)=>refresh();refresh();
  var root=Rows(0,-1);panel.Children.Add(root);
  var query=UI.Input(dbQuery);query.FontFamily=UI.Code;query.FontSize=14;query.Foreground=UI.C("#FFE3A0");query.Height=85;
  query.AcceptsReturn=true;query.TextWrapping=TextWrapping.Wrap;query.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;query.VerticalContentAlignment=VerticalAlignment.Top;
  query.TextChanged+=(s,e)=>dbQuery=query.Text;query.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Enter&&Keyboard.Modifiers.HasFlag(ModifierKeys.Control)){e.Handled=true;RunQuery();}};
  var run=ActionKey("play",executing?"Executando…":"Executar",RunQuery,"Ctrl + Enter",false,true);run.IsEnabled=!executing;
  Place(root,Card(Titled("Editor SQL",query,UI.Row(Small("Ctrl + Enter"),run))),0,0);
  var csv=ActionKey("export","CSV",()=>{var d=new SaveFileDialog{Filter="Arquivo CSV|*.csv",FileName="consulta.csv"};if(d.ShowDialog()==true)File.WriteAllText(d.FileName,Csv(rows),new UTF8Encoding(true));});
  csv.IsEnabled=rows!=null&&rows.columns.Count>0;
  UIElement output;
  if(rows!=null&&rows.columns.Count>0)output=ResultGrid(rows);
  else output=Hint(dbError??(executing?"Executando consulta…":rows==null?"Banco vazio. Execute o comando acima para criar a primeira tabela.":rows.ToString()),dbError==null?UI.Mint:"#FF9595");
  var label=rows==null?"":rows.rows.Count+" linhas"+(rows.limited?" · limitado":"")+"    "+dbElapsed;
  Place(root,Card(Titled("Resultado",output,UI.Row(Small(label,UI.Mint),csv))),1,0);
  Head(right,"ESTRUTURA");right.Children.Add(UI.T(dbTable??"Sem tabela",15,UI.Ink,true));
  if(cols!=null)foreach(var field in cols.rows){
   var line=new DockPanel{Height=32};var t=Mono(field[2],11,field[5]=="0"?UI.Muted:Amber);DockPanel.SetDock(t,Dock.Right);line.Children.Add(t);line.Children.Add(UI.T((field[5]!="0"?"◆  ":"")+field[1],12));right.Children.Add(LineBox(line,UI.Panel));
  }
  Head(right,"CONSULTAS RÁPIDAS");
  if(dbTable!=null){
   right.Children.Add(Side("grid","Exibir registros",()=>{if(!executing){ReadTable(dbTable);Redraw();}}));
   right.Children.Add(Side("code","Contar linhas",()=>query.Text="SELECT COUNT(*) AS total FROM "+Ident(dbTable)));
  }
  right.Children.Add(Side("plus","Modelo de tabela",()=>query.Text="CREATE TABLE itens (id INTEGER PRIMARY KEY, nome TEXT NOT NULL)"));
  right.Children.Add(Hint("Execute uma instrução por vez. A grade mostra até 500 linhas. O CSV usa apenas a prévia."));
  status.Text="   SQLite   /   "+(sample?"Catálogo temporário":databasePath)+"     ·     "+SizeLabel(new FileInfo(databasePath).Length);
 }
}
}
