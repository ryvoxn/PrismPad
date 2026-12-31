package app.prismpad.mobile;

public class PadStateTest {
    static void check(boolean ok) {
        if (!ok) throw new AssertionError();
    }
    static void neutral(PadState s) {
        for(float v:s.axes) check(v==0);
        for(float v:s.buttons) check(v==0);
    }
    public static void main(String[] args) {
        PadState s=new PadState();
        check(s.key(5,6,true));
        check(s.motion(5,1,0,0,0,0,.6f,1,0));
        check(s.buttons[6]==1 && s.buttons[7]==.6f && s.buttons[15]==1);
        check(!s.motion(7,.01f,0,0,0,0,0,0,0));
        check(s.device==5 && s.axes[0]==1);
        check(s.key(7,0,true));
        check(!s.key(5,6,false) && s.buttons[0]==1);
        check(s.key(7,0,false));
        neutral(s);
        check(s.key(7,12,true));
        check(s.motion(5,0,0,0,1,0,0,0,0));
        check(s.buttons[12]==0 && s.axes[3]==1);
        s.clear();
        check(s.device==-1 && !s.key(5,0,false));
        neutral(s);
        System.out.println("Controller ownership and reset passed");
    }
}
