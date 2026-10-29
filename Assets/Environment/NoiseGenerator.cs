using UnityEngine;

public class NoiseGenerator : MonoBehaviour
{
    public NoiseSettings settings;

    public static Texture3D GenerateTexture(NoiseSettings settings)
    {
        if (settings == null)
            throw new System.ArgumentNullException(nameof(settings));

        int size = Mathf.Clamp(settings.resolution, 8, 128);
        int baseCells = Mathf.Clamp(settings.cellsPerAxis, 1, size / 2);
        int octaves = Mathf.Clamp(settings.octaves, 1, 4);
        float persistence = Mathf.Clamp01(settings.persistence);
        var pixels = new Color32[size * size * size];

        for (int z = 0; z < size; z++)
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            Vector3 uv = new Vector3(x, y, z) / size;
            float value = 0f;
            float weight = 1f;
            float totalWeight = 0f;

            for (int octave = 0; octave < octaves; octave++)
            {
                int cells = baseCells << octave;
                value += Worley(uv, cells, settings.seed + octave * 1013) * weight;
                totalWeight += weight;
                weight *= persistence;
            }

            value /= totalWeight;
            if (settings.invert)
                value = 1f - value;

            byte intensity = (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * 255f);
            pixels[x + size * (y + size * z)] = new Color32(intensity, intensity, intensity, 255);
        }

        var texture = new Texture3D(size, size, size, TextureFormat.RGBA32, false)
        {
            name = "FogNoise",
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Trilinear,
            anisoLevel = 0
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    static float Worley(Vector3 uv, int cells, int seed)
    {
        Vector3 position = uv * cells;
        int cx = Mathf.FloorToInt(position.x);
        int cy = Mathf.FloorToInt(position.y);
        int cz = Mathf.FloorToInt(position.z);
        float minDistanceSquared = float.MaxValue;

        for (int dz = -1; dz <= 1; dz++)
        for (int dy = -1; dy <= 1; dy++)
        for (int dx = -1; dx <= 1; dx++)
        {
            int px = cx + dx;
            int py = cy + dy;
            int pz = cz + dz;
            int wx = Mod(px, cells);
            int wy = Mod(py, cells);
            int wz = Mod(pz, cells);
            Vector3 point = new Vector3(
                px + Hash01(wx, wy, wz, seed, 0),
                py + Hash01(wx, wy, wz, seed, 1),
                pz + Hash01(wx, wy, wz, seed, 2));
            minDistanceSquared = Mathf.Min(minDistanceSquared, (position - point).sqrMagnitude);
        }

        return Mathf.Clamp01(Mathf.Sqrt(minDistanceSquared) / 1.7320508f);
    }

    static int Mod(int value, int modulus) => (value % modulus + modulus) % modulus;

    static float Hash01(int x, int y, int z, int seed, int axis)
    {
        unchecked
        {
            uint hash = (uint)seed;
            hash ^= (uint)x * 0x9E3779B9u;
            hash ^= (uint)y * 0x85EBCA6Bu;
            hash ^= (uint)z * 0xC2B2AE35u;
            hash ^= (uint)axis * 0x27D4EB2Fu;
            hash ^= hash >> 16;
            hash *= 0x7FEB352Du;
            hash ^= hash >> 15;
            hash *= 0x846CA68Bu;
            hash ^= hash >> 16;
            return (hash & 0x00FFFFFFu) / 16777216f;
        }
    }
}
