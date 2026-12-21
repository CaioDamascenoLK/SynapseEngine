using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
namespace Synapse {
sealed class Scope:FrameworkElement {
 public Wave.Clip clip;
 public double position,scale=1;
 public string ink;
 protected override void OnRender(DrawingContext dc){
  double w=ActualWidth,h=ActualHeight;
  if(w<5||h<8)return;
  dc.DrawRectangle(UI.C("#16181D"),null,new Rect(0,0,w,h));
  var grid=new Pen(UI.C("#31343B"),1);
  for(int x=0;x<9;x++)dc.DrawLine(grid,new Point(x*w/8,0),new Point(x*w/8,h));
  for(int y=1;y<4;y++)dc.DrawLine(grid,new Point(0,h*y/4),new Point(w,h*y/4));
  var signal=new Pen(UI.C(ink),1.55);var clipPen=new Pen(UI.C("#FF706E"),1.55);
  int n=clip.peaks.Length;double mid=h*.5;
  for(int x=0;x<w;x+=2){
   int level=0;for(int i=(int)(x*n/w);i<Math.Min(n,(x+2)*n/w);i++)level=Math.Max(level,clip.peaks[i]);
   double amp=scale*level/32768,dy=Math.Max(.5,Math.Min(1,amp)*(mid-2));
   dc.DrawLine(amp>=1?clipPen:signal,new Point(x,mid-dy),new Point(x,mid+dy));
  }
  dc.DrawLine(new Pen(UI.C("#F1F3F6"),1.3),new Point(position*w,0),new Point(position*w,h));
 }
}
public partial class Studio {
 Wave.Clip original,mix;
 bool hp,compress,audioBusy,audition,playing;
 double dbGain,seek;
 MediaPlayer player;
 DispatcherTimer audioClock;
 string playingPath,audioExample;
 Action refreshAudio;
 static string Clock(double sec){return TimeSpan.FromSeconds(sec).ToString(@"mm\:ss\.fff");}
 void StopAudio(){
  if(audioClock!=null)audioClock.Stop();
  if(player!=null){player.Stop();player.Close();player=null;}
  playingPath=null;playing=false;seek=0;
 }
 void LoadTone(){
  if(audioExample==null){
   audioExample=Path.Combine(Scratch(),"Aurora.wav");const int rate=44100,n=rate*8;
   using(var w=new BinaryWriter(File.Create(audioExample))){
    w.Write(Encoding.ASCII.GetBytes("RIFF"));w.Write(n*2+36);w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write(65537);w.Write(rate);w.Write(rate*2);w.Write(1048578);w.Write(Encoding.ASCII.GetBytes("data"));w.Write(n*2);
    var notes=new[]{220,330,440,523,392,330,294,330,196,294,392,494,440,330,247,294};
    for(int i=0;i<n;i++){
     double time=i/(double)rate,t=time%.5,phase=2*Math.PI*t*notes[(int)(time*2)];
     double env=Math.Min(1,t*70)*Math.Exp(-5*t)*Math.Min(1,(.5-t)*45);
     double sample=env*(.45*Math.Sin(phase)+.19*Math.Sin(phase*2.01)+.13*Math.Sin(phase*.5))*(.74+.24*Math.Cos(4.7*time));
     w.Write((short)(sample*32767));
    }
   }
  }
  ResetAudio(Wave.Analyze(audioExample));
 }
 void ResetAudio(Wave.Clip clip){StopAudio();DiscardMix();original=clip;dbGain=0;hp=compress=audition=false;}
 async void ImportWave(){
  if(audioBusy)return;
  string path=FilePick("Áudio PCM 16 bits|*.wav");if(path==null)return;
  StopAudio();audioBusy=true;Redraw();
  try{ResetAudio(await Task.Run(()=>Wave.Analyze(path)));Log("WAV aberto · "+Path.GetFileName(path));}
  catch(Exception e){Log(e.Message);}finally{audioBusy=false;if(page==5)Redraw();}
 }
 void DiscardMix(){
  if(mix!=null){try{File.Delete(mix.file);}catch(IOException){}catch(UnauthorizedAccessException){}mix=null;}
 }
 void InvalidateMix(){
  StopAudio();DiscardMix();audition=false;if(refreshAudio!=null)refreshAudio();
 }
 async void RenderMix(bool listen,bool export){
  if(audioBusy)return;
  if(mix==null){
   var previous=seek;StopAudio();seek=previous;audioBusy=true;Redraw();
   var source=original.file;var path=Path.Combine(Scratch(),"mix-"+Guid.NewGuid().ToString("N")+".wav");
   var gain=dbGain;var filter=hp;var comp=compress;
   try{
    var result=await Task.Run(()=>Wave.Analyze(source,path,gain,filter,comp));
    mix=result;Log("Prévia · "+result.Decibels+" · "+result.clipped+" amostras saturadas");
   }catch(Exception ex){Log(ex.Message);return;}finally{audioBusy=false;if(page==5)Redraw();}
  }
  if(page!=5||mix==null)return;
  if(listen)Listen(true);
  if(export){
   var save=new SaveFileDialog{Filter="WAV PCM|*.wav",FileName=Path.GetFileNameWithoutExtension(original.file)+"-mix.wav"};
   if(save.ShowDialog()!=true)return;
   if(string.Equals(Path.GetFullPath(original.file),Path.GetFullPath(save.FileName),StringComparison.OrdinalIgnoreCase)){Log("Escolha outro nome para preservar o original.");return;}
   try{File.Copy(mix.file,save.FileName,true);Log("Cópia salva · "+save.FileName);}catch(Exception ex){Log(ex.Message);}
  }
 }
 void Listen(bool processed){
  if(audioBusy)return;
  if(processed&&mix==null){RenderMix(true,false);return;}
  var clip=processed?mix:original;
  if(playingPath==clip.file&&playing){player.Pause();playing=false;audioClock.Stop();refreshAudio();return;}
  if(playingPath!=clip.file){
   var resume=seek;StopAudio();seek=resume;playingPath=clip.file;audition=processed;
   var active=new MediaPlayer();player=active;
   active.MediaEnded+=(s,e)=>{if(active==player){StopAudio();refreshAudio();}};
   active.MediaFailed+=(s,e)=>{if(active==player){StopAudio();Log("Não foi possível reproduzir o WAV.");refreshAudio();}};
   active.MediaOpened+=(s,e)=>{if(active==player)active.Position=TimeSpan.FromSeconds(seek*clip.seconds);};
   active.Open(new Uri(clip.file));
  }
  player.Play();playing=true;
  if(audioClock==null){audioClock=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(70)};
   audioClock.Tick+=(s,e)=>{if(player!=null&&playing){seek=Math.Min(1,player.Position.TotalSeconds/original.seconds);refreshAudio();}};}
  audioClock.Start();refreshAudio();
 }
 void AudioDesk(Grid panel){
  if(original==null)LoadTone();
  bool demo=original.file==audioExample;
  tools.IsEnabled=!audioBusy;tools.Children.Add(ActionKey("folder","Abrir WAV",ImportWave));
  tools.Children.Add(ActionKey("export","Exportar cópia",()=>RenderMix(false,true),"Preservar original",false,true));
  tools.Children.Add(Rule(true));tools.Children.Add(Small(audioBusy?"PROCESSANDO…":demo?"FAIXA DE EXEMPLO":"PCM 16 BITS",audioBusy?Amber:Fade));
  Head(left,"FAIXA ATIVA");left.Children.Add(Side("audio",Path.GetFileName(original.file),()=>Listen(false),true));
  left.Children.Add(Hint((original.rate/1000d).ToString("0.##")+" kHz   ·   "+(original.channels==2?"Estéreo":"Mono")+"\n16 bits   /   "+SizeLabel(new FileInfo(original.file).Length)));
  left.Children.Add(Rule());Head(left,"PREDEFINIÇÕES");
  Action<double,bool,bool> preset=(gain,lo,cp)=>{if(!audioBusy){dbGain=gain;hp=lo;compress=cp;InvalidateMix();Redraw();}};
  left.Children.Add(Side("refresh","Original",()=>preset(0,false,false)));
  left.Children.Add(Side("audio","Voz clara",()=>preset(3,true,true)));
  left.Children.Add(Side("audio","Suavizar picos",()=>preset(0,false,true)));
  left.Children.Add(Side("audio","Reduzir graves",()=>preset(0,true,false)));
  left.Children.Add(Rule());left.Children.Add(Side("play","Carregar exemplo",()=>{if(!audioBusy){LoadTone();Redraw();}}));
  left.Children.Add(Hint("WAV PCM de 16 bits, mono ou estéreo. Até 128 MB."));
  Head(right,"GANHO");var amount=Mono("",23,Amber);right.Children.Add(amount);
  var slider=new Slider{Minimum=-24,Maximum=24,Value=dbGain,IsSnapToTickEnabled=true,TickFrequency=.5,Margin=new Thickness(7),IsEnabled=!audioBusy};right.Children.Add(slider);
  right.Children.Add(Side("focus","Pico a −1 dB",()=>{
   if(!audioBusy&&original.peak>0)preset(Math.Round(2*Math.Min(24,Math.Max(-24,-1-20*Math.Log10(original.peak/32768d))))/2,false,false);
  }));
  right.Children.Add(Rule());Head(right,"PROCESSAMENTO");
  right.Children.Add(Side(hp?"check":"rect","Passa-altas · 85 Hz",()=>preset(dbGain,!hp,compress),hp));
  right.Children.Add(Side(compress?"check":"rect","Compressor · 4:1",()=>preset(dbGain,hp,!compress),compress));
  right.Children.Add(Rule());Head(right,"NÍVEL DE SAÍDA");
  var level=Mono("",18);right.Children.Add(level);
  var warning=Hint("");right.Children.Add(warning);
  right.Children.Add(Side("refresh","Calcular prévia",()=>RenderMix(false,false)));
  var area=Rows(0,-1,-1,0);panel.Children.Add(area);
  var title=UI.T(Path.GetFileNameWithoutExtension(original.file),18,UI.Ink,true);
  Place(area,title,0,0);
  var a=new Scope{ink="#6AD9BA",clip=original,Cursor=Cursors.Hand};
  var b=new Scope{ink=Amber,clip=mix??original,Cursor=Cursors.Hand};
  var meta=Mono(original.Decibels,13,UI.Mint);var after=Mono("",13,Amber);
  Place(area,Card(Titled("A    /    Original",a,meta),UI.Panel,8),1,0);
  Place(area,Card(Titled("B    /    Processado",b,after),UI.Panel,8),2,0);
  foreach(var scope in new[]{a,b})scope.MouseLeftButtonDown+=(s,e)=>{seek=Math.Max(0,Math.Min(1,e.GetPosition(scope).X/scope.ActualWidth));if(player!=null)player.Position=TimeSpan.FromSeconds(seek*original.seconds);refreshAudio();};
  var readout=Mono("",13);
  var playA=ActionKey("play","Ouvir A",()=>Listen(false));var playB=ActionKey("play","Ouvir B",()=>Listen(true),"Processar e ouvir",false,true);
  var controls=UI.Row(playA,playB,ActionKey("stop","",()=>{StopAudio();refreshAudio();},"Parar"),Rule(true),readout);
  Place(area,Card(controls,UI.Panel,6),3,0);
  refreshAudio=()=>{
   amount.Text=dbGain.ToString("+0.0;-0.0;0.0")+" dB";
   double factor=Math.Pow(10,dbGain/20);
   a.position=b.position=seek;b.clip=mix??original;b.scale=mix==null?factor:1;
   a.InvalidateVisual();b.InvalidateVisual();
   readout.Text=Clock(original.seconds*seek)+"  /  "+Clock(original.seconds);
   level.Text=mix!=null?mix.Decibels:original.peak==0?"−∞ dB":"≈ "+(20*Math.Log10(original.peak/32768d)+dbGain).ToString("0.0")+" dB";
   after.Text=(mix==null?"Estimativa de ganho    ":"Pico    ")+level.Text;
   bool clip=mix!=null?mix.clipped>0:original.peak*factor>32767;
   warning.Foreground=UI.C(clip?"#FF9499":UI.Muted);
   warning.Text=clip?(mix==null?"Possível saturação. Calcule a prévia.":mix.clipped+" amostras saturadas. Reduza o ganho."):mix==null?"Calcule para incluir o efeito dos filtros.":"Pico medido. Sem saturação na conversão.";
   playA.Opacity=playB.Opacity=audioBusy?.5:1;
   playA.Content=UI.Row(Glyph(playing&&!audition?"pause":"play",UI.Ink),UI.T(playing&&!audition?"Pausar A":"Ouvir A",12));
   playB.Content=UI.Row(Glyph(playing&&audition?"pause":"play",Night),UI.T(playing&&audition?"Pausar B":"Ouvir B",12,Night,true));
  };
  slider.ValueChanged+=(s,e)=>{dbGain=slider.Value;InvalidateMix();};
  status.Text="   EZvoice   /   Clique na onda para avançar     ·     A e B compartilham o cursor     ·     O arquivo original é preservado";
  refreshAudio();
 }
}
}
