namespace Yawha.Building
{
    using System;

    public enum EdgeAxis { V, H }

    public readonly struct EdgeId : IEquatable<EdgeId>
    {
        public EdgeId(EdgeAxis axis, int x, int z)
        {
            Axis = axis;
            X = x;
            Z = z;
        }

        public EdgeAxis Axis { get; }
        public int X { get; }
        public int Z { get; }

        public static bool operator ==(EdgeId a, EdgeId b) => a.Equals(b);
        public static bool operator !=(EdgeId a, EdgeId b) => !a.Equals(b);

        public bool Equals(EdgeId other) => Axis == other.Axis && X == other.X && Z == other.Z;

        public override bool Equals(object obj) => obj is EdgeId other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Axis, X, Z);

        public override string ToString() => $"{Axis}({X},{Z})";
    }
}