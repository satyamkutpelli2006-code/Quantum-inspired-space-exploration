using UnityEngine;

namespace QuantumVerse.Core.Math
{
    /// <summary>
    /// Lightweight 3D Perlin / Simplex style fractal gradient noise utility for deterministic procedural planet generation.
    /// Thread-safe and allocation-free in hot loops.
    /// </summary>
    public static class FastNoise
    {
        private static readonly int[] Permutation = new int[512];

        static FastNoise()
        {
            int[] p = new int[256];
            for (int i = 0; i < 256; i++) p[i] = i;

            // Deterministic shuffle
            int seed = 1337;
            System.Random rand = new System.Random(seed);
            for (int i = 255; i > 0; i--)
            {
                int swapIndex = rand.Next(i + 1);
                int temp = p[i];
                p[i] = p[swapIndex];
                p[swapIndex] = temp;
            }

            for (int i = 0; i < 512; i++)
            {
                Permutation[i] = p[i & 255];
            }
        }

        public static float Evaluate(float x, float y, float z)
        {
            int X = Mathf.FloorToInt(x) & 255;
            int Y = Mathf.FloorToInt(y) & 255;
            int Z = Mathf.FloorToInt(z) & 255;

            x -= Mathf.Floor(x);
            y -= Mathf.Floor(y);
            z -= Mathf.Floor(z);

            float u = Fade(x);
            float v = Fade(y);
            float w = Fade(z);

            int A = Permutation[X] + Y;
            int AA = Permutation[A] + Z;
            int AB = Permutation[A + 1] + Z;
            int B = Permutation[X + 1] + Y;
            int BA = Permutation[B] + Z;
            int BB = Permutation[B + 1] + Z;

            float result = Lerp(w,
                Lerp(v,
                    Lerp(u, Grad(Permutation[AA], x, y, z), Grad(Permutation[BA], x - 1, y, z)),
                    Lerp(u, Grad(Permutation[AB], x, y - 1, z), Grad(Permutation[BB], x - 1, y - 1, z))),
                Lerp(v,
                    Lerp(u, Grad(Permutation[AA + 1], x, y, z - 1), Grad(Permutation[BA + 1], x - 1, y, z - 1)),
                    Lerp(u, Grad(Permutation[AB + 1], x, y - 1, z - 1), Grad(Permutation[BB + 1], x - 1, y - 1, z - 1))));

            return (result + 1f) * 0.5f; // Normalized [0, 1]
        }

        public static float FractalNoise3D(Vector3 position, int octaves, float persistence, float lacunarity, float frequency)
        {
            float total = 0f;
            float amplitude = 1f;
            float maxVal = 0f;

            for (int i = 0; i < octaves; i++)
            {
                total += Evaluate(position.x * frequency, position.y * frequency, position.z * frequency) * amplitude;
                maxVal += amplitude;
                amplitude *= persistence;
                frequency *= lacunarity;
            }

            return maxVal > 0f ? (total / maxVal) : 0f;
        }

        private static float Fade(float t) => t * t * t * (t * (t * 6 - 15) + 10);
        private static float Lerp(float t, float a, float b) => a + t * (b - a);

        private static float Grad(int hash, float x, float y, float z)
        {
            int h = hash & 15;
            float u = h < 8 ? x : y;
            float v = h < 4 ? y : (h == 12 || h == 14 ? x : z);
            return ((h & 1) == 0 ? u : -u) + ((h & 2) == 0 ? v : -v);
        }
    }
}
