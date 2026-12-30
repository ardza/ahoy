using System;
using System.Linq;
using Ahoy.Net;

// What players call themselves: cleaned, told both ways, and never a reason to be turned away.
static partial class NetTests
{
    static void NamesTold()
    {
        foreach (var (raw, want) in new[] { ("", ""), (null, ""), ("   ", ""), ("Ana", "Ana"), ("  Mary   Read  ", "Mary Read"), ("O\u2019Malley", "O'Malley"), ("a-b.c_d'e", "a-b.c_d'e"), ("<b>Jo</b>", "bJob"), ("a\n\0\tb\u202Ec\u200B", "abc"), ("Zoë", "Zoë"), ("Zoe\u0308", "Zoe\u0308"), ("海賊", "海賊"), ("Борис 7", "Борис 7"), ("हिंदी", "हिंदी"), ("\u0301\u0301", ""), ("a\u0301\u0301\u0301\u0301b", "a\u0301\u0301b"), ("\uD83D\uDE00Jo\uD800", "Jo"), ("abcdefghijklmnopqrstuvwxyz", "abcdefghijklmn"), ("abcdefghijklm nop", "abcdefghijklm"), (new string(' ', 5000) + "x", "x") })
            Check(Names.Clean(raw) == want, $"cleaned: '{Names.Clean(raw)}', wanted '{want}'");
        var rng = new System.Random(4); bool same = true, tidy = true; for (int i = 0; i < 20000; i++) { var raw = new string(Enumerable.Range(0, rng.Next(30)).Select(_ => rng.Next(3) == 0 ? (char)rng.Next(65536) : " aZ<'\u0301"[rng.Next(6)]).ToArray()); string c = Names.Clean(raw); same &= Names.Clean(c) == c; tidy &= c.Length <= Names.Longest && c == c.Trim() && !c.Contains("  ") && !c.Any(k => char.IsControl(k) || char.IsSurrogate(k) || k == '<' || k == '>'); }
        Check(same, "cleaning twice changes nothing"); Check(tidy, "whatever goes in, what comes out is fit to show");

        foreach (var sky in Weather.All) foreach (var (host, guest) in new[] { ("Ana", "Борис"), ("Sam", "Sam"), ("", "Ana"), ("Ana", ""), ("", ""), (new string('W', 400), "<size=900>Z") })
        {
            string who = $"'{(host.Length > 20 ? "long" : host)}' and '{guest}', {sky.Name}"; var net = new FakeNet(31, sky); var a = new Session(net.Host, 1, 4, 3) { MyName = host }; var b = new Session(net.Join(), 1, 4, 3); b.MyName = guest; string cameA = null, cameB = null; a.FriendCame += () => cameA = a.FriendName; b.FriendCame += () => cameB = b.FriendName;
            void Go(double s) { for (double t = 0; t < s; t += 1 / 60.0) { net.Now += 1 / 60.0; a.Tick(net.Now, 1 / 60f); b.Tick(net.Now, 1 / 60f); } }
            Check(a.FriendName == "" && b.FriendName == "", "nobody yet, " + who); Go(6 + sky.Loss * 10); Check(a.FriendHere && b.FriendHere && cameA == Names.Clean(guest) && cameB == Names.Clean(host), $"known when the friend comes: '{cameA}' '{cameB}', {who}"); Check(a.BadMessages + b.BadMessages == 0, "and nothing odd about it, " + who);
            b.Leave(); Go(1 + sky.Delay * 2); Check(!a.FriendHere && a.FriendName == Names.Clean(guest), "still known once they have gone, " + who);
            a.MyName = "New Host"; b = new Session(net.Join(), 1, 4, 3) { MyName = "Other" }; Go(6 + sky.Loss * 10); Check(a.FriendName == "Other" && b.FriendName == "New Host", $"a fresh name on coming back: '{a.FriendName}' '{b.FriendName}', {who}");
            b.Leave(); Go(1 + sky.Delay * 2); b = new Session(net.Join(), 1, 4, 3); Go(6 + sky.Loss * 10); Check(a.FriendHere && a.FriendName == "", "and none if the next one gives none, " + who);
        }

        // Hostile bytes where the name belongs: let in all the same, and what is kept is fit to show.
        var w = new Writer(Protocol.MaxMessage); bool let = true, fit = true;
        for (int i = 0; i < 3000; i++)
        {
            bool welcome = i % 2 == 1; var net = new FakeNet(i, Weather.All[0]); var end = net.Join(); var s = new Session(welcome ? end : net.Host, 1, 4, 3); var other = welcome ? net.Host : end;
            if (welcome) { w.Begin(Msg.Welcome); w.UShort(Protocol.Version); } else { w.Begin(Msg.Hello); w.UInt(Protocol.Mark); w.UShort(Protocol.Version); w.UInt(1); }
            int kind = i / 2 % 5, extra = kind == 0 ? 0 : kind == 1 ? 1 : rng.Next(1, 1000); for (int k = 0; k < extra; k++) w.Byte(k == 0 && kind == 2 ? (byte)255 : (byte)rng.Next(256)); bool sent = false;
            for (int t = 0; t < 40; t++) { net.Now += 1 / 60.0; other.Tick(); if (!sent && other.State == LinkState.Joined) { sent = true; other.SendReliable(w.Data, w.Length); other.Flush(); } s.Tick(net.Now, 1 / 60f); }
            let &= sent && s.BadMessages == 0 && (welcome ? s.Phase == SessionPhase.Greeting : s.FriendHere); fit &= s.FriendName == Names.Clean(s.FriendName);
        }
        Check(let, "nobody is turned away for what stands where the name belongs"); Check(fit, "and what is kept of it is fit to show");
    }
}
