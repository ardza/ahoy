// Fishing for two on the line: what is told of each cast, a fish put into somebody's hands, and what the friend sees of it, in all weathers.
using System;
using System.Collections.Generic;
using Ahoy.AtSea;
using Ahoy.Net;
using UnityEngine;

static partial class NetTests
{
    static void FishingForTwo()
    {
        // As somebody sees it: there and back, and nothing of it when the pole is away.
        var w = new Writer(Protocol.MaxMessage); var rd = new Reader(); var dice = new System.Random(8); float off = 0f; int bare = 0;
        for (int k = 0; k < 4000; k++)
        {
            var f = new FishSight { Rod = (byte)dice.Next(1, 5), Phase = (byte)dice.Next(8), Kind = (byte)dice.Next(4), Afloat = dice.Next(2) == 0, Looked = dice.Next(2) == 0, Running = dice.Next(2) == 0, Pulls = dice.Next(2) == 0, Left = dice.Next(2) == 0, Tension = (float)dice.NextDouble(), Danger = (float)dice.NextDouble(), Float = new Vector3((float)dice.NextDouble() * 60f - 30f, (float)dice.NextDouble() * 14f - 7f, (float)dice.NextDouble() * 60f - 30f) }; var who = new Vector3((float)dice.NextDouble() * 2400f - 1200f, 0f, (float)dice.NextDouble() * 2400f - 1200f); f.Float += who;
            var s = new CaptainState { Right = 3, Limps = k % 2 == 0, Fish = k % 5 == 0 ? default : f }; s.Write(w, 1, 5, 0, Vector3.zero, Vector3.zero); if (k % 5 == 0) bare = w.Length;
            rd.Begin(w.Data, w.Length).Byte(); if (!CaptainState.Read(rd, 60, out _, out _, out _, out _, out var b)) { Check(false, "fishing survives the trip"); return; }
            var g = b.Fish; if (k % 5 == 0) { if (g.On || g.Float != Vector3.zero) { Check(false, "no pole, nothing to see"); return; } continue; }
            if (w.Length - bare > 7) { Check(false, $"{w.Length - bare} bytes for it"); return; } off = Math.Max(off, (g.Near(who + new Vector3(1.4f, 3f, -1.4f)) - f.Float).magnitude);
            if (g.Rod != f.Rod || g.Phase != f.Phase || g.Kind != f.Kind || g.Afloat != f.Afloat || g.Looked != f.Looked || g.Running != f.Running || g.Pulls != f.Pulls || g.Left != f.Left || Math.Abs(g.Tension - f.Tension) > 0.04f || Math.Abs(g.Danger - f.Danger) > 0.04f || b.Limps != s.Limps) { Check(false, "all of the fishing survives the trip"); return; }
        }
        Check(off < 0.05f, $"the float is where it is, to {off * 100:0} cm"); Note($"a captain takes {bare} bytes, and 7 more while they fish; the float is out by {off * 100:0} cm at most");

        // One tunny, on one hook; the same cast has one answer and one fish.
        int with = 0, twice = 0, both = 0, freed = 0, kinds = 0;
        for (uint seed = 1; seed < 400; seed++)
        {
            var book = new FishBook(seed); if (book.Tunny) with++; int landed = 0, seen = 0; byte cast = 0; bool lost = false;
            for (int k = 0; k < 60; k++)
            {
                cast++; var a = book.Out(0, cast, 9f, 80f, false); var again = book.Out(0, cast, 9f, 80f, false); if (a.Kind != again.Kind || a.Seed != again.Seed) twice++; var b = book.Out(1, cast, 9f, 80f, false); kinds |= 1 << (int)a.Kind;
                if (a.Kind == FishKind.Tunny && b.Kind == FishKind.Tunny) both++; if (a.Kind == FishKind.Tunny) { seen++; if (!lost) { lost = true; if (k % 2 == 0) book.In(0, cast); else book.Free(0); } else if (book.Landed(0, cast) == FishKind.Tunny) landed++; if (lost && seen > 1) freed++; }
                if (b.Kind != FishKind.None) { var got = book.Landed(1, cast); if (got != b.Kind) twice++; if (got == FishKind.Tunny) landed++; if (book.Landed(1, cast) != FishKind.None) twice++; }
                if (book.Landed(1, (byte)(cast + 1)) != FishKind.None) twice++;
            }
            if (landed > 1 || !book.Tunny && landed + seen > 0) twice++;
        }
        Check(twice == 0, $"nothing is landed twice, {twice}"); Check(both == 0, $"one tunny is never on two hooks, {both}"); Check(freed > 0, "lost, it can be had again"); Check(with > 120 && with < 200, $"a tunny on {with} of 399 voyages"); Check((kinds & ~1) == 14, "all three kinds come");

        // The whole of it over the line: a hundred casts, half of them landed, and the fish in the guest's hands each time, once.
        foreach (var sky in Weather.All)
        {
            var c = new Crewed(31, sky, 60); double wait = 1 + sky.Delay * 4 + sky.Loss * 10; var a = c.A; var b = c.B; int n = a.World.Things.Length; var book = new FishBook(5); int fish = n - 1, given = 0, got = 0, wrong = 0, taken = 0; var made = new List<byte>();
            b.Changed += (i, x, y) => { if (i == fish && y.Place == Place.Held && y.Who == 1) got++; }; double slowest = 0;
            void Host() { while (a.FriendFish(out var q)) if (q.Do == FishDo.Out) { if ((q.At - new Vector2(3000f, -q.Cast)).magnitude > 0.01f) wrong++; a.TellFish(book.Out(1, q.Cast, 9f, 80f, false)); } else if (q.Do == FishDo.In) book.In(1, q.Cast); else if (book.Landed(1, q.Cast) != FishKind.None) { made.Add(q.Cast); if (a.World.Things[fish].Place != Place.Sunk) a.Burn(fish); if (a.Give(fish, 1)) given++; } }
            for (int k = 1; k <= 24; k++)
            {
                byte cast = (byte)(k + 240); b.AskFish(new FishAsk { Do = FishDo.Out, Cast = cast, At = new Vector2(3000f, -cast) }); if (b.FishTold(cast, out _)) wrong++; FishWord f = default; double from = c.Net.Now; for (int i = 0; i < 400 && !b.FishTold(cast, out f); i++) { c.For(0.02); Host(); } slowest = Math.Max(slowest, c.Net.Now - from);
                if (!f.Any || f.Cast != cast || f.Kind == FishKind.None) { wrong++; continue; } if (k % 2 == 0) { b.AskFish(new FishAsk { Do = FishDo.In, Cast = cast }); continue; }
                b.AskFish(new FishAsk { Do = FishDo.Landed, Cast = cast }); taken++; if (k % 4 == 1) b.AskFish(new FishAsk { Do = FishDo.Landed, Cast = cast }); for (int i = 0; i < 400 && b.World.Things[fish].Place != Place.Held; i++) { c.For(0.02); Host(); }
                c.For(wait); Host(); if (b.World.Things[fish].Place != Place.Held || b.World.Things[fish].Who != 1) wrong++; if (!b.PutDown(fish, Vector3.up, Quaternion.identity, Vector3.zero)) wrong++; c.For(wait); if (a.World.Things[fish].Place != Place.Loose) wrong++; a.Burn(fish); c.For(wait);
            }
            c.For(wait); Check(wrong == 0, $"every cast is answered and every fish is theirs, {wrong} wrong, {sky.Name}"); Check(given == taken && got == taken && made.Count == taken, $"one fish for each landed: {given} given, {got} came, of {taken}, {sky.Name}"); Check(a.World.Hash() == b.World.Hash(), "both agree afterwards, " + sky.Name);
            Check(!a.Give(fish, 2) && !b.Give(fish, 1) && a.Give(fish, 0) && !a.Give(fish, 1), "only the host gives, to one of the two, and not out of the other's hands"); Note($"fishing, {sky.Name}: what bites is known after {slowest * 1000:0} ms at most");
        }
    }
}
