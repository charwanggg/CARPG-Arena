using UnityEngine;

[CreateAssetMenu(fileName = "FogNoiseSettings", menuName = "Environment/Fog Noise Settings")]
public class NoiseSettings : ScriptableObject
{
    [Range(8, 128)] public int resolution = 64;
    public int seed = 12345;
    [Range(1, 32)] public int cellsPerAxis = 6;
    [Range(1, 4)] public int octaves = 3;
    [Range(0f, 1f)] public float persistence = 0.5f;
    public bool invert = true;
}
