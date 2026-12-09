using System; static class Mathf {public static float Max(float a,float b)=>Math.Max(a,b);public static float Min(float a,float b)=>Math.Min(a,b);public static float Clamp(float v,float a,float b)=>Math.Clamp(v,a,b);} class Program {     internal static float GetVerticalBandCenter(float centerY, float playerY,
        float step, float threshold, float minimum, float maximum)
    {
        step = Mathf.Max(0.1f, step);
        // The gap between upward/downward thresholds prevents boundary flicker.
        threshold = Mathf.Max(step * 0.5f + 0.05f, threshold);
        float low = Mathf.Min(minimum, maximum);
        float high = Mathf.Max(minimum, maximum);
        centerY = Mathf.Clamp(centerY, low, high);
        while (playerY > centerY + threshold && centerY < high)
            centerY = Mathf.Min(centerY + step, high);
        while (playerY < centerY - threshold && centerY > low)
            centerY = Mathf.Max(centerY - step, low);
        return centerY;
    } static float F(float c,float y)=>GetVerticalBandCenter(c,y,8,4.5f,-34.76f,-18.76f); static void C(float a,float b){if(Math.Abs(a-b)>.001)throw new Exception();} static void Main(){float c=-34.76f;C(F(c,-39),c);c=F(c,-30.25f);C(c,-26.76f);for(int i=0;i<1000;i++){c=F(c,-30.26f+(i%2==0?.1f:-.1f));C(c,-26.76f);}C(F(c,-31.27f),-34.76f);C(F(-34.76f,-22),-18.76f);C(F(-18.76f,-39),-34.76f);Console.WriteLine("PASS: entry, thresholds, 1000 boundary oscillations, portal jumps and limits.");}}