using UnityEngine;

namespace MarsBase.Utilities
{
    public static class MathUtilities
    {
        public static float Map(float value, float fromMin, float fromMax, float toMin, float toMax)
        {
            return (value - fromMin) / (fromMax - fromMin) * (toMax - toMin) + toMin;
        }

        public static float Clamp01(float value)
        {
            return Mathf.Clamp(value, 0f, 1f);
        }

        public static float SmoothStep(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        public static Vector3 SnapToGrid(Vector3 position, float gridSize)
        {
            return new Vector3(
                Mathf.Floor(position.x / gridSize) * gridSize,
                position.y,
                Mathf.Floor(position.z / gridSize) * gridSize
            );
        }

        public static Color HexToColor(string hex)
        {
            if (string.IsNullOrEmpty(hex)) return Color.white;

            hex = hex.TrimStart('#');
            if (hex.Length == 6)
            {
                byte r = byte.Parse(hex.Substring(0, 2), System.Globalization.NumberStyles.HexNumber);
                byte g = byte.Parse(hex.Substring(2, 2), System.Globalization.NumberStyles.HexNumber);
                byte b = byte.Parse(hex.Substring(4, 2), System.Globalization.NumberStyles.HexNumber);
                return new Color(r / 255f, g / 255f, b / 255f);
            }
            return Color.white;
        }

        public static float DistanceXZ(Vector3 a, Vector3 b)
        {
            Vector2 a2 = new Vector2(a.x, a.z);
            Vector2 b2 = new Vector2(b.x, b.z);
            return Vector2.Distance(a2, b2);
        }
    }

    public static class Vector2IntExtensions
    {
        public static Vector2Int Rotate90(this Vector2Int vec)
        {
            return new Vector2Int(-vec.y, vec.x);
        }

        public static Vector2Int Rotate180(this Vector2Int vec)
        {
            return new Vector2Int(-vec.x, -vec.y);
        }

        public static Vector2Int Rotate270(this Vector2Int vec)
        {
            return new Vector2Int(vec.y, -vec.x);
        }

        public static int ManhattanDistance(this Vector2Int a, Vector2Int b)
        {
            return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
        }
    }
}
