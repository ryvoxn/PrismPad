package app.prismpad.mobile;
import android.app.Activity;
import android.os.Bundle;
import android.view.*;
import android.webkit.*;
import java.util.Arrays;

public class Tester extends Activity {
 WebView web;
 float[] b=new float[16], axes=new float[4];
 int[] codes={96,97,99,100,102,103,104,105,109,108,106,107,19,20,21,22};
 int device=-1;
 void send(InputDevice d){
  device=d.getId();
  web.evaluateJavascript("nativePad={id:'"+(d.getVendorId()==1356?"Sony":"Gamepad")+"',buttons:"+Arrays.toString(b)+",axes:"+Arrays.toString(axes)+"};dirty=true",null);
 }
 public void onCreate(Bundle state){
  super.onCreate(state);web=new WebView(this);web.getSettings().setJavaScriptEnabled(true);
  web.getSettings().setBlockNetworkLoads(true);web.setWebViewClient(new WebViewClient(){public boolean shouldOverrideUrlLoading(WebView w,String url){return true;}});
  setContentView(web);web.loadUrl("file:///android_asset/Inputs.html");web.requestFocus();
 }
 public boolean dispatchKeyEvent(KeyEvent e){
  if(e.getDevice()!=null&&(e.isFromSource(InputDevice.SOURCE_GAMEPAD)||e.isFromSource(InputDevice.SOURCE_DPAD)&&e.getDevice().supportsSource(InputDevice.SOURCE_JOYSTICK))){
   for(int i=0;i<codes.length;i++)if(codes[i]==e.getKeyCode()){b[i]=e.getAction()==KeyEvent.ACTION_UP?0:1;send(e.getDevice());return true;}
  }
  return super.dispatchKeyEvent(e);
 }
 public boolean dispatchGenericMotionEvent(MotionEvent e){
  if(e.isFromSource(InputDevice.SOURCE_JOYSTICK)&&e.getDevice()!=null){
   axes[0]=e.getX();axes[1]=e.getY();axes[2]=e.getAxisValue(11);axes[3]=e.getAxisValue(14);
   b[6]=Math.max(e.getAxisValue(17),e.getAxisValue(23));b[7]=Math.max(e.getAxisValue(18),e.getAxisValue(22));
   float h=e.getAxisValue(15),v=e.getAxisValue(16);
   if(e.getDevice().getMotionRange(15)!=null){b[12]=v<0?1:0;b[13]=v>0?1:0;b[14]=h<0?1:0;b[15]=h>0?1:0;}
   send(e.getDevice());return true;
  }
  return super.dispatchGenericMotionEvent(e);
 }
 protected void onPause(){Arrays.fill(b,0);Arrays.fill(axes,0);web.evaluateJavascript("window.onblur()",null);web.onPause();super.onPause();}
 protected void onResume(){super.onResume();web.onResume();}
 protected void onDestroy(){web.destroy();super.onDestroy();}
}