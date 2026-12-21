using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Collections.Concurrent;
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
 // As duas chegam na thread que executa. Quem desenha a tela precisa voltar para ela.
 public Action<Node,string> Change;
 public Action<Item,Node,Val> Trace;
 public Func<string,string,string> SaveAs;
 public static string[] Options(Item c){return (c.options??"").Replace("\r","").Split('\n').Take(100).ToArray();}
 public static double Percent(double value){return Math.Min(100,Math.Max(0,value));}
 public static string Initial(Item c){return c.kind=="slider"?F(Percent(c.value)):c.kind=="select"?Options(c).First():c.kind=="check"?(c.value==0?"0":"1"):"";}

 public static readonly Dictionary<string,string> Ops=Op.All.ToDictionary(o=>o.key,o=>o.name);
 public readonly Project P;
 readonly ConcurrentDictionary<string,Val> globals=new ConcurrentDictionary<string,Val>();
 public Engine(Project p){P=p;}
 public static bool Branch(Node n){var o=Op.Get(n.key);return o!=null&&o.branch;}
 public static bool Heavy(Item b){return b.graph!=null&&b.graph.Any(n=>{var o=Op.Get(n.key);return o!=null&&o.slow;});}
 public static Kind Source(Item i){return i==null?Kind.Any:i.kind=="file"?Kind.File:i.kind=="slider"||i.kind=="check"?Kind.Number:Kind.Text;}
 public static Kind Wants(Item b,Node n,Project p){
  if(n.key=="from")return Kind.Any;
  if(n.key=="to"){var d=p.Find(b.to);return d!=null&&d.kind=="progress"?Kind.Number:Kind.Any;}
  var o=Op.Get(n.key);return o==null?Kind.Any:o.from;
 }
 // Tipo que sai de cada nó. Aceita grafos incompletos, porque o editor pergunta enquanto se desenha.
 public Dictionary<int,Kind> Types(Item b){Dictionary<int,Kind> arriving;return Types(b,out arriving);}
 public Dictionary<int,Kind> Types(Item b,out Dictionary<int,Kind> arriving){
  var made=new Dictionary<int,Kind>();var came=new Dictionary<int,Kind>();var open=new HashSet<int>();
  Func<Node,Kind> give=null,take=null;
  take=n=>{
   Kind k;if(came.TryGetValue(n.id,out k))return k;
   var kinds=b.graph.Where(x=>x.next==n.id||Branch(x)&&x.other==n.id).Select(give).Distinct().ToList();
   return came[n.id]=kinds.Count==1?kinds[0]:Kind.Any;
  };
  give=n=>{
   Kind k;if(made.TryGetValue(n.id,out k))return k;
   if(!open.Add(n.id))return Kind.Any;
   var o=Op.Get(n.key);
   if(n.key=="from")k=Source(P.Find(b.from));
   else if(n.key=="get"&&!(n.arg??"").StartsWith("@")){
    var kinds=b.graph.Where(x=>x.key=="set"&&x.arg==n.arg).Select(take).Distinct().ToList();k=kinds.Count==1?kinds[0]:Kind.Any;
   }else k=o==null?Kind.Any:o.same?take(n):o.to;
   open.Remove(n.id);return made[n.id]=k;
  };
  foreach(var n in b.graph){give(n);take(n);}
  arriving=came;return made;
 }
 public static string Title(Node n){return n.key=="from"?"Entrada":n.key=="to"?"Saída":Ops.ContainsKey(n.key)?Ops[n.key]:n.key;}
 public static string Mismatch(Kind has,Node n,Kind wants){return "\""+Title(n)+"\" espera "+Kinds.Name(wants).ToLowerInvariant()+", mas está recebendo "+Kinds.Name(has).ToLowerInvariant()+".";}
 public static bool TryNum(string s,out double v){
  return double.TryParse((s??"").Trim().Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out v)&&!double.IsInfinity(v)&&!double.IsNaN(v);
 }
 public static double Num(string s){double v;if(!TryNum(s,out v))throw new Exception("Digite um número válido.");return v;}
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
   Action<int> visit=null;
   visit=id=>{
    var n=c.graph.Find(t=>t.id==id);
    if(n==null||n.key=="from"||active.Contains(id))throw new Exception(c.label+" · fio ausente ou ciclo.");
    if(!seen.Add(id)||n.key=="to")return;
    if(!Ops.ContainsKey(n.key))throw new Exception("Operação indisponível: "+n.key);
    if(n.@ref>0&&!P.items.Any(x=>x.id==n.@ref&&Input(x)))throw new Exception("Segundo campo ausente.");
    if(Effect(n.key)&&!Accepts(n.key,P.Find(n.target)))throw new Exception("Escolha a camada do nó #"+n.id);
    if(n.key=="bars"&&dst.kind=="progress")throw new Exception("Use uma saída de texto para o código de barras.");
    if(n.key=="call"&&!P.functions.Any(f=>f.name==n.arg))throw new Exception("Função ausente: "+n.arg);
    if(n.key=="bars"&&!c.graph.Any(x=>x.key=="to"&&x.id==n.next))throw new Exception("Conecte o código de barras diretamente à saída.");
    active.Add(id);visit(n.next);
    if(Branch(n)){if(n.other==n.next)throw new Exception("Separe os caminhos da condição.");visit(n.other);}
    active.Remove(id);
   };
   visit(first.next);
   if(seen.Count+1!=c.graph.Count)throw new Exception("Há nós desconectados.");
   Dictionary<int,Kind> arriving;Types(c,out arriving);
   foreach(var n in c.graph)if(!Kinds.Fits(arriving[n.id],Wants(c,n,P)))throw new Exception(c.label+" · "+Mismatch(arriving[n.id],n,Wants(c,n,P)));
  }
 }
 public string Run(Item b,Dictionary<int,string> fields){return Eval(b,fields.ToDictionary(f=>f.Key,f=>Val.Of(f.Value))).ToString();}
 static bool Same(Val v,string arg){
  double a,b;var text=v.Text.Trim();arg=arg.Trim();
  if(v.Type==Kind.Number&&TryNum(arg,out b))return v.Number==b;
  if(TryNum(text,out a)&&TryNum(arg,out b))return a==b;
  return string.Equals(text,arg,StringComparison.CurrentCultureIgnoreCase);
 }
 static bool Holds(string text,string arg){return (text??"").IndexOf(arg,StringComparison.CurrentCultureIgnoreCase)>=0;}
 static bool Yes(Node n,Val v,string arg){
  if(n.key=="if")return v.Number>=Num(arg);
  if(n.key=="eq")return Same(v,arg);
  return v.Type==Kind.Table?v.Table.rows.Any(r=>r.Any(c=>Holds(c,arg))):v.Type==Kind.List?v.List.Any(c=>Holds(c,arg)):Holds(v.Text,arg);
 }
 public Val Eval(Item b,IDictionary<int,Val> fields,CancellationToken stop=default(CancellationToken)){
  var local=new ConcurrentDictionary<string,Val>();var v=fields[b.from];
  var n=b.graph.First(x=>x.key=="from");
  for(int i=0;i<66;i++){
   stop.ThrowIfCancellationRequested();
   int next=n.next;string arg=n.@ref>0?fields[n.@ref.Value].Text:n.arg??"";
   try{
    if(Branch(n)){if(!Yes(n,v,arg))next=n.other;}
    else if(Effect(n.key)){
     string val=string.IsNullOrEmpty(arg)?v.Text:arg;
     if(n.key=="setcolor"&&!System.Text.RegularExpressions.Regex.IsMatch(val,"^#[0-9A-Fa-f]{6}$"))throw new Exception("Use uma cor #RRGGBB.");
     if(n.key=="show"||n.key=="alpha")Num(val);
     if(Change!=null)Change(n,val);
    }
    else if(n.key=="call"){
     foreach(var step in P.functions.First(f=>f.name==arg).steps){
      if(!new[]{"trim","upper","lower","count","url","plus","minus","times","divide","join","repeat"}.Contains(step.key))throw new Exception("Operação de função inválida.");
      v=Apply(step.key,v,step.arg??"",local);
     }
    }else if(n.key!="from"&&n.key!="to")v=Apply(n.key,v,arg,local);
   }catch(OperationCanceledException){throw;}
   catch(Exception ex){throw new Exception(Title(n)+" · "+ex.Message,ex);}
   if(Trace!=null)Trace(b,n,v);
   if(n.key=="to")return v;
   n=b.graph.First(x=>x.id==next);
  }
  throw new Exception("Limite do grafo.");
 }
 string Ask(string name,string fallback,string filter){
  if(SaveAs==null)throw new Exception("Salvar arquivos só funciona no aplicativo.");
  name=string.Concat((name??"").Split(Path.GetInvalidFileNameChars())).Trim();
  var path=SaveAs(name==""?fallback:name,filter);if(string.IsNullOrEmpty(path))throw new OperationCanceledException();return path;
 }
 Val Apply(string op,Val v,string a,ConcurrentDictionary<string,Val> local){
  var vars=a.StartsWith("@")?globals:local;
  if(v.Type==Kind.Text&&v.Text.Length>2000000)throw new Exception("Texto muito longo.");
  switch(op){
   case "round":return Val.Of(Math.Floor(v.Number+.5),v.Unit);case "abs":return Val.Of(Math.Abs(v.Number),v.Unit);
   case "plus":return Val.Of(v.Number+Num(a),v.Unit);case "minus":return Val.Of(v.Number-Num(a),v.Unit);
   case "times":return Val.Of(v.Number*Num(a),v.Unit);case "divide":if(Num(a)==0)throw new Exception("Divisão por zero.");return Val.Of(v.Number/Num(a),v.Unit);
   case "cf":return Val.Of(v.Number*1.8+32," °F");case "fc":return Val.Of((v.Number-32)/1.8," °C");
   case "upper":return v.Text.ToUpperInvariant();case "lower":return v.Text.ToLowerInvariant();case "trim":return v.Text.Trim();
   case "count":return Val.Of(new StringInfo(v.Text).LengthInTextElements);case "join":return v.Text+a;case "url":return Uri.EscapeDataString(v.Text);
   case "set":if(a=="")throw new Exception("Dê um nome para a variável.");vars[a]=v;return v;
   case "get":Val kept;if(!vars.TryGetValue(a,out kept))throw new Exception("Nada foi guardado em \""+a+"\".");return kept;
   case "repeat":int k=(int)Num(a);var text=v.Text;if(k<1||k>100||text.Length*(long)k>1000000)throw new Exception("Repetição fora do limite.");return string.Concat(Enumerable.Repeat(text,k));

   case "split":
    var body=v.Text.Replace("\r\n","\n");
    return Val.Of(body.Split(new[]{a==""?"\n":a},StringSplitOptions.None).Select(x=>x.Trim()).Where(x=>x!=""));
   case "glue":return string.Join(a,v.List);
   case "size":return Val.Of(v.List.Count);
   case "item":
    var all=v.List;int at=(int)Num(a);at=at<0?all.Count+at:at-1;
    if(at<0||at>=all.Count)throw new Exception("A lista tem "+all.Count+(all.Count==1?" item.":" itens."));return all[at];
   case "sort":
    double x0;var plain=v.List;
    return plain.All(x=>TryNum(x,out x0))?Val.Of(plain.OrderBy(Num)):Val.Of(plain.OrderBy(x=>x,StringComparer.CurrentCultureIgnoreCase));
   case "keep":return Val.Of(v.List.Where(x=>Holds(x,a)));
   case "unique":return Val.Of(v.List.Distinct(StringComparer.CurrentCultureIgnoreCase));
   case "total":return Val.Of(v.List.Sum(x=>Num(x)));
   case "csv":return Val.Of(Sheet.Parse(v.Text));
   case "column":
    var sheet=v.Table;int col=sheet.columns.FindIndex(x=>string.Equals(x,a.Trim(),StringComparison.CurrentCultureIgnoreCase));
    if(col<0)throw new Exception("Coluna \""+a+"\" não existe. Tem: "+string.Join(", ",sheet.columns.Take(8))+".");
    return Val.Of(sheet.rows.Select(r=>r[col]??""));

   case "filename":return Path.GetFileName(v.Path);
   case "read":if(new FileInfo(v.Path).Length>2000000)throw new Exception("Limite de 2 MB.");return File.ReadAllText(v.Path);
   case "hash":using(var h=System.Security.Cryptography.SHA256.Create())using(var s=File.OpenRead(v.Path))return BitConverter.ToString(h.ComputeHash(s)).Replace("-","").ToLowerInvariant();
   case "savetext":
    bool grid=v.Type==Kind.Table;var content=v.Text;
    var dest=Ask(a,grid?"tabela.csv":"resultado.txt",grid?"Tabela CSV|*.csv|Texto|*.txt":"Texto|*.txt|Todos|*.*");
    File.WriteAllText(dest,content.Replace("\r\n","\n").Replace("\n",Environment.NewLine),new UTF8Encoding(grid));return Val.OfFile(dest);
   case "sql":
    if(!System.Text.RegularExpressions.Regex.IsMatch(a,@"^\s*(select|with)\b",System.Text.RegularExpressions.RegexOptions.IgnoreCase))throw new Exception("Use uma consulta que comece com SELECT.");
    using(var db=new Database(v.Path)){
     db.Query("PRAGMA query_only=ON");var found=db.Read(a);var t=new Sheet{limited=found.limited};
     t.columns.AddRange(found.columns);t.rows.AddRange(found.rows);return Val.Of(t);
    }

   case "wav":return Val.Of(Wave.Open(v.Path));
   case "gain":return Val.Of(v.Audio.Gain(Num(a)));
   case "lowcut":return Val.Of(v.Audio.LowCut());
   case "squeeze":return Val.Of(v.Audio.Squeeze());
   case "peak":return Val.Of(v.Audio.Normalize(Num(a)));
   case "mono":return Val.Of(v.Audio.Mono());
   case "length":return Val.Of(Math.Round(v.Audio.Seconds,2)," s");
   case "savewav":
    var sound=v.Audio;var target=Ask(a,"audio-tratado.wav","WAV PCM|*.wav");
    if(string.Equals(Path.GetFullPath(target),sound.origin,StringComparison.OrdinalIgnoreCase))throw new Exception("Escolha outro nome para preservar o original.");
    sound.Save(target);return Val.OfFile(target);

   case "db":int port=(int)v.Number;if(port<1024||port>65535)throw new Exception("Porta inválida.");return "mysql://127.0.0.1:"+port+"/";
   case "sonar":var d=v.Text.Split(new[]{' ',';'},StringSplitOptions.RemoveEmptyEntries).Select(Num).ToArray();
    if(d.Length!=4||d.Any(x=>x<=0))throw new Exception("RT60, comprimento, largura, altura.");
    var volume=d[1]*d[2]*d[3];var area=2*(d[1]*d[2]+d[1]*d[3]+d[2]*d[3]);
    return F(volume)+" m³ · "+F(area)+" m² · α ≈ "+F(Math.Round(Math.Min(1,.161*volume/(d[0]*area)),3));
   case "bars":Bars(v.Text);var code=Val.Of(v.Text);code.Bars=true;return code;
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
