// ============================================================
//  TileSetPathing.cs
//  Runtime wrapper around the 3-D pathing data array.
//
//  In Clickteam Fusion the original code used a special
//  "Array" object called TileSetPathing indexed [row, col, channel].
//  This class is the direct C# equivalent used by the BFS and
//  Dijkstra implementations.
//
//  Channel meanings are documented in PathingChannel (GameConstants).
// ============================================================

using HexTactics.Core;
using UnityEngine;

namespace HexTactics.Data
{
    public class TileSetPathing
    {
        private readonly int[,,] _data;

        public int Rows    { get; }
        public int Cols    { get; }
        public int Channels { get; }

        public TileSetPathing(int rows, int cols, int channels = 8)
        {
            Rows     = rows;
            Cols     = cols;
            Channels = channels;
            _data    = new int[rows, cols, channels];
        }

        // ── Accessors ───────────────────────────────────────
        public int Read(int row, int col, int channel)
        {
            if (!InBounds(row, col)) return 0;
            return _data[row, col, channel];
        }

        public void Write(int row, int col, int channel, int value)
        {
            if (!InBounds(row, col)) return;
            _data[row, col, channel] = value;
        }

        public bool InBounds(int row, int col)
            => row >= 0 && row < Rows && col >= 0 && col < Cols;

        // ── Convenience helpers ─────────────────────────────
        public int RemainingBudget(int row, int col)
            => Read(row, col, PathingChannel.RemainingBudget);

        public int GroundPenalty(int row, int col)
            => Read(row, col, PathingChannel.GroundPenalty);

        public int WaterPenalty(int row, int col)
            => Read(row, col, PathingChannel.WaterPenalty);

        public int FirePenalty(int row, int col)
            => Read(row, col, PathingChannel.FirePenalty);

        public int Elevation(int row, int col)
            => Read(row, col, PathingChannel.Elevation);

        public int ParentPointer(int row, int col)
            => Read(row, col, PathingChannel.ParentPointer);

        public int TileId(int row, int col)
            => Read(row, col, PathingChannel.TileID);

        // ── Reset pathing channels (call at start of each query) ──
        public void ClearPathingChannels()
        {
            for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Cols; c++)
            {
                _data[r, c, PathingChannel.RemainingBudget] = 0;
                _data[r, c, PathingChannel.QueueIndex]      = 0;
                _data[r, c, PathingChannel.ParentPointer]   = 0;
            }
        }
    }
}
