using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace Synapse {
// O que viaja pelo fio entre dois nós.
public enum Kind {Any,Text,Number,List,Table,File,Audio}

public sealed class Sheet {
 public readonly List<string> columns=new List<string>();
 public readonly List<string[]> rows=new List<string[]>();
 public bool limited;
 static string Quote(string s){
  s=s??"";return s.IndexOfAny(new[]{';','"','\n','\r'})<0?s:"\""+s.Replace("\"","\"\"")+"\"";
 }
 public string Csv(){return string.Join("\n",new[]{columns.ToArray()}.Concat(rows).Select(r=>string.Join(";",r.Select(Quote))));}
 public static Sheet Parse(string text){
  text=(text??"").Replace("\r\n","\n").Replace('\r','\n').TrimEnd('\n');
  if(text.Trim()=="")throw new Exception("A tabela está vazia.");
  var top=text.Split('\n')[0];
  char sep=new[]{';','\t',','}.OrderByDescending(c=>top.Count(x=>x==c)).First();
  var lines=new List<string[]>();var row=new List<string>();var cell=new StringBuilder();bool quoted=false;
  for(int i=0;i<=text.Length;i++){
   char ch=i<text.Length?text[i]:'\n';
   if(quoted&&i<text.Length){
    if(ch!='"')cell.Append(ch);
    else if(i+1<text.Length&&text[i+1]=='"'){cell.Append('"');i++;}
    else quoted=false;
    continue;
   }
   if(ch=='"'&&cell.Length==0)quoted=true;
   else if(ch==sep||ch=='\n'){
    row.Add(cell.ToString());cell.Clear();
    if(ch=='\n'){lines.Add(row.ToArray());row.Clear();if(lines.Count>20001)throw new Exception("Limite de 20 mil linhas por tabela.");}
   }else cell.Append(ch);
  }
  var t=new Sheet();t.columns.AddRange(lines[0].Select(x=>x.Trim()));
  foreach(var r in lines.Skip(1))t.rows.Add(Enumerable.Range(0,t.columns.Count).Select(i=>i<r.Length?r[i]:"").ToArray());
  return t;
 }
}

public sealed class Val {
 public readonly Kind Type;
 readonly object data;
 public readonly string Unit;
 public bool Bars;
 Val(Kind type,object value,string unit=""){Type=type;data=value;Unit=unit;}
 public static Val Of(string s){return new Val(Kind.Text,s??"");}
 public static Val Of(double n,string unit=""){Engine.F(n);return new Val(Kind.Number,n,unit);}
 public static Val Of(IEnumerable<string> list){
  var all=list.ToList();if(all.Count>200000)throw new Exception("Limite de 200 mil itens por lista.");return new Val(Kind.List,all);
 }
 public static Val Of(Sheet t){return new Val(Kind.Table,t);}
 public static Val Of(Wave.Sound s){return new Val(Kind.Audio,s);}
 public static Val OfFile(string path){return new Val(Kind.File,path??"");}
 public static implicit operator Val(string s){return Of(s);}

 Exception Wrong(Kind want){return new Exception("Esperava "+Kinds.Name(want).ToLowerInvariant()+", mas recebeu "+Kinds.Name(Type).ToLowerInvariant()+".");}
 public string Text{get{
  switch(Type){
   case Kind.Number:return Engine.F((double)data)+Unit;
   case Kind.List:return string.Join("\n",(List<string>)data);
   case Kind.Table:return ((Sheet)data).Csv();
   case Kind.Audio:throw Wrong(Kind.Text);
   default:return (string)data;
  }
 }}
 public double Number{get{
  if(Type==Kind.Number)return (double)data;
  if(Type==Kind.Text)return Engine.Num((string)data);
  throw Wrong(Kind.Number);
 }}
 public List<string> List{get{
  if(Type==Kind.List)return (List<string>)data;
  if(Type==Kind.Table)return ((Sheet)data).rows.Select(r=>r[0]??"").ToList();
  throw Wrong(Kind.List);
 }}
 public Sheet Table{get{if(Type!=Kind.Table)throw Wrong(Kind.Table);return (Sheet)data;}}
 public Wave.Sound Audio{get{if(Type!=Kind.Audio)throw Wrong(Kind.Audio);return (Wave.Sound)data;}}
 public string Path{get{
  if(Type!=Kind.File)throw Wrong(Kind.File);
  if(!System.IO.File.Exists((string)data))throw new Exception("Selecione um arquivo.");
  return (string)data;
 }}
 public string Preview(){
  string s;
  if(Type==Kind.List){int n=((List<string>)data).Count;s=n+(n==1?" item":" itens")+(n>0?" · "+string.Join(", ",((List<string>)data).Take(3)):"");}
  else if(Type==Kind.Table){var t=(Sheet)data;s=t.rows.Count+" × "+t.columns.Count+" · "+string.Join(", ",t.columns.Take(3));}
  else if(Type==Kind.Audio)s=((Wave.Sound)data).ToString();
  else if(Type==Kind.File)s=(string)data==""?"nenhum arquivo":System.IO.Path.GetFileName((string)data);
  else s=Text==""?"vazio":Text;
  s=s.Replace('\r',' ').Replace('\n',' ');return s.Length>60?s.Substring(0,59)+"…":s;
 }
 public override string ToString(){return Type==Kind.Audio?Preview():Text;}
}

public static class Kinds {
 public static string Name(Kind k){return new[]{"Qualquer","Texto","Número","Lista","Tabela","Arquivo","Áudio"}[(int)k];}
 public static string Ink(Kind k){return new[]{"#B9BBC2","#FFBD31","#5EDFB0","#7FB0FF","#54C7EC","#FF9F5C","#E07BFF"}[(int)k];}
 // Conversões que o fio faz sozinho. O resto pede um nó no meio.
 public static bool Fits(Kind a,Kind b){
  if(a==b||a==Kind.Any||b==Kind.Any)return true;
  if(b==Kind.Text)return a==Kind.Number||a==Kind.List||a==Kind.Table;
  if(b==Kind.Number)return a==Kind.Text;
  return b==Kind.List&&a==Kind.Table;
 }
}

public sealed class Op {
 public string key,name,group,help,arg,start="";
 public Kind from,to;
 // same: devolve o que recebeu · slow: roda fora da tela · branch: duas saídas · web: existe no site exportado
 public bool same,slow,branch,web;

 public static readonly List<Op> All=new List<Op>();
 static readonly Dictionary<string,Op> index=new Dictionary<string,Op>();
 public static readonly string[] Groups={"Interface","Lógica","Matemática","Texto","Lista","Tabela","Arquivo","Banco","Áudio","Recursos"};
 public static Op Get(string key){Op o;return key!=null&&index.TryGetValue(key,out o)?o:null;}
 static Op Add(string group,string key,string name,Kind from,Kind to,string help,string arg=null,string start=""){
  var o=new Op{group=group,key=key,name=name,from=from,to=to,help=help,arg=arg,start=start};All.Add(o);index.Add(key,o);return o;
 }
 static Op(){
  Kind any=Kind.Any,text=Kind.Text,num=Kind.Number,list=Kind.List,table=Kind.Table,file=Kind.File,audio=Kind.Audio;
  Add("Interface","settext","Definir texto",any,any,"Troca o texto de uma camada.","Texto").same=true;
  Add("Interface","setcolor","Cor de fundo",any,any,"Troca a cor de fundo de uma camada.","Cor #RRGGBB").same=true;
  Add("Interface","show","Visibilidade",any,any,"Mostra ou esconde uma camada.","1 mostra, 0 esconde").same=true;
  Add("Interface","alpha","Opacidade",any,any,"Muda a transparência de uma camada.","0 a 100").same=true;
  foreach(var o in new[]{
   Add("Lógica","if","Se ≥ / Senão",num,num,"Segue por Sim quando o número é maior ou igual ao valor.","Comparar com","0"),
   Add("Lógica","eq","Se igual / Senão",any,any,"Segue por Sim quando os dois são iguais. Ignora maiúsculas e espaços nas pontas.","Igual a"),
   Add("Lógica","has","Se contém / Senão",any,any,"Segue por Sim quando o texto ou a lista contém o valor.","Procurar")}){o.branch=o.same=true;}
  Add("Lógica","set","Guardar variável",any,any,"Guarda o valor com um nome. Com @ no começo, vale para todos os botões.","Nome").same=true;
  Add("Lógica","get","Ler variável",any,any,"Troca o valor do fluxo pelo que foi guardado.","Nome");
  Add("Lógica","call","Chamar função",text,text,"Executa uma função importada.","Função");
  Add("Lógica","repeat","Repetir texto",text,text,"Repete o texto de 1 a 100 vezes.","Vezes","1");
  Add("Matemática","plus","Somar",num,num,"Soma um valor.","Valor","0");
  Add("Matemática","minus","Subtrair",num,num,"Subtrai um valor.","Valor","0");
  Add("Matemática","times","Multiplicar",num,num,"Multiplica por um valor.","Valor","1");
  Add("Matemática","divide","Dividir",num,num,"Divide por um valor.","Valor","1");
  Add("Matemática","round","Arredondar",num,num,"Arredonda para o inteiro mais próximo.");
  Add("Matemática","abs","Valor absoluto",num,num,"Tira o sinal do número.");
  Add("Matemática","cf","°C → °F",num,num,"Converte Celsius em Fahrenheit.");
  Add("Matemática","fc","°F → °C",num,num,"Converte Fahrenheit em Celsius.");
  Add("Texto","join","Adicionar texto",text,text,"Cola um texto no final.","Texto");
  Add("Texto","trim","Remover espaços",text,text,"Tira os espaços do começo e do fim.");
  Add("Texto","upper","Maiúsculas",text,text,"Passa tudo para maiúsculas.");
  Add("Texto","lower","Minúsculas",text,text,"Passa tudo para minúsculas.");
  Add("Texto","count","Contar caracteres",text,num,"Conta os caracteres do texto.");
  Add("Texto","url","Codificar URL",text,text,"Prepara o texto para usar num endereço.");
  Add("Lista","split","Dividir em lista",text,list,"Separa o texto em itens. Vazio separa por linha.","Separador",",");
  Add("Lista","glue","Juntar lista",list,text,"Une os itens num texto só.","Separador",", ");
  Add("Lista","item","Pegar item",list,text,"Pega um item pela posição. 1 é o primeiro, -1 é o último.","Posição","1");
  Add("Lista","size","Contar itens",list,num,"Conta os itens da lista ou as linhas da tabela.");
  Add("Lista","sort","Ordenar",list,list,"Ordena de A a Z, ou do menor para o maior se forem números.");
  Add("Lista","keep","Filtrar itens",list,list,"Fica só com os itens que contêm o texto.","Contém");
  Add("Lista","unique","Tirar repetidos",list,list,"Remove itens iguais.");
  Add("Lista","total","Somar lista",list,num,"Soma todos os números da lista.");
  Add("Tabela","csv","CSV → Tabela",text,table,"Lê um texto CSV. A primeira linha vira o cabeçalho.");
  Add("Tabela","column","Pegar coluna",table,list,"Transforma uma coluna da tabela em lista.","Nome da coluna");
  Add("Arquivo","read","Ler texto",file,text,"Abre um arquivo de texto UTF-8 de até 2 MB.").slow=true;
  Add("Arquivo","filename","Nome do arquivo",file,text,"Pega só o nome, sem a pasta.");
  Add("Arquivo","hash","SHA-256",file,text,"Calcula a impressão digital do arquivo.").slow=true;
  Add("Arquivo","savetext","Salvar texto",text,file,"Pergunta onde salvar. Tabelas viram CSV.","Nome sugerido","resultado.txt").slow=true;
  Add("Banco","sql","Consultar SQLite",file,table,"Lê um banco com SELECT, até 500 linhas. Não altera nada.","SELECT","SELECT * FROM tabela").slow=true;
  Add("Áudio","wav","Abrir áudio",file,audio,"Abre um WAV PCM de 16 bits, até 128 MB.").slow=true;
  Add("Áudio","gain","Ganho",audio,audio,"Aumenta ou diminui o volume, de -24 a +24 dB.","Decibéis","3").slow=true;
  Add("Áudio","lowcut","Cortar graves",audio,audio,"Passa-altas em 85 Hz. Tira ronco e vento.").slow=true;
  Add("Áudio","squeeze","Comprimir",audio,audio,"Compressor 4:1. Segura os picos.").slow=true;
  Add("Áudio","peak","Normalizar pico",audio,audio,"Ajusta o volume para o pico chegar no valor.","Pico em dB","-1").slow=true;
  Add("Áudio","mono","Converter em mono",audio,audio,"Junta os dois canais em um.").slow=true;
  Add("Áudio","length","Duração",audio,num,"Duração do áudio em segundos.");
  Add("Áudio","savewav","Salvar WAV",audio,file,"Pergunta onde salvar o áudio.","Nome sugerido","audio-tratado.wav").slow=true;
  Add("Recursos","bars","Código 128C",text,text,"Desenha um código de barras na saída.");
  Add("Recursos","sonar","Sonar · Absorção",text,text,"Estima a absorção do cômodo com RT60 e três medidas.");
  Add("Recursos","db","Endereço MySQL",text,text,"Monta o endereço de um MySQL local pela porta.");
  foreach(var key in "settext setcolor show alpha if eq has set get call repeat plus minus times divide round abs cf fc join trim upper lower count url read hash bars sonar db".Split(' '))index[key].web=true;
 }
}
}
