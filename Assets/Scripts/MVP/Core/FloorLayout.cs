using System;
using System.Collections.Generic;

namespace TFC.Core
{
    [Flags]
    public enum Doors { None = 0, North = 1, East = 2, South = 4, West = 8 }

    public readonly struct GridPos : IEquatable<GridPos>
    {
        public int X { get; }
        public int Y { get; }
        public GridPos(int x, int y) { X = x; Y = y; }

        /// <summary>Souřadnice sousedního pole ve směru dveří (sever = +Y).</summary>
        public GridPos Step(Doors dir)
        {
            switch (dir)
            {
                case Doors.North: return new GridPos(X, Y + 1);
                case Doors.South: return new GridPos(X, Y - 1);
                case Doors.East: return new GridPos(X + 1, Y);
                case Doors.West: return new GridPos(X - 1, Y);
                default: throw new ArgumentException("Očekává se jeden směr.", nameof(dir));
            }
        }

        public bool Equals(GridPos o) => X == o.X && Y == o.Y;
        public override bool Equals(object obj) => obj is GridPos o && Equals(o);
        public override int GetHashCode() => (X * 397) ^ Y;
        public override string ToString() => "(" + X + "," + Y + ")";
    }

    public class RoomNode
    {
        public int Id { get; }
        public GridPos Pos { get; }
        public Doors Doors { get; internal set; }
        /// <summary>Počet kroků po dveřích od startovní místnosti (BFS).</summary>
        public int DistanceFromStart { get; internal set; }
        /// <summary>Který ruční šablonu místnosti použít (index do seznamu šablon).</summary>
        public int TemplateIndex { get; internal set; }
        public bool IsStart { get; internal set; }
        public bool HasStairsDown { get; internal set; }
        public bool HasWell { get; internal set; }

        internal RoomNode(int id, GridPos pos) { Id = id; Pos = pos; }
    }

    /// <summary>Výsledek generátoru: graf místností na mřížce. Čistá data bez Unity.</summary>
    public class FloorLayout
    {
        public int Seed { get; }
        public IReadOnlyList<RoomNode> Rooms { get; }
        public RoomNode Start { get; }
        public RoomNode StairsDown { get; }
        /// <summary>Místnost se studnou, nebo null, když patro studnu nemá.</summary>
        public RoomNode WellRoom { get; internal set; }

        internal FloorLayout(int seed, List<RoomNode> rooms, RoomNode start, RoomNode stairs)
        {
            Seed = seed; Rooms = rooms; Start = start; StairsDown = stairs;
        }

        public RoomNode At(GridPos p)
        {
            foreach (var r in Rooms) if (r.Pos.Equals(p)) return r;
            return null;
        }

        /// <summary>Místnost za dveřmi daným směrem, nebo null, když tam dveře nejsou.</summary>
        public RoomNode Neighbor(RoomNode room, Doors dir)
        {
            if ((room.Doors & dir) == 0) return null;
            return At(room.Pos.Step(dir));
        }

        /// <summary>Místnosti na nejkratší cestě od startu ke schodům, obě včetně.</summary>
        public List<RoomNode> WayToStairs()
        {
            var way = new List<RoomNode> { StairsDown };
            for (var at = StairsDown; at != Start;)
            {
                RoomNode closer = null;
                foreach (var dir in new[] { Doors.North, Doors.East, Doors.South, Doors.West })
                {
                    var next = Neighbor(at, dir);
                    if (next != null && next.DistanceFromStart == at.DistanceFromStart - 1) { closer = next; break; }
                }
                if (closer == null) break;
                way.Insert(0, at = closer);
            }
            return way;
        }

        /// <summary>Textový otisk rozložení pro porovnání (seed → stejný otisk).</summary>
        public string Signature()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var r in Rooms)
                sb.Append(r.Pos).Append(':').Append((int)r.Doors).Append(':').Append(r.TemplateIndex)
                  .Append(r.IsStart ? "S" : "").Append(r.HasStairsDown ? "D" : "").Append(r.HasWell ? "W" : "").Append(';');
            return sb.ToString();
        }
    }
}
