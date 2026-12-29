using System;
using UnityEngine;
namespace Ahoy.Tests
{
    static class MotionReport
    {
        /// Height of the still sea in ship space straight above a point on the deck plan.
        public static float SeaY(float x, float z)
        {
            var u = ShipMotion.WorldUp;
            return (ShipMotion.SeaLevel - u.x * x - u.z * z) / u.y;
        }
        public static void Print(float list, float trim, float[] times)
        {
            Console.WriteLine($"list {list}, trim {trim}: still-water height above the deck at each place (m); waves add up to about {0.55f + .34f + .2f + .1f:0.0} x 0.8..1.35");
            Console.WriteLine("  t | tilt | max tilt +-5s | sea level | hold depth | gangway | starb rail | galley door | cabin door | stern | raft");
            foreach (var t in times)
            {
                float mx = 0;
                for (float s = Math.Max(0, t - 5); s <= Math.Min(60, t + 5); s += .1f) { ShipMotion.Tick(s, list, trim); mx = Math.Max(mx, ShipMotion.TiltDegrees); }
                ShipMotion.Tick(t, list, trim);
                float k = Mathf.Clamp01(t / 60), rx = Mathf.Lerp(-6.4f, -13f, k), rz = Mathf.Lerp(.5f, 2.5f, k);
                Console.WriteLine($" {t,2:0} | {ShipMotion.TiltDegrees,4:0.0} | {mx,13:0.0} | {ShipMotion.SeaLevel,9:0.00} | {ShipMotion.HoldWater - ShipLayout.HoldFloorY,10:0.00} | {SeaY(-4, .5f),7:0.00} | {SeaY(4, .5f),10:0.00} | {SeaY(0, 7),11:0.00} | {SeaY(0, -5),10:0.00} | {SeaY(0, -13),5:0.00} | {SeaY(rx, rz),5:0.00}");
            }
        }
    }
}
