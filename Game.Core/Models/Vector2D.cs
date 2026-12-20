namespace Game.Core.Models
{
    public readonly struct Vector2D
    {
        public double X { get; }
        public double Y { get; }

        public Vector2D(double x, double y)
        {
            X = x;
            Y = y;
        }

        public static Vector2D Zero => new Vector2D(0.0, 0.0);

        public double LengthSquared()
        {
            return (X * X) + (Y * Y);
        }

        public double Length()
        {
            return Math.Sqrt(LengthSquared());
        }

        public Vector2D Normalized()
        {
            double length = Length();
            if (length <= 1e-12)
            {
                return Zero;
            }

            return new Vector2D(X / length, Y / length);
        }

        public static double Distance(Vector2D a, Vector2D b)
        {
            return (a - b).Length();
        }

        public static Vector2D operator +(Vector2D a, Vector2D b)
        {
            return new Vector2D(a.X + b.X, a.Y + b.Y);
        }

        public static Vector2D operator -(Vector2D a, Vector2D b)
        {
            return new Vector2D(a.X - b.X, a.Y - b.Y);
        }

        public static Vector2D operator -(Vector2D v)
        {
            return new Vector2D(-v.X, -v.Y);
        }

        public static Vector2D operator *(Vector2D v, double scalar)
        {
            return new Vector2D(v.X * scalar, v.Y * scalar);
        }

        public static Vector2D operator *(double scalar, Vector2D v)
        {
            return new Vector2D(v.X * scalar, v.Y * scalar);
        }

        public static Vector2D operator /(Vector2D v, double scalar)
        {
            return new Vector2D(v.X / scalar, v.Y / scalar);
        }
    }
}
