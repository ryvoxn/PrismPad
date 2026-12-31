package app.prismpad.mobile;
import android.app.Activity;
import android.os.Bundle;
import android.view.*;
import android.webkit.*;
import java.util.Arrays;

import android.hardware.input.InputManager;

public class Tester extends Activity implements InputManager.InputDeviceListener {
 private WebView web;
 private InputManager manager;
 private boolean resumed;
 private final PadState pad=new PadState();
 private final int[] codes={96,97,99,100,102,103,104,105,109,108,106,107,19,20,21,22};

 private boolean active(){return resumed&&hasWindowFocus();}
 private void send(InputDevice d){
  String name=d.getVendorId()==1356?"Sony":"Gamepad";
  web.evaluateJavascript("window.receivePad && receivePad("+pad.device+",{id:'"+name+
    "',buttons:"+Arrays.toString(pad.buttons)+",axes:"+Arrays.toString(pad.axes)+"})",null);
 }
 private void reset(){
  pad.clear();
  if(web!=null)web.evaluateJavascript("window.resetInputs && resetInputs()",null);
 }
 public void onCreate(Bundle state){
  super.onCreate(state);
  manager=(InputManager)getSystemService(INPUT_SERVICE);
  web=new WebView(this);
  WebSettings settings=web.getSettings();
  settings.setJavaScriptEnabled(true);
  settings.setAllowFileAccess(false);
  settings.setAllowContentAccess(false);
  settings.setBlockNetworkLoads(true);
  web.setWebViewClient(new WebViewClient(){
   public boolean shouldOverrideUrlLoading(WebView w,String url){return true;}
   public boolean shouldOverrideUrlLoading(WebView w,WebResourceRequest request){return true;}
  });
  setContentView(web);web.loadUrl("file:///android_asset/Inputs.html");web.requestFocus();
 }
 public boolean dispatchKeyEvent(KeyEvent e){
  InputDevice d=e.getDevice();
  if(active()&&d!=null&&(e.isFromSource(InputDevice.SOURCE_GAMEPAD)||
      e.isFromSource(InputDevice.SOURCE_DPAD)&&d.supportsSource(InputDevice.SOURCE_JOYSTICK))){
   for(int i=0;i<codes.length;i++)if(codes[i]==e.getKeyCode()){
    if(e.getRepeatCount()==0&&pad.key(d.getId(),i,e.getAction()==KeyEvent.ACTION_DOWN))send(d);
    return true;
   }
  }
  return super.dispatchKeyEvent(e);
 }
 public boolean dispatchGenericMotionEvent(MotionEvent e){
  InputDevice d=e.getDevice();
  if(active()&&e.isFromSource(InputDevice.SOURCE_JOYSTICK)&&d!=null){
   if(e.getActionMasked()==MotionEvent.ACTION_CANCEL){onInputDeviceRemoved(d.getId());return true;}
   if(pad.motion(d.getId(),e.getX(),e.getY(),e.getAxisValue(MotionEvent.AXIS_Z),
     e.getAxisValue(MotionEvent.AXIS_RZ),
     Math.max(e.getAxisValue(MotionEvent.AXIS_LTRIGGER),e.getAxisValue(MotionEvent.AXIS_BRAKE)),
     Math.max(e.getAxisValue(MotionEvent.AXIS_RTRIGGER),e.getAxisValue(MotionEvent.AXIS_GAS)),
     e.getAxisValue(MotionEvent.AXIS_HAT_X),e.getAxisValue(MotionEvent.AXIS_HAT_Y)))send(d);
   return true;
  }
  return super.dispatchGenericMotionEvent(e);
 }
 public void onInputDeviceAdded(int id){if(id==pad.device)reset();}
 public void onInputDeviceChanged(int id){if(id==pad.device)reset();}
 public void onInputDeviceRemoved(int id){if(id==pad.device)reset();}
 public void onWindowFocusChanged(boolean focused){super.onWindowFocusChanged(focused);if(!focused)reset();}
 protected void onPause(){
  resumed=false;manager.unregisterInputDeviceListener(this);reset();web.onPause();super.onPause();
 }
 protected void onResume(){
  super.onResume();web.onResume();reset();manager.registerInputDeviceListener(this,null);resumed=true;
 }
 protected void onDestroy(){web.destroy();web=null;super.onDestroy();}
}
