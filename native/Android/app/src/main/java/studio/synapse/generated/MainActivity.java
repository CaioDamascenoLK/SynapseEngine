package studio.synapse.generated;
import android.app.Activity;
import android.os.Bundle;
import android.view.*;
import android.widget.*;
import android.graphics.Color;
import java.io.*;
import java.util.*;
import org.json.*;

public final class MainActivity extends Activity {
 final Map<Integer,TextView> views=new HashMap<>();
 int dp(int d){return Math.round(d*getResources().getDisplayMetrics().density);}
 int color(String v,int fallback){try{return Color.parseColor(v);}catch(Exception e){return fallback;}}
 @Override protected void onCreate(Bundle saved){
  super.onCreate(saved);
  try(BufferedReader r=new BufferedReader(new InputStreamReader(getAssets().open("project.json"),"UTF-8"))){
   StringBuilder data=new StringBuilder();String row;
   while((row=r.readLine())!=null)data.append(row);
   JSONObject p=new JSONObject(data.toString());
   setTitle(p.getString("name"));
   ScrollView scroll=new ScrollView(this);
   scroll.setBackgroundColor(color(p.optString("background"),0xff171a21));
   scroll.setOnApplyWindowInsetsListener((v,i)->{v.setPadding(dp(20),i.getSystemWindowInsetTop()+dp(20),dp(20),i.getSystemWindowInsetBottom()+dp(20));return i;});
   LinearLayout stack=new LinearLayout(this);stack.setOrientation(LinearLayout.VERTICAL);scroll.addView(stack);
   JSONArray items=p.getJSONArray("items");
   for(int i=0;i<items.length();i++){
    JSONObject c=items.getJSONObject(i);String kind=c.getString("kind"),label=c.getString("label");
    boolean button=kind.equals("button");
    TextView t=button?new Button(this):kind.equals("field")?new EditText(this):new TextView(this);
    if(t instanceof EditText)t.setHint(label);else t.setText(label);
    t.setTextColor(color(c.optString("color"),button?0xff101116:0xfff0f2f6));
    t.setTextSize((float)c.optDouble("font",kind.equals("title")?27:16));
    if(button||!c.isNull("bg"))t.setBackgroundColor(color(c.optString("bg"),button?0xffffbd24:0xff20232b));
    t.setPadding(dp(10),dp(14),dp(10),dp(14));views.put(c.getInt("id"),t);
    if(button)t.setOnClickListener(v->execute(c));
    LinearLayout.LayoutParams params=new LinearLayout.LayoutParams(-1,-2);params.bottomMargin=dp(10);stack.addView(t,params);
   }
   setContentView(scroll);
  }catch(Exception e){TextView error=new TextView(this);error.setText(e.getMessage());setContentView(error);}
 }
 double num(String s){double n=Double.parseDouble(s.trim().replace(',','.'));if(!Double.isFinite(n))throw new IllegalArgumentException();return n;}
 String fmt(double x){if(!Double.isFinite(x))throw new IllegalArgumentException();return java.math.BigDecimal.valueOf(x).setScale(8,java.math.RoundingMode.HALF_UP).stripTrailingZeros().toPlainString();}
 String read(int id){return views.get(id).getText().toString();}
 void execute(JSONObject b){
  try{
   String v=read(b.getInt("from"));Map<Integer,JSONObject> graph=new HashMap<>();JSONArray nodes=b.getJSONArray("graph");int id=0;
   for(int i=0;i<nodes.length();i++){JSONObject n=nodes.getJSONObject(i);graph.put(n.getInt("id"),n);if(n.getString("key").equals("from"))id=n.getInt("next");}
   for(int k=0;k<65;k++){
    JSONObject n=graph.get(id);id=n.getInt("next");String a=n.optInt("ref")>0?read(n.getInt("ref")):n.optString("arg","");
    switch(n.getString("key")){
     case "to":views.get(b.getInt("to")).setText(v);return;
     case "if":if(num(v)<num(a))id=n.getInt("other");break;
     case "cf":v=fmt(num(v)*1.8+32)+" °F";break;
     case "fc":v=fmt((num(v)-32)/1.8)+" °C";break;
     case "times":v=fmt(num(v)*num(a));break;
     case "divide":v=fmt(num(v)/num(a));break;
     case "plus":v=fmt(num(v)+num(a));break;
     case "minus":v=fmt(num(v)-num(a));break;
     case "trim":v=v.trim();break;
     case "count":v=Integer.toString(v.codePointCount(0,v.length()));break;
     case "upper":v=v.toUpperCase(Locale.ROOT);break;
     case "lower":v=v.toLowerCase(Locale.ROOT);break;
     case "join":v+=a;break;
     case "repeat":int t=Integer.parseInt(a);if(t<1||t>100||v.length()>1000000/t)throw new IllegalArgumentException();StringBuilder x=new StringBuilder();for(int j=0;j<t;j++)x.append(v);v=x.toString();break;
     default:throw new IllegalArgumentException();
    }
   }
  }catch(Exception e){Toast.makeText(this,"Confira os valores de entrada.",Toast.LENGTH_SHORT).show();}
 }
}