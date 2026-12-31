package app.prismpad.mobile;

import java.util.Arrays;

// UI thread only. A late release from another device must not steal ownership.
final class PadState {
    int device = -1;
    final float[] buttons = new float[16], axes = new float[4];
    private final float[] digital = new float[16], analog = new float[16];

    void clear() {
        device = -1;
        for (float[] values : new float[][]{buttons, axes, digital, analog})
            Arrays.fill(values, 0);
    }

    private boolean select(int id, boolean active) {
        if (id == device) return true;
        if (!active || id < 0) return false;
        clear();
        device = id;
        return true;
    }

    boolean key(int id, int index, boolean down) {
        if (!select(id, down)) return false;
        digital[index] = down ? 1 : 0;
        buttons[index] = Math.max(digital[index], analog[index]);
        return true;
    }

    boolean motion(int id, float x, float y, float z, float rz, float left,
                   float right, float h, float v) {
        boolean active = Math.max(Math.max(Math.abs(x), Math.abs(y)),
            Math.max(Math.abs(z), Math.abs(rz))) > .18f ||
            left > .05f || right > .05f || h != 0 || v != 0;
        if (!select(id, active)) return false;
        axes[0]=x; axes[1]=y; axes[2]=z; axes[3]=rz;
        analog[6]=left; analog[7]=right;
        analog[12]=v<0?1:0; analog[13]=v>0?1:0;
        analog[14]=h<0?1:0; analog[15]=h>0?1:0;
        for (int i=0;i<buttons.length;i++) buttons[i]=Math.max(digital[i],analog[i]);
        return true;
    }
}
