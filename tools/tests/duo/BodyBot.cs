// A captain who gets hurt, lies there, is got up and gets the friend up. By the game's own calls, without the hands and the buttons (those: tools/tests/paddle).
using System.Linq;
using Ahoy.AtSea;
using Ahoy.Net;
using UnityEngine;
namespace Ahoy
{
    static class BodyBot
    {
        public static int Holds; /* 1: the leak's button, 2: Use */ static LegSea Sea => LegSea.Current; static Captain Me => Captain.Instance;
        /// Every frame.
        public static void Tick() { if (Holds == 0 || Sea?.Body == null) return; if (Sea.Body.Beside) Sea.Wakes(Holds == 1); }
        public static void Do(string[] a)
        {
            switch (a[1])
            {
                case "on": OpenSea.Alone |= LegMore.Body | LegMore.Fire; OpenSea.ForTwo |= LegMore.Body | LegMore.Fire; return;
                case "off": OpenSea.Alone &= ~LegMore.Body; OpenSea.ForTwo &= ~LegMore.Body; return;
                case "blow": Sea.Body.Hurt((Blow)System.Enum.Parse(typeof(Blow), a[2]), (HurtBy)System.Enum.Parse(typeof(HurtBy), a[3])); return;
                case "near": { var f = Duo.Friend.transform; Me.transform.position = f.position + f.forward * 0.9f; Me.Warps++; return; }
                case "holds": Holds = int.Parse(a[2]); return;
                case "wake": Sea.Body.WakeSelf(); return; case "washed": Sea.WakeWeak(); return; case "peed": Sea.Body.Peed(int.Parse(a[2]) / 100f); return;
                case "wets": for (int i = 0; i < 40; i++) Sea.Body.Wets(Sea.Fire.World(Vector3.zero), 0.05f); return;
                // Host: the need of one of them, in hundredths.
                case "food": { var m = Sea.Leg.Voyage.Bodies.Self(int.Parse(a[2])); m.Food = int.Parse(a[3]) / 100f; m.Water = int.Parse(a[4]) / 100f; return; }
            }
        }
        public static string Ask(string what)
        {
            if (Sea?.Body == null) return "-"; var b = Sea.Body; string One(int w) { var n = b.Now(w); return $"{n.Phase}/{n.How}{(n.Limps ? "/limps" : "")}{(n.Weak > 0f ? "/weak" : "")}{(n.Last ? "/last" : "")}"; }
            switch (what)
            {
                case "both": return One(0) + " " + One(1); case "may": return b.MayWake + ""; case "lies": return b.Lies + ""; case "over": return b.Over + "";
                case "fed": return string.Join(" ", new[] { 0, 1 }.Select(w => $"{b.Now(w).Food:0.00}/{b.Now(w).Water:0.00}")); case "full": return string.Join(" ", new[] { 0, 1 }.Select(w => b.Now(w).Full.ToString("0.00")));
                case "acts": { string s = ""; for (int w = 0; w < 2; w++) s += (b.Lying(w, out var act, out _) || b.Helping(w, out act, out _, out _) ? act.ToString() : "-") + " "; return s.Trim(); }
                case "seen": return ((BodyAct)CaptainStandIn.Friend.Act).ToString(); case "mark": return Sea.State.Bodies.Mark.Who + " " + Sea.State.Bodies.Mark.Turn;
            }
            return "";
        }
    }
}
