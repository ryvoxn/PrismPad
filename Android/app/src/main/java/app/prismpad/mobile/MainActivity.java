package app.prismpad.mobile;

import android.app.Activity;
import android.os.*;
import android.view.*;
import android.widget.*;
import android.graphics.Color;
import android.hardware.input.InputManager;
import android.hardware.lights.*;
import java.util.*;

public class MainActivity extends Activity implements InputManager.InputDeviceListener {
 private final Handler loop=new Handler(Looper.getMainLooper());
 private InputManager manager;
 private LinearLayout body,devices;
 private TextView status,preview;
 private Spinner effect;
 private final SeekBar[] bars=new SeekBar[5];
 private int selected=-1;
 private String identity="";
 private AutoCloseable session;
 private boolean active;
 int dp(int n){return Math.round(n*getResources().getDisplayMetrics().density);}
 TextView label(String s,int size){
  TextView t=new TextView(this);t.setText(s);t.setTextSize(size);t.setTextColor(0xffeeeeff);
  t.setPadding(0,dp(8),0,dp(6));body.addView(t);return t;
 }
 Button button(String s,View.OnClickListener fn){
  Button b=new Button(this);b.setText(s);b.setAllCaps(false);b.setOnClickListener(fn);body.addView(b);return b;
 }
 public void onCreate(Bundle state){
  super.onCreate(state);manager=(InputManager)getSystemService(INPUT_SERVICE);
  ScrollView scroll=new ScrollView(this);scroll.setBackgroundColor(0xff111421);
  body=new LinearLayout(this);body.setOrientation(LinearLayout.VERTICAL);body.setPadding(dp(20),dp(12),dp(20),dp(30));scroll.addView(body);
  ImageView mark=new ImageView(this);mark.setImageResource(R.drawable.logo);mark.setContentDescription("PrismPad");
  body.addView(mark,-1,dp(146));
  button("Input tester  /  Auto switch",v->startActivity(new android.content.Intent(this,Tester.class)));
  label("Connected Devices",23);devices=new LinearLayout(this);devices.setOrientation(LinearLayout.VERTICAL);body.addView(devices);
  status=label("Preview only",15);status.setTextColor(0xff68e6cd);
  preview=label("",16);preview.setHeight(dp(42));
  effect=new Spinner(this);effect.setAdapter(new ArrayAdapter<String>(this,android.R.layout.simple_spinner_dropdown_item,new String[]{"Solid","Rainbow","Breathe"}));body.addView(effect);
  String[] labels={"Red","Green","Blue","Brightness","Cycle time (seconds)"};
  int[] start={32,170,255,70,4};
  for(int i=0;i<5;i++){
   final int j=i;TextView t=label(labels[i],15);
   SeekBar bar=bars[i]=new SeekBar(this);bar.setMax(i==4?19:i==3?100:255);
   bar.setOnSeekBarChangeListener(new SeekBar.OnSeekBarChangeListener(){
    public void onProgressChanged(SeekBar v,int n,boolean user){t.setText(labels[j]+"   "+(n+(j==4?1:0)));}
    public void onStartTrackingTouch(SeekBar v){} public void onStopTrackingTouch(SeekBar v){}
   });bar.setProgress(start[i]);body.addView(bar);
  }
  button("Apply live",v->apply());button("Stop output",v->stop("Preview only"));
  button("Save on this phone",v->{if(selected<0)return;
   android.content.SharedPreferences.Editor e=getSharedPreferences(identity,MODE_PRIVATE).edit();
   for(int i=0;i<5;i++)e.putInt("v"+i,bars[i].getProgress());e.putInt("effect",effect.getSelectedItemPosition()).apply();
   status.setText(active?"Saved • Live output":"Saved • Preview only");
  });
  label("Android preview 1.2  |  Foreground tester clears inputs on device and focus changes. Opening it stops live RGB.  •  RGB requires Android 12+ and an exposed RGB light. No audio routing, adaptive triggers or input remapping. Hardware support untested.",14);
  setContentView(scroll);
 }
 boolean pad(InputDevice d){return d!=null&&!d.isVirtual()&&(d.supportsSource(InputDevice.SOURCE_GAMEPAD)||d.supportsSource(InputDevice.SOURCE_JOYSTICK));}
 void refresh(){
  devices.removeAllViews();boolean present=false;
  for(int id:InputDevice.getDeviceIds()){
   InputDevice d=InputDevice.getDevice(id);if(!pad(d))continue;
   if(id==selected&&identity.equals(d.getDescriptor()))present=true;
   Button row=new Button(this);row.setAllCaps(false);
   row.setText((selected==id?"✓  ":"")+d.getName()+"   #"+id);
   row.setOnClickListener(v->{
    stop("Selected • Preview only");selected=id;identity=d.getDescriptor();
    android.content.SharedPreferences p=getSharedPreferences(identity,MODE_PRIVATE);
    int[] def={32,170,255,70,4};for(int i=0;i<5;i++)bars[i].setProgress(p.getInt("v"+i,def[i]));
    effect.setSelection(p.getInt("effect",0));refresh();
   });devices.addView(row);
  }
  if(!present){selected=-1;stop(devices.getChildCount()==0?"Connect a controller to Android":"Choose a device");}
 }
 void apply(){
  stop("Preview only");InputDevice d=InputDevice.getDevice(selected);
  if(!pad(d)||!identity.equals(d.getDescriptor())){refresh();return;}
  if(Build.VERSION.SDK_INT<31){status.setText("Preview only • Android 12+ required for lighting");return;}
  try{session=new Output(d);active=true;status.setText("Sending RGB • Check the controller");}
  catch(RuntimeException ex){stop("Lighting unavailable for this device");}
 }
 static class Output implements AutoCloseable {
  final LightsManager.LightsSession channel;final Light led;
  Output(InputDevice d){
   if(Build.VERSION.SDK_INT<31)throw new UnsupportedOperationException();
   LightsManager m=d.getLightsManager();Light candidate=null;
   for(Light light:m.getLights())if(light.hasRgbControl()){candidate=light;break;}
   if(candidate==null)throw new IllegalStateException();led=candidate;channel=m.openSession();
  }
  void show(int rgb){if(Build.VERSION.SDK_INT<31)return;channel.requestLights(new LightsRequest.Builder().addLight(led,new LightState.Builder().setColor(rgb).build()).build());}
  public void close(){if(Build.VERSION.SDK_INT>=31)channel.close();}
 }
 void stop(String message){active=false;if(session!=null)try{session.close();}catch(Exception ignored){}session=null;status.setText(message);}
 final Runnable frame=new Runnable(){public void run(){
  double p=(SystemClock.uptimeMillis()/1000.0/(1+bars[4].getProgress()))%1;
  int mode=effect.getSelectedItemPosition();double f=bars[3].getProgress()/100.0;
  if(mode==2)f*=.55+.45*Math.cos(2*Math.PI*p);
  int c=mode==1?Color.HSVToColor(new float[]{(float)(360*p),1,(float)f}):Color.rgb((int)(bars[0].getProgress()*f),(int)(bars[1].getProgress()*f),(int)(bars[2].getProgress()*f));
  preview.setBackgroundColor(c);
  if(active&&Build.VERSION.SDK_INT>=31)try{((Output)session).show(c);}catch(RuntimeException e){stop("Lighting disconnected");}
  loop.postDelayed(this,66);
 }};
 protected void onResume(){super.onResume();manager.registerInputDeviceListener(this,loop);refresh();loop.post(frame);}
 protected void onPause(){loop.removeCallbacks(frame);manager.unregisterInputDeviceListener(this);stop("Preview only");super.onPause();}
 public void onInputDeviceAdded(int id){refresh();}
 public void onInputDeviceRemoved(int id){if(id==selected){selected=-1;stop("Disconnected");}refresh();}
 public void onInputDeviceChanged(int id){refresh();}
}