using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace Synapse {
public class Box { public double x,y,w=360,h=52;
 public Box Copy(){return (Box)MemberwiseClone();}
 public double Right(){return x+w;} public double Bottom(){return y+h;} }
public class Node {
 public int id,next,other,target; public int? @ref;
 public string key,arg="",memo="";
 public double x,y;
 public Node(){}
 public Node(int i,string op,int to,double a,double b){id=i;key=op;next=to;x=a;y=b;}
}
public class Fn { public string name; public List<Node> steps=new List<Node>(); }
public class Item {
 public int id,from,to;
 public string kind,label="",hint="",op="upper",color,bg,border,family,hotkey,@event,data;
 public double? font,radius,tabletFont,mobileFont;
 public double Font(int v){return (v==2?mobileFont:v==1?tabletFont:null)??font??(kind=="title"?28:16);}
 public Box layout,tablet,mobile;
 public string layer="",group="",align="left",href="";
 public bool locked,hidden,bold,italic;
 public string hover,pressed,shadow="none";
 public string options="Opção A\nOpção B\nOpção C";
 public double value=0;
 public double stroke=1;
 public double opacity=1;
 public Box Pos(int variant){return variant==1?(tablet??layout):variant==2?(mobile??layout):layout;}
 public void Put(int variant,Box a){if(variant==1)tablet=a;else if(variant==2)mobile=a;else layout=a;}
 public List<Node> graph;
 public void Init(){
  if(kind=="button"&&graph==null)graph=new List<Node>{new Node(1,"from",2,32,70),new Node(2,op,3,280,70),new Node(3,"to",0,530,70)};
 }
}
public class Project {
 public int version=3,width=800,height=0,tabletHeight=0,mobileHeight=0;
 public string target="app",description="";
 public int W(int v){return v==1?768:v==2?390:width;}
 public int H(int v){return v==1?tabletHeight:v==2?mobileHeight:height;}
 public void Height(int v,int h){if(v==1)tabletHeight=h;else if(v==2)mobileHeight=h;else height=h;}
 public void Adapt(int variant){
  if(variant==0)return;
  double k=(double)W(variant)/width;
  foreach(var c in items)if((variant==1?c.tablet:c.mobile)==null){
   if(variant==1)c.tabletFont=Math.Max(10,Math.Round(c.Font(0)*k));else c.mobileFont=Math.Max(10,Math.Round(c.Font(0)*k));
   Box b=c.layout.Copy();b.x=Math.Round(b.x*k);b.y=Math.Round(b.y*k);b.w=Math.Max(2,Math.Round(b.w*k));b.h=Math.Max(2,Math.Round(b.h*k));c.Put(variant,b);
  }
  if(H(variant)==0)Height(variant,Math.Max(180,(int)Math.Ceiling(height*k)));
 }
 public string name="Meu aplicativo",background="#171A21";
 public bool free=true;
 public List<Item> items=new List<Item>();
 public List<Fn> functions=new List<Fn>();
 public static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=16000000,RecursionLimit=40};}
 public string Save(){return Json().Serialize(this);}
 public static Project Parse(string text){
  var p=Json().Deserialize<Project>(text);
  if(p==null||p.version<1||p.version>3||p.items==null||p.items.Count>500||p.functions==null||p.functions.Count>50)throw new Exception("Formato de projeto inválido.");
  if(p.width<180||p.width>8192||new[]{p.height,p.tabletHeight,p.mobileHeight}.Any(x=>x<0||x>64000))throw new Exception("Prancheta inválida.");
  var ids=new HashSet<int>();double y=32;
  foreach(var c in p.items){
   if(c==null||c.kind==null||c.id<1||!ids.Add(c.id))throw new Exception("Componente inválido ou duplicado.");
   if(c.layout==null||!p.free)c.layout=new Box{x=40,y=y,w=720,h=c.kind=="field"?80:54};
   c.group=c.group??"";c.layer=c.layer??"";
   foreach(var box in new[]{c.layout,c.tablet,c.mobile})if(box!=null&&!(box.x>=-50000&&box.x<=50000&&box.y>=-50000&&box.y<=100000&&box.w>=2&&box.w<=32000&&box.h>=2&&box.h<=64000))throw new Exception("Geometria inválida.");
   var a=c.layout;
   if(!(c.opacity>=0&&c.opacity<=1&&c.stroke>=0&&c.stroke<=80))throw new Exception("Dimensões inválidas.");
   y+=a.h+16;c.label=c.label??"";c.Init();
   if(c.graph!=null&&(c.graph.Count>64||c.graph.Any(n=>n==null||n.key==null||n.id<1||!(Math.Abs(n.x)<=1000000&&Math.Abs(n.y)<=1000000))||c.graph.Select(n=>n.id).Distinct().Count()!=c.graph.Count))throw new Exception("Grafo inválido.");
  }
  if(p.functions.Any(f=>f==null||f.steps==null||f.steps.Count>32||f.steps.Any(n=>n==null)))throw new Exception("Função inválida.");
  if(p.height==0)p.height=Math.Max(500,(int)Math.Min(64000,Math.Ceiling(p.items.Select(c=>c.layout.Bottom()+36).DefaultIfEmpty().Max())));
  p.version=3;p.free=true;return p;
 }
 public Item Find(int id){return items.Find(x=>x.id==id);}
 public Item Add(string kind,string label,double x,double y,double w,double h){
  var c=new Item{id=items.Select(t=>t.id).DefaultIfEmpty().Max()+1,kind=kind,label=label,layout=new Box{x=x,y=y,w=w,h=h}};
  if(kind=="button")c.align="center";c.Init();items.Add(c);return c;
 }
 public static Project Example(int mode){
  var p=new Project();if(mode==3)return p;
  bool grade=mode==1,site=mode==2;
  p.name=grade?"Resultado da prova":site?"Estúdio Aurora":"Conversor de temperatura";
  var title=p.Add("title",p.name,56,48,688,64);title.font=30;
  p.Add("text",site?"Desenho, cor e identidade visual.":grade?"Informe uma nota entre 0 e 10.":"Converta graus Celsius em Fahrenheit.",56,112,688,48).color="#AFB6C5";
  if(site){p.Add("text","Projetos  /  Sobre  /  Contato",56,208,688,80).bg="#303646";return p;}
  var field=p.Add("field",grade?"Nota":"Temperatura em °C",56,192,400,80);
  field.hint=grade?"7":"25";
  var b=p.Add("button",grade?"Consultar":"Converter",480,216,264,56);
  b.from=field.id;b.to=p.Add("out","Resultado",56,312,688,88).id;
  b.op=b.graph[1].key=grade?"if":"cf";
  if(grade){
   b.graph[1].arg="6";b.graph[1].next=4;b.graph[1].other=5;
   b.graph.Add(new Node(4,"join",3,530,18){arg=" · Aprovado"});
   b.graph.Add(new Node(5,"join",3,530,204){arg=" · Recuperação"});
   b.graph[2].x=778;
  }
  return p;
 }
}
public class Engine {
 public static bool Input(Item i){return i!=null&&new[]{"field","multiline","select","slider","check"}.Contains(i.kind);}
 public static bool Output(Item i){return i!=null&&(i.kind=="out"||i.kind=="progress");}
 public static bool Effect(string key){return key=="settext"||key=="setcolor"||key=="show"||key=="alpha";}
 public static bool Accepts(string op,Item i){return i!=null&&(op!="settext"||new[]{"text","title","out","link","button"}.Contains(i.kind));}
 public Action<Node,string> Change;
 public static string[] Options(Item c){return (c.options??"").Replace("\r","").Split('\n').Take(100).ToArray();}
 public static double Percent(double value){return Math.Min(100,Math.Max(0,value));}
 public static string Initial(Item c){return c.kind=="slider"?F(Percent(c.value)):c.kind=="select"?Options(c).First():c.kind=="check"?(c.value==0?"0":"1"):"";}

 public static readonly Dictionary<string,string> Ops=new Dictionary<string,string>{
 {"settext","Definir texto"},{"setcolor","Cor de fundo"},{"show","Visibilidade"},{"alpha","Opacidade"},{"round","Arredondar"},{"abs","Valor absoluto"},
 {"cf","°C → °F"},{"fc","°F → °C"},{"plus","Somar"},{"minus","Subtrair"},{"times","Multiplicar"},{"divide","Dividir"},{"if","Se ≥ / Senão"},{"join","Adicionar texto"},{"trim","Remover espaços"},{"upper","Maiúsculas"},{"lower","Minúsculas"},{"count","Contar caracteres"},{"repeat","Repetir texto"},{"set","Guardar variável"},{"get","Ler variável"},{"call","Chamar função"},{"url","Codificar URL"},{"sonar","Sonar · Absorção"},{"db","Endereço MySQL"},{"bars","Código 128C"},{"hash","Arquivo · SHA-256"},{"read","Arquivo · Ler UTF-8"}};
 public readonly Project P;
 readonly Dictionary<string,string> globals=new Dictionary<string,string>();
 public Action<Node> Trace;
 public Engine(Project p){P=p;}
 public static double Num(string s){
  double v;
  if(!double.TryParse((s??"").Trim().Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out v)||double.IsInfinity(v)||double.IsNaN(v))throw new Exception("Digite um número válido.");
  return v;
 }
 public static string F(double n){if(double.IsInfinity(n)||double.IsNaN(n))throw new Exception("Resultado fora do limite.");return n.ToString("0.########",CultureInfo.InvariantCulture);}
 public static bool EndsBars(Item b){return b.graph.Any(n=>n.key=="bars");}
 public void Check(){
  if(P.items.Count==0)throw new Exception("Adicione componentes.");
  foreach(var c in P.items){
   if(!new[]{"title","text","field","button","out","file","image","table","chart","tabs","rect","ellipse","link","panel","multiline","select","slider","check","progress","line"}.Contains(c.kind))throw new Exception("Componente não disponível no desktop: "+c.kind);
   if(c.kind!="button")continue;
   var src=P.Find(c.from);var dst=P.Find(c.to);
   if(src==null||!(Input(src)||src.kind=="file")||!Output(dst))throw new Exception(c.label+" · conecte um campo e uma saída.");
   var first=c.graph.SingleOrDefault(x=>x.key=="from");
   if(first==null||c.graph.Count(x=>x.key=="to")!=1)throw new Exception("Entrada ou saída ausente.");
   var seen=new HashSet<int>();var active=new HashSet<int>();
   Action<int,bool> visit=null;
   visit=(id,file)=>{
    var n=c.graph.Find(t=>t.id==id);
    if(n==null||n.key=="from"||active.Contains(id))throw new Exception(c.label+" · fio ausente ou ciclo.");
    if(file!=(n.key=="hash"||n.key=="read"))throw new Exception("Entrada de arquivo incompatível.");
    if(!seen.Add(id)||n.key=="to")return;
    if(!Ops.ContainsKey(n.key))throw new Exception("Operação indisponível: "+n.key);
    if(n.@ref>0&&!P.items.Any(x=>x.id==n.@ref&&Input(x)))throw new Exception("Segundo campo ausente.");
    if(Effect(n.key)&&!Accepts(n.key,P.Find(n.target)))throw new Exception("Escolha a camada do nó #"+n.id);
    if(n.key=="bars"&&dst.kind=="progress")throw new Exception("Use uma saída de texto para o código de barras.");
    if(n.key=="call"&&!P.functions.Any(f=>f.name==n.arg))throw new Exception("Função ausente: "+n.arg);
    if(n.key=="bars"&&!c.graph.Any(x=>x.key=="to"&&x.id==n.next))throw new Exception("Conecte o código de barras diretamente à saída.");
    active.Add(id);visit(n.next,false);
    if(n.key=="if"){if(n.other==n.next)throw new Exception("Separe os caminhos da condição.");visit(n.other,false);}
    active.Remove(id);
   };
   visit(first.next,src.kind=="file");
   if(seen.Count+1!=c.graph.Count)throw new Exception("Há nós desconectados.");
  }
 }
 public bool ShowBars;
 public string Run(Item b,Dictionary<int,string> fields){
  var local=new Dictionary<string,string>();var v=fields[b.from];ShowBars=false;
  var n=b.graph.First(x=>x.key=="from");
  for(int i=0;i<66;i++){
   if(Trace!=null)Trace(n);
   if(n.key=="to")return v;
   int next=n.next;string arg=n.@ref>0?fields[n.@ref.Value]:n.arg??"";
   if(n.key=="if"){if(Num(v)<Num(arg))next=n.other;}
   else if(Effect(n.key)){
    string val=string.IsNullOrEmpty(arg)?v:arg;
    if(n.key=="setcolor"&&!System.Text.RegularExpressions.Regex.IsMatch(val,"^#[0-9A-Fa-f]{6}$"))throw new Exception("Use uma cor #RRGGBB.");
    if(n.key=="show"||n.key=="alpha")Num(val);
    if(Change!=null)Change(n,val);
   }
   else if(n.key=="call"){
    foreach(var step in P.functions.First(f=>f.name==arg).steps){
     if(!new[]{"trim","upper","lower","count","url","plus","minus","times","divide","join","repeat"}.Contains(step.key))throw new Exception("Operação de função inválida.");
     v=Apply(step.key,v,step.arg??"",local);
    }
   }else if(n.key=="read"||n.key=="hash"){
    if(n!=b.graph.First(x=>x.id==b.graph.First(y=>y.key=="from").next)||P.Find(b.from).kind!="file"||!File.Exists(v))throw new Exception("Selecione um arquivo.");
    if(n.key=="read"){if(new FileInfo(v).Length>2000000)throw new Exception("Limite de 2 MB.");v=File.ReadAllText(v);}
    else using(var h=System.Security.Cryptography.SHA256.Create())using(var s=File.OpenRead(v))v=BitConverter.ToString(h.ComputeHash(s)).Replace("-","").ToLowerInvariant();
   }else if(n.key!="from")v=Apply(n.key,v,arg,local);
   n=b.graph.First(x=>x.id==next);
  }
  throw new Exception("Limite do grafo.");
 }
 string Apply(string op,string v,string a,Dictionary<string,string> local){
  var vars=a.StartsWith("@")?globals:local;
  if(v.Length>2000000)throw new Exception("Texto muito longo.");
  switch(op){
   case "round":return F(Math.Floor(Num(v)+.5));case "abs":return F(Math.Abs(Num(v)));
   case "plus":return F(Num(v)+Num(a));case "minus":return F(Num(v)-Num(a));
   case "times":return F(Num(v)*Num(a));case "divide":if(Num(a)==0)throw new Exception("Divisão por zero.");return F(Num(v)/Num(a));
   case "cf":return F(Num(v)*1.8+32)+" °F";case "fc":return F((Num(v)-32)/1.8)+" °C";
   case "upper":return v.ToUpperInvariant();case "lower":return v.ToLowerInvariant();case "trim":return v.Trim();
   case "count":return new StringInfo(v).LengthInTextElements.ToString();case "join":return v+a;case "url":return Uri.EscapeDataString(v);
   case "set":vars[a]=v;return v;case "get":return vars[a];
   case "repeat":int k=int.Parse(a);if(k<1||k>100||v.Length*k>1000000)throw new Exception("Repetição fora do limite.");return string.Concat(Enumerable.Repeat(v,k));
   case "db":int port=int.Parse(v);if(port<1024||port>65535)throw new Exception("Porta inválida.");return "mysql://127.0.0.1:"+port+"/";
   case "sonar":var d=v.Split(new[]{' ',';'},StringSplitOptions.RemoveEmptyEntries).Select(Num).ToArray();
    if(d.Length!=4||d.Any(x=>x<=0))throw new Exception("RT60, comprimento, largura, altura.");
    var volume=d[1]*d[2]*d[3];var area=2*(d[1]*d[2]+d[1]*d[3]+d[2]*d[3]);
    return F(volume)+" m³ · "+F(area)+" m² · α ≈ "+F(Math.Round(Math.Min(1,.161*volume/(d[0]*area)),3));
   case "bars":Bars(v);ShowBars=true;return v;
   default:throw new Exception("Operação inválida: "+op);
  }
 }
 public static string Bars(string v){
  if(v.Length==0||v.Length>80||v.Length%2!=0||v.Any(ch=>ch<'0'||ch>'9'))throw new Exception("Digite uma quantidade par de dígitos.");
  var table="212222 222122 222221 121223 121322 131222 122213 122312 132212 221213 221312 231212 112232 122132 122231 113222 123122 123221 223211 221132 221231 213212 223112 312131 311222 321122 321221 312212 322112 322211 212123 212321 232121 111323 131123 131321 112313 132113 132311 211313 231113 231311 112133 112331 132131 113123 113321 133121 313121 211331 231131 213113 213311 213131 311123 311321 331121 312113 312311 332111 314111 221411 431111 111224 111422 121124 121421 141122 141221 112214 112412 122114 122411 142112 142211 241211 221114 413111 241112 134111 111242 121142 121241 114212 124112 124211 411212 421112 421211 212141 214121 412121 111143 111341 131141 114113 114311 411113 411311 113141 114131 311141 411131 211412 211214 211232 2331112".Split(' ');
  var widths=table[105];int sum=105;
  for(int i=0;i<v.Length;i+=2){int val=int.Parse(v.Substring(i,2));sum+=val*(i/2+1);widths+=table[val];}
  return widths+table[sum%103]+table[106];
 }
}
}
