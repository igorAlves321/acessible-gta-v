using System;
using System.Globalization;

namespace GTA.Math
{
    /// <summary>Vetor 3D de verdade, com as mesmas contas do Script Hook V .NET (rumo 0 = norte, 90 = oeste).</summary>
    public struct Vector3 : IEquatable<Vector3>
    {
        public float X;
        public float Y;
        public float Z;

        public Vector3(float x, float y, float z) { X = x; Y = y; Z = z; }

        public static Vector3 Zero => new Vector3(0, 0, 0);
        public static Vector3 UnitX => new Vector3(1, 0, 0);
        public static Vector3 UnitY => new Vector3(0, 1, 0);
        public static Vector3 UnitZ => new Vector3(0, 0, 1);
        public static Vector3 WorldUp => new Vector3(0, 0, 1);
        public static Vector3 WorldDown => new Vector3(0, 0, -1);
        public static Vector3 WorldNorth => new Vector3(0, 1, 0);
        public static Vector3 WorldSouth => new Vector3(0, -1, 0);
        public static Vector3 WorldEast => new Vector3(1, 0, 0);
        public static Vector3 WorldWest => new Vector3(-1, 0, 0);
        public static Vector3 RelativeRight => new Vector3(1, 0, 0);
        public static Vector3 RelativeLeft => new Vector3(-1, 0, 0);
        public static Vector3 RelativeFront => new Vector3(0, 1, 0);
        public static Vector3 RelativeBack => new Vector3(0, -1, 0);
        public static Vector3 RelativeTop => new Vector3(0, 0, 1);
        public static Vector3 RelativeBottom => new Vector3(0, 0, -1);

        public float this[int index]
        {
            get => index switch { 0 => X, 1 => Y, 2 => Z, _ => throw new ArgumentOutOfRangeException(nameof(index)) };
            set { switch (index) { case 0: X = value; break; case 1: Y = value; break; case 2: Z = value; break; default: throw new ArgumentOutOfRangeException(nameof(index)); } }
        }

        public Vector3 Normalized => Normalize(this);
        public float Length() => (float)System.Math.Sqrt(X * X + Y * Y + Z * Z);
        public float LengthSquared() => X * X + Y * Y + Z * Z;
        public void Normalize() { this = Normalize(this); }
        public float DistanceTo(Vector3 p) => (p - this).Length();
        public float DistanceToSquared(Vector3 p) => (p - this).LengthSquared();
        public float DistanceTo2D(Vector3 p) => new Vector3(p.X - X, p.Y - Y, 0).Length();
        public float DistanceToSquared2D(Vector3 p) => new Vector3(p.X - X, p.Y - Y, 0).LengthSquared();
        public static float Distance(Vector3 a, Vector3 b) => a.DistanceTo(b);
        public static float DistanceSquared(Vector3 a, Vector3 b) => a.DistanceToSquared(b);
        public static float Distance2D(Vector3 a, Vector3 b) => a.DistanceTo2D(b);
        public static float DistanceSquared2D(Vector3 a, Vector3 b) => a.DistanceToSquared2D(b);

        public static float Angle(Vector3 from, Vector3 to)
        {
            double dot = Dot(from.Normalized, to.Normalized);
            dot = System.Math.Max(-1, System.Math.Min(1, dot));
            return (float)(System.Math.Acos(dot) * 180.0 / System.Math.PI);
        }

        public static float SignedAngle(Vector3 from, Vector3 to, Vector3 planeNormal)
        {
            Vector3 perp = Cross(planeNormal, from);
            float angle = Angle(from, to);
            return Dot(perp, to) < 0 ? -angle : angle;
        }

        public float ToHeading() => (float)((System.Math.Atan2(X, -Y) + System.Math.PI) * (180.0 / System.Math.PI));

        public Vector3 Around(float distance) => this + RandomXY() * distance;

        public Vector3 Round(int decimalPlaces = 2) =>
            new Vector3((float)System.Math.Round(X, decimalPlaces), (float)System.Math.Round(Y, decimalPlaces), (float)System.Math.Round(Z, decimalPlaces));

        private static readonly Random Sorteio = new Random(1);

        public static Vector3 RandomXY()
        {
            double a = Sorteio.NextDouble() * 2 * System.Math.PI;
            return new Vector3((float)System.Math.Cos(a), (float)System.Math.Sin(a), 0);
        }

        public static Vector3 RandomXYZ() => Normalize(new Vector3((float)Sorteio.NextDouble() - 0.5f, (float)Sorteio.NextDouble() - 0.5f, (float)Sorteio.NextDouble() - 0.5f));

        public static Vector3 Add(Vector3 a, Vector3 b) => a + b;
        public static Vector3 Subtract(Vector3 a, Vector3 b) => a - b;
        public static Vector3 Multiply(Vector3 v, float s) => v * s;
        public static Vector3 Multiply(Vector3 a, Vector3 b) => new Vector3(a.X * b.X, a.Y * b.Y, a.Z * b.Z);
        public static Vector3 Divide(Vector3 v, float s) => v / s;
        public static Vector3 Negate(Vector3 v) => -v;
        public static Vector3 Clamp(Vector3 v, Vector3 min, Vector3 max) => new Vector3(
            System.Math.Max(min.X, System.Math.Min(max.X, v.X)), System.Math.Max(min.Y, System.Math.Min(max.Y, v.Y)), System.Math.Max(min.Z, System.Math.Min(max.Z, v.Z)));
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * t;

        public static Vector3 Normalize(Vector3 v)
        {
            float l = v.Length();
            return l == 0 ? Zero : v / l;
        }

        public static float Dot(Vector3 a, Vector3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);

        public static Vector3 Project(Vector3 v, Vector3 onNormal)
        {
            float d = Dot(onNormal, onNormal);
            return d < float.Epsilon ? Zero : onNormal * (Dot(v, onNormal) / d);
        }

        public static Vector3 ProjectOnPlane(Vector3 v, Vector3 planeNormal) => v - Project(v, planeNormal);
        public static Vector3 Reflect(Vector3 v, Vector3 n) => v - n * (2 * Dot(v, n));
        public static Vector3 Minimize(Vector3 a, Vector3 b) => new Vector3(System.Math.Min(a.X, b.X), System.Math.Min(a.Y, b.Y), System.Math.Min(a.Z, b.Z));
        public static Vector3 Maximize(Vector3 a, Vector3 b) => new Vector3(System.Math.Max(a.X, b.X), System.Math.Max(a.Y, b.Y), System.Math.Max(a.Z, b.Z));

        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vector3 operator -(Vector3 v) => new Vector3(-v.X, -v.Y, -v.Z);
        public static Vector3 operator *(Vector3 v, float s) => new Vector3(v.X * s, v.Y * s, v.Z * s);
        public static Vector3 operator *(float s, Vector3 v) => v * s;
        public static Vector3 operator /(Vector3 v, float s) => new Vector3(v.X / s, v.Y / s, v.Z / s);
        public static bool operator ==(Vector3 a, Vector3 b) => a.Equals(b);
        public static bool operator !=(Vector3 a, Vector3 b) => !a.Equals(b);
        public static implicit operator Vector2(Vector3 v) => new Vector2(v.X, v.Y);
        public static implicit operator GTA.Native.InputArgument(Vector3 v) => new GTA.Native.InputArgument(v);

        public float[] ToArray() => new[] { X, Y, Z };
        public override string ToString() => string.Format(CultureInfo.InvariantCulture, "X:{0:0.0} Y:{1:0.0} Z:{2:0.0}", X, Y, Z);
        public string ToString(string format) => string.Format(CultureInfo.InvariantCulture, "X:{0} Y:{1} Z:{2}", X.ToString(format, CultureInfo.InvariantCulture), Y.ToString(format, CultureInfo.InvariantCulture), Z.ToString(format, CultureInfo.InvariantCulture));
        public override int GetHashCode() => HashCode.Combine(X, Y, Z);
        public override bool Equals(object obj) => obj is Vector3 v && Equals(v);
        public bool Equals(Vector3 o) => X == o.X && Y == o.Y && Z == o.Z;
    }

    public struct Vector2 : IEquatable<Vector2>
    {
        public float X;
        public float Y;

        public Vector2(float x, float y) { X = x; Y = y; }

        public static Vector2 Zero => new Vector2(0, 0);
        public static Vector2 UnitX => new Vector2(1, 0);
        public static Vector2 UnitY => new Vector2(0, 1);
        public static Vector2 Up => new Vector2(0, 1);
        public static Vector2 Down => new Vector2(0, -1);
        public static Vector2 Right => new Vector2(1, 0);
        public static Vector2 Left => new Vector2(-1, 0);

        public Vector2 Normalized => Normalize(this);
        public float Length() => (float)System.Math.Sqrt(X * X + Y * Y);
        public float LengthSquared() => X * X + Y * Y;
        public void Normalize() { this = Normalize(this); }
        public float DistanceTo(Vector2 p) => (p - this).Length();
        public float DistanceToSquared(Vector2 p) => (p - this).LengthSquared();
        public static float Distance(Vector2 a, Vector2 b) => a.DistanceTo(b);
        public static float DistanceSquared(Vector2 a, Vector2 b) => a.DistanceToSquared(b);
        public static float Angle(Vector2 from, Vector2 to) => System.Math.Abs(SignedAngle(from, to));
        public static float SignedAngle(Vector2 from, Vector2 to) =>
            (float)((System.Math.Atan2(to.Y, to.X) - System.Math.Atan2(from.Y, from.X)) * 180.0 / System.Math.PI);
        public float ToHeading() => (float)((System.Math.Atan2(X, -Y) + System.Math.PI) * (180.0 / System.Math.PI));
        public static Vector2 Normalize(Vector2 v) { float l = v.Length(); return l == 0 ? Zero : v / l; }
        public static float Dot(Vector2 a, Vector2 b) => a.X * b.X + a.Y * b.Y;
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => a + (b - a) * t;
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.X + b.X, a.Y + b.Y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.X - b.X, a.Y - b.Y);
        public static Vector2 operator -(Vector2 v) => new Vector2(-v.X, -v.Y);
        public static Vector2 operator *(Vector2 v, float s) => new Vector2(v.X * s, v.Y * s);
        public static Vector2 operator *(float s, Vector2 v) => v * s;
        public static Vector2 operator /(Vector2 v, float s) => new Vector2(v.X / s, v.Y / s);
        public static bool operator ==(Vector2 a, Vector2 b) => a.Equals(b);
        public static bool operator !=(Vector2 a, Vector2 b) => !a.Equals(b);
        public static implicit operator Vector3(Vector2 v) => new Vector3(v.X, v.Y, 0);
        public override string ToString() => string.Format(CultureInfo.InvariantCulture, "X:{0} Y:{1}", X, Y);
        public override int GetHashCode() => HashCode.Combine(X, Y);
        public override bool Equals(object obj) => obj is Vector2 v && Equals(v);
        public bool Equals(Vector2 o) => X == o.X && Y == o.Y;
    }

    public struct Quaternion : IEquatable<Quaternion>
    {
        public float X;
        public float Y;
        public float Z;
        public float W;

        public Quaternion(float x, float y, float z, float w) { X = x; Y = y; Z = z; W = w; }

        public Quaternion(Vector3 axis, float angle)
        {
            Vector3 n = Vector3.Normalize(axis);
            float s = (float)System.Math.Sin(angle / 2);
            X = n.X * s; Y = n.Y * s; Z = n.Z * s; W = (float)System.Math.Cos(angle / 2);
        }

        public static Quaternion Identity => new Quaternion(0, 0, 0, 1);

        /// <summary>Ângulos em graus, como no SHVDN: z = rumo, x = inclinação, y = rolagem.</summary>
        public static Quaternion Euler(float zaxis, float xaxis, float yaxis)
        {
            const float g = (float)(System.Math.PI / 180);
            return new Quaternion(Vector3.UnitZ, zaxis * g) * new Quaternion(Vector3.UnitX, xaxis * g) * new Quaternion(Vector3.UnitY, yaxis * g);
        }

        public static Quaternion Euler(Vector3 euler) => Euler(euler.Z, euler.X, euler.Y);

        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(
            a.W * b.X + a.X * b.W + a.Y * b.Z - a.Z * b.Y,
            a.W * b.Y - a.X * b.Z + a.Y * b.W + a.Z * b.X,
            a.W * b.Z + a.X * b.Y - a.Y * b.X + a.Z * b.W,
            a.W * b.W - a.X * b.X - a.Y * b.Y - a.Z * b.Z);

        public static Vector3 operator *(Quaternion q, Vector3 p)
        {
            Vector3 u = new Vector3(q.X, q.Y, q.Z);
            return u * (2 * Vector3.Dot(u, p)) + p * (q.W * q.W - Vector3.Dot(u, u)) + Vector3.Cross(u, p) * (2 * q.W);
        }

        public Vector3 RotateTransform(Vector3 point) => this * point;
        public static Vector3 RotateTransform(Quaternion q, Vector3 point) => q * point;
        public static bool operator ==(Quaternion a, Quaternion b) => a.Equals(b);
        public static bool operator !=(Quaternion a, Quaternion b) => !a.Equals(b);
        public override int GetHashCode() => HashCode.Combine(X, Y, Z, W);
        public override bool Equals(object obj) => obj is Quaternion q && Equals(q);
        public bool Equals(Quaternion o) => X == o.X && Y == o.Y && Z == o.Z && W == o.W;
    }
}
