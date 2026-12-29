using System;
using UnityEngine;

namespace Ahoy.Net
{
    /// <summary>
    /// Writes a message into a buffer it is given. Running out of room never throws: Ok turns false and the rest is skipped.
    /// </summary>
    public sealed class Writer
    {
        public byte[] Data { get; private set; }
        public int Length { get; private set; }
        public bool Ok { get; private set; }

        public Writer(int size) { Data = new byte[size]; Ok = true; }
        public Writer Begin(Msg type) { Length = 0; Ok = true; Byte((byte)type); return this; }

        public void Byte(byte v) { if (Length < Data.Length) Data[Length++] = v; else Ok = false; }
        public void Bool(bool v) => Byte(v ? (byte)1 : (byte)0);
        public void UShort(ushort v) { Byte((byte)v); Byte((byte)(v >> 8)); }
        public void Short(short v) => UShort((ushort)v);
        public void UInt(uint v) { UShort((ushort)v); UShort((ushort)(v >> 16)); }
        public void Int(int v) => UInt((uint)v);
        public void ULong(ulong v) { UInt((uint)v); UInt((uint)(v >> 32)); }

        public void Fixed(float v, float scale) => Short((short)Pack.Whole(v * scale, -32767, 32767));
        public void Pos(Vector3 v) { Fixed(v.x, Pack.PosScale); Fixed(v.y, Pack.PosScale); Fixed(v.z, Pack.PosScale); }
        /// As fine as Pos, but good for 20 km: for anyone who may be out at sea.
        public void Far(Vector3 v) { Wide(v.x); Wide(v.y); Wide(v.z); }
        void Wide(float v) { int n = Pack.Whole(v * Pack.PosScale, -Pack.MostWide, Pack.MostWide); UShort((ushort)n); Byte((byte)(n >> 16)); }
        public void Vel(Vector3 v) { Fixed(v.x, Pack.VelScale); Fixed(v.y, Pack.VelScale); Fixed(v.z, Pack.VelScale); }
        public void Turn(float degrees) => UShort((ushort)Pack.Whole(Pack.Wrap(degrees, 360f) * (65536f / 360f), 0, 65535));
        /// 0..1 in a byte.
        public void Part(float v) => Byte((byte)Pack.Whole(v * 255f, 0, 255));

        /// 0..1 in two bytes.
        public void Fine(float v) => UShort((ushort)Pack.Whole(v * 65535f, 0, 65535));
        /// Exactly as it is.
        public void Real(float v) => Int(BitConverter.SingleToInt32Bits(v));

        /// Leaves out the largest of the four numbers, which the other three give away. 32 bits, good to about a tenth of a degree.
        public void Rot(Quaternion q)
        {
            q = Pack.Sound(q);
            float a = Mathf.Abs(q.x), b = Mathf.Abs(q.y), c = Mathf.Abs(q.z), d = Mathf.Abs(q.w);
            int skip = 3; float most = d;
            if (a > most) { skip = 0; most = a; }
            if (b > most) { skip = 1; most = b; }
            if (c > most) skip = 2;
            float sign = (skip == 0 ? q.x : skip == 1 ? q.y : skip == 2 ? q.z : q.w) < 0f ? -1f : 1f;
            uint bits = (uint)skip;
            for (int i = 0; i < 4; i++)
            {
                if (i == skip) continue;
                float v = (i == 0 ? q.x : i == 1 ? q.y : i == 2 ? q.z : q.w) * sign;
                bits = bits << 10 | (uint)Pack.Whole((v * Pack.Root2 + 1f) * 0.5f * 1023f, 0, 1023);
            }
            UInt(bits);
        }
    }

    /// <summary>
    /// Reads a message somebody else sent, so nothing in it is trusted. Reading past the end gives zeros and turns Ok false; it
    /// never throws and never makes anything. Check Done once at the end, before using any of what was read.
    /// </summary>
    public sealed class Reader
    {
        byte[] _data = Array.Empty<byte>();
        int _at, _length;
        public bool Ok { get; private set; }
        /// Everything made sense and nothing is left over.
        public bool Done => Ok && _at == _length;
        public int Left => _length - _at;

        public Reader Begin(byte[] data, int length)
        {
            _data = data ?? Array.Empty<byte>(); _at = 0; Ok = length > 0 && length <= _data.Length;
            _length = Ok ? length : 0;
            return this;
        }

        public void Fail() { Ok = false; }

        public byte Byte() { if (Ok && _at < _length) return _data[_at++]; Ok = false; return 0; }
        public ushort UShort() { int a = Byte(), b = Byte(); return (ushort)(a | b << 8); }
        public short Short() => (short)UShort();
        public uint UInt() { uint a = UShort(), b = UShort(); return a | b << 16; }
        public int Int() => (int)UInt();
        public ulong ULong() { ulong a = UInt(), b = UInt(); return a | b << 32; }
        public bool Bool() => Byte(1) != 0;
        /// A number that must be no bigger than this.
        public byte Byte(int max) { byte v = Byte(); if (v <= max) return v; Ok = false; return 0; }

        public float Fixed(float scale) => Short() / scale;
        public Vector3 Pos() { float x = Fixed(Pack.PosScale), y = Fixed(Pack.PosScale); return new Vector3(x, y, Fixed(Pack.PosScale)); }
        public Vector3 Far() { float x = Wide(), y = Wide(); return new Vector3(x, y, Wide()); }
        float Wide() { int low = UShort(); return (low | (sbyte)Byte() << 16) / Pack.PosScale; }
        public Vector3 Vel() { float x = Fixed(Pack.VelScale), y = Fixed(Pack.VelScale); return new Vector3(x, y, Fixed(Pack.VelScale)); }
        public float Turn() => UShort() * (360f / 65536f);
        public float Part() => Byte() / 255f;
        public float Fine() => UShort() / 65535f;
        /// A number no further from 0 than this.
        public float Real(float most) { float v = BitConverter.Int32BitsToSingle(Int()); if (v >= -most && v <= most) return v; Ok = false; return 0f; }

        public Quaternion Rot()
        {
            uint bits = UInt(); int skip = (int)(bits >> 30), shift = 20; float left = 1f;
            float x = 0f, y = 0f, z = 0f, w = 0f;
            for (int i = 0; i < 4; i++)
            {
                if (i == skip) continue;
                float v = ((bits >> shift & 1023) / 1023f * 2f - 1f) / Pack.Root2; shift -= 10; left -= v * v;
                if (i == 0) x = v; else if (i == 1) y = v; else if (i == 2) z = v; else w = v;
            }
            float big = Mathf.Sqrt(Mathf.Max(0f, left));
            if (skip == 0) x = big; else if (skip == 1) y = big; else if (skip == 2) z = big; else w = big;
            return Pack.Sound(new Quaternion(x, y, z, w));
        }
    }

    /// <summary>How numbers are squeezed, and the bits of rotation maths that must also run outside Unity.</summary>
    public static class Pack
    {
        /// Quarter of a centimetre, out to 80 m. A 500th of a metre a second, out to 65.
        public const float PosScale = 400f, VelScale = 500f, Root2 = 1.41421356f;
        public const int MostWide = 8388607;

        /// Nearest whole number within limits. Anything that isn't a number becomes 0, or the nearest limit to it.
        public static int Whole(float v, int min, int max)
        {
            if (float.IsNaN(v)) v = 0f;
            if (v <= min) return min;
            if (v >= max) return max;
            return (int)Math.Round(v);
        }

        /// Into 0 .. size, whatever comes in.
        public static float Wrap(float v, float size)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) return 0f;
            v %= size;
            return v < 0f ? v + size : v;
        }

        /// The short way round from a to b, in degrees.
        public static float Between(float a, float b) { float d = Wrap(b - a, 360f); return d > 180f ? d - 360f : d; }

        public static bool Sane(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
        public static bool Sane(Vector3 v) => Sane(v.x) && Sane(v.y) && Sane(v.z);

        /// Length one, always.
        public static Quaternion Sound(Quaternion q)
        {
            float n = q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w;
            if (!Sane(n) || n < 1e-6f) return new Quaternion(0f, 0f, 0f, 1f);
            n = 1f / Mathf.Sqrt(n);
            return new Quaternion(q.x * n, q.y * n, q.z * n, q.w * n);
        }

        /// The straight way between two turns: close enough to the curved one between two samples a twentieth of a second apart.
        public static Quaternion Mix(Quaternion a, Quaternion b, float t)
        {
            float s = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w < 0f ? -t : t, r = 1f - t;
            return Sound(new Quaternion(a.x * r + b.x * s, a.y * r + b.y * s, a.z * r + b.z * s, a.w * r + b.w * s));
        }

        /// Which way something faces, in degrees, however else it leans.
        public static float Heading(Quaternion q) => Wrap(Mathf.Atan2(2f * (q.w * q.y + q.x * q.z), 1f - 2f * (q.x * q.x + q.y * q.y)) * Mathf.Rad2Deg, 360f);

        public static Quaternion Undo(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
    }
}
