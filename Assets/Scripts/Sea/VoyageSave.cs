using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// Saving: the seed, and only what is no longer as the seed made it. A few hundred letters of text.
    public sealed partial class Voyage
    {
        const byte Version = 1;

        public string Save()
        {
            if (Site != null) Remember(Site.Find, Site.Done, new[] { Site.Memory });
            if (Stay != null) Remember(Stay.Find, false, Stay.Memory());
            using var ms = new MemoryStream(); var w = new BinaryWriter(ms);
            w.Write(Version); w.Write(Chart.Seed); w.Write(Time); w.Write(dice.State); w.Write(Chart.Weather.Curse);
            Put(w, Nav.At); Put(w, Nav.Velocity); w.Write(Nav.Heading); w.Write(Nav.Hauled); w.Write(Ashore); Put(w, Captain);
            foreach (var b in Hull.Boards) w.Write((byte)b);
            foreach (var f in new[] { Body.Food, Body.Water, Body.Warmth, Body.Injury, Body.Wet, Body.Critical, Stores.Drinks }) w.Write(f);
            foreach (var i in new[] { Stores.Food, Stores.Boards, Stores.Wood, Stores.Oil, Stores.Hardtack, Stores.Limes, Stores.Shots, Stores.Pork }) w.Write((short)i);
            Put(w, Stores.Items); Put(w, CrewAboard); foreach (var p in Leavings.Places) Put(w, Left.At[p]);
            w.Write((byte)Shark.Mood); w.Write(Shark.Timer); w.Write(Shark.From); w.Write(Shark.Lunges); w.Write(Shark.Stirred); w.Write(Shark.Held); w.Write(Lashed); Put(w, new List<string>(Rigged)); w.Write(trap); w.Write(rain);
            w.Write(quiet); w.Write(crewMeal); w.Write(friendRested); w.Write(guestNo); w.Write(storySlot); w.Write(again); w.Write(calmUntil); w.Write(WhaleFriend); w.Write(BeaconLit);
            foreach (var d in due) w.Write(d);
            w.Write(Seen.Count); foreach (var s in Seen) w.Write(s);
            w.Write(memory.Count); foreach (var m in memory) { w.Write(m.Key); w.Write((byte)m.Value.Length); foreach (var v in m.Value) w.Write((short)v); }
            Put(w, Chart.FirstDay[0].At); Put(w, Chart.FirstDay[0].Cargo);
            w.Write((byte)Guests.Count);
            foreach (var g in Guests) { w.Write(g.Id); w.Write((byte)g.Kind); Put(w, g.At); Put(w, g.Drift); w.Write(g.Leaves); w.Write(g.Seed); w.Write(g.Facing); w.Write(g.Tier); w.Write(g.Again); Put(w, g.Cargo); }
            w.Flush(); return Convert.ToBase64String(ms.ToArray());
        }

        /// Null if the text is damaged or from another version, so the caller can offer a new voyage instead.
        public static Voyage Resume(string text)
        {
            try
            {
                using var ms = new MemoryStream(Convert.FromBase64String(text ?? "")); var r = new BinaryReader(ms);
                if (r.ReadByte() != Version) return null;
                var v = new Voyage(r.ReadUInt32()); v.Time = r.ReadSingle(); v.dice.State = r.ReadUInt32(); v.Chart.Weather.Curse = r.ReadSingle();
                v.Nav.At = V2(r); v.Nav.Velocity = V2(r); v.Nav.Heading = r.ReadSingle(); v.Nav.Hauled = r.ReadSingle(); bool ashore = r.ReadBoolean(); v.Captain = V2(r);
                for (int i = 0; i < v.Hull.Boards.Length; i++) v.Hull.Boards[i] = (BoardState)r.ReadByte();
                var b = v.Body; b.Food = r.ReadSingle(); b.Water = r.ReadSingle(); b.Warmth = r.ReadSingle(); b.Injury = r.ReadSingle(); b.Wet = r.ReadSingle(); b.Critical = r.ReadSingle();
                var s = v.Stores; s.Drinks = r.ReadSingle(); s.Food = r.ReadInt16(); s.Boards = r.ReadInt16(); s.Wood = r.ReadInt16(); s.Oil = r.ReadInt16(); s.Hardtack = r.ReadInt16(); s.Limes = r.ReadInt16(); s.Shots = r.ReadInt16(); s.Pork = r.ReadInt16();
                Get(r, s.Items); Get(r, v.CrewAboard); foreach (var p in Leavings.Places) Get(r, v.Left.At[p]);
                v.Shark.Mood = (SharkMood)r.ReadByte(); v.Shark.Timer = r.ReadSingle(); v.Shark.From = r.ReadSingle(); v.Shark.Lunges = r.ReadInt32(); v.Shark.Stirred = r.ReadSingle(); v.Shark.Held = r.ReadSingle(); v.Lashed = r.ReadBoolean(); var rigged = new List<string>(); Get(r, rigged); foreach (var g in rigged) v.Rigged.Add(g); v.trap = r.ReadSingle(); v.rain = r.ReadSingle();
                v.quiet = r.ReadSingle(); v.crewMeal = r.ReadSingle(); v.friendRested = r.ReadSingle(); v.guestNo = r.ReadInt32(); v.storySlot = r.ReadInt32(); v.again = r.ReadInt32(); v.calmUntil = r.ReadSingle(); v.WhaleFriend = r.ReadBoolean(); v.BeaconLit = r.ReadBoolean();
                for (int i = 0; i < v.due.Length; i++) v.due[i] = r.ReadSingle();
                for (int n = r.ReadInt32(); n > 0; n--) v.Seen.Add(r.ReadInt64());
                for (int n = r.ReadInt32(); n > 0; n--) { long k = r.ReadInt64(); var a = new int[r.ReadByte()]; for (int i = 0; i < a.Length; i++) a[i] = r.ReadInt16(); v.memory[k] = a; }
                v.Chart.FirstDay[0].At = V2(r); v.Chart.FirstDay[0].Cargo = Cargo(r);
                for (int n = r.ReadByte(); n > 0; n--) v.Guests.Add(new Find { Guest = true, Id = r.ReadInt64(), Kind = (FindKind)r.ReadByte(), At = V2(r), Drift = V2(r), Leaves = r.ReadSingle(), Seed = r.ReadUInt32(), Facing = r.ReadSingle(), Tier = r.ReadInt32(), Again = r.ReadBoolean(), Cargo = Cargo(r) });
                v.Now = v.Chart.Weather.At(v.Time); v.IslandHere = v.Chart.IslandAt(v.Nav.At);
                if (v.IslandHere != null) { v.Stay = new IslandStay(v.IslandHere, v.Chart.Shape(v.IslandHere), v.memory.TryGetValue(v.IslandHere.Id, out var m) ? Tail(m) : null); v.Ashore = ashore; }
                return v;
            }
            catch (Exception e) when (e is FormatException || e is IOException || e is ArgumentException) { return null; }
        }

        static void Put(BinaryWriter w, Vector2 v) { w.Write(v.x); w.Write(v.y); }
        static Vector2 V2(BinaryReader r) { float x = r.ReadSingle(); return new Vector2(x, r.ReadSingle()); }
        static void Put(BinaryWriter w, List<string> l) { w.Write((byte)l.Count); foreach (var s in l) w.Write(s); }
        static void Get(BinaryReader r, List<string> l) { l.Clear(); for (int n = r.ReadByte(); n > 0; n--) l.Add(r.ReadString()); }
        static void Put(BinaryWriter w, Loot[] c) { w.Write((byte)(c?.Length ?? 0)); if (c != null) foreach (var l in c) { w.Write(l.Id); w.Write((byte)l.N); } }
        static Loot[] Cargo(BinaryReader r) { int n = r.ReadByte(); if (n == 0) return null; var c = new Loot[n]; for (int i = 0; i < n; i++) { string id = r.ReadString(); c[i] = new Loot(id, r.ReadByte()); } return c; }
    }
}
