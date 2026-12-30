using Ahoy.AtSea;

namespace Ahoy.Net
{
    // The map somebody draws. Only the host adds to it, and the guest is told what is new: which squares have been seen, never a picture. All of it at once
    // for whoever has just come, and after that a few bytes at a time, by the line that loses nothing.
    public sealed partial class Session
    {
        const double ChartEvery = 0.5; const int MostChartBytes = 120;
        /// Host: what the guest has of it. Guest: what the host has said.
        IslandChart _chart; double _chartNext;

        void ForgetChart() { _chart = null; _chartNext = 0; }

        /// Guest: the map as it is by now, or null as long as there is none.
        public IslandChart Chart => IsHost ? null : _chart;

        /// Host, every frame there is one.
        public void ShowChart(IslandChart c)
        {
            if (!IsHost || !FriendHere || _truth.Stage != Stage.Sea || _now < _chartNext && _chart != null) return; _chartNext = _now + ChartEvery;
            bool whole = _chart == null || _chart.Island != c.Island || _chart.Bark != c.Bark; int news = 0;
            if (!whole) { for (int i = 0; i < IslandChart.Bytes; i++) if (c[i] != _chart[i]) news++; if (news == 0 && c.Found == _chart.Found && c.RaftX == _chart.RaftX && c.RaftZ == _chart.RaftZ) return; whole = news > MostChartBytes; }
            _w.Begin(Msg.Chart); _w.Byte(_truth.Run); _w.Byte((byte)((whole ? 1 : 0) | (c.Bark ? 2 : 0))); _w.UInt(c.Island); _w.Byte(c.Found); _w.Byte(c.RaftX); _w.Byte(c.RaftZ);
            if (whole) for (int i = 0; i < IslandChart.Bytes; i++) _w.Byte(c[i]);
            else { _w.Byte((byte)news); for (int i = 0; i < IslandChart.Bytes; i++) if (c[i] != _chart[i]) { _w.UShort((ushort)i); _w.Byte(c[i]); } }
            if (!SendReliable()) return; // told again in a moment
            if (whole) _chart = new IslandChart(c.Island, c.Bark); for (int i = 0; i < IslandChart.Bytes; i++) _chart.Add(i, c[i]); _chart.Marks(c.Found, c.RaftX, c.RaftZ);
        }

        readonly byte[] _chartBytes = new byte[IslandChart.Bytes];
        bool ReadChart()
        {
            byte run = _r.Byte(); int f = _r.Byte(3); uint island = _r.UInt(); byte found = _r.Byte(), x = _r.Byte(IslandChart.NoRaft), z = _r.Byte(); System.Array.Clear(_chartBytes, 0, _chartBytes.Length);
            if ((f & 1) != 0) for (int i = 0; i < IslandChart.Bytes; i++) _chartBytes[i] = _r.Byte();
            else for (int n = _r.Byte(MostChartBytes); n > 0; n--) { int i = _r.UShort(); byte b = _r.Byte(); if (!_r.Ok || i >= IslandChart.Bytes) return false; _chartBytes[i] = b; }
            if (!_r.Done) return false; if (run != _shown.Run || _shown.Stage != Stage.Sea) return true;
            bool bark = (f & 2) != 0; if (_chart == null || _chart.Island != island || _chart.Bark != bark) { if ((f & 1) == 0) return true; _chart = new IslandChart(island, bark); }
            for (int i = 0; i < IslandChart.Bytes; i++) if (_chartBytes[i] != 0) _chart.Add(i, _chartBytes[i]); _chart.Marks(found, x, z); return true;
        }
    }
}
