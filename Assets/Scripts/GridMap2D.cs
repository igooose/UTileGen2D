using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class NoiseConfig
{
    public int octaves = 4;
    public float frequency = 0.05f;
    public float amplitude = 1.0f;
    public float presistence = 0.5f;
    public float lacunarity = 2.0f;
}

public class GridMap
{
    protected Vector2Int m_size;
    protected Dictionary<Vector2Int, float> m_data;
    public bool isDirty;

    public GridMap(Vector2Int size)
    {
        m_size = size;
        m_data = new();
    }

    public Vector2Int Size => m_size;
    public Dictionary<Vector2Int, float> Data => m_data;

    protected Dictionary<Vector2Int, float> GetNormalizedData()
    {
        float minValue = float.MaxValue;
        float maxValue = float.MinValue;

        foreach (float value in m_data.Values)
        {
            minValue = value < minValue ? value : minValue;
            maxValue = value > maxValue ? value : maxValue;
        }

        float valueRange = maxValue - minValue;
        Dictionary<Vector2Int, float> normalizedData = new();

        foreach (KeyValuePair<Vector2Int, float> tile in m_data)
        {
            float normalizedValue = (tile.Value - minValue) / valueRange;
            normalizedData.Add(tile.Key, normalizedValue);
        }

        return normalizedData;
    }
}

public class NoiseGridMap : GridMap
{
    public NoiseGridMap(Vector2Int size, NoiseConfig config, float offset = 0) : base(size)
    {
        m_size = size;
        m_data = new();

        for (int x = 0; x < size.x; x++)
        {
            for (int y = 0; y < size.y; y++)
            {
                float totalNoiseValue = 0f;
                float maxAmplitude = 0f;
                float freq = config.frequency;
                float amp = config.amplitude;

                for (int i = 0; i < config.octaves; i++)
                {
                    totalNoiseValue += Mathf.PerlinNoise(
                        x * freq + offset,
                        y * freq + offset
                    ) * amp;
                    maxAmplitude += amp;

                    freq *= config.lacunarity;
                    amp *= config.presistence;
                }

                Vector2Int coordinate = new(x, y);
                float value = totalNoiseValue / maxAmplitude;

                m_data.Add(coordinate, value);
            }
        }

        m_data = GetNormalizedData();
    }
}

public class IslandShapeNoiseGridMap : GridMap
{
    public IslandShapeNoiseGridMap(Vector2Int size, NoiseConfig config, float offset = 0) : base(size)
    {
        m_size = size;
        m_data = new();

        for (int x = 0; x < size.x; x++)
        {
            for (int y = 0; y < size.y; y++)
            {
                float totalNoiseValue = 0f;
                float maxAmplitude = 0f;
                float freq = config.frequency;
                float amp = config.amplitude;

                for (int i = 0; i < config.octaves; i++)
                {
                    totalNoiseValue += Mathf.PerlinNoise(
                        x * freq + offset,
                        y * freq + offset
                    ) * amp;
                    maxAmplitude += amp;

                    freq *= config.lacunarity;
                    amp *= config.presistence;
                }

                Vector2Int tileCoord = new(x, y);
                Vector2Int centerCoord = new(m_size.x / 2, m_size.y / 2);

                float tileToCenterDist = Vector2.Distance(tileCoord, centerCoord);
                float centerToCornerDist = Vector2.Distance(centerCoord, new(0, 0));
                float islandFalloffValue = Mathf.Clamp01(1 - tileToCenterDist / centerToCornerDist);

                float value = totalNoiseValue / maxAmplitude * islandFalloffValue;

                m_data.Add(tileCoord, value);
            }
        }

        m_data = GetNormalizedData();
    }
}

public class ChunkMap
{
    private Vector2Int m_size;
    private Dictionary<Vector2Int, GridMap> m_data;     // <every chunk's pivot, grid section>

    public ChunkMap(Vector2Int size, GridMap gridMap)
    {
        m_size = size;
        m_data = new();

        for (int chunkX = 0; chunkX < gridMap.Size.x / m_size.x; chunkX++)
        {
            for (int chunkY = 0; chunkY < gridMap.Size.y / m_size.y; chunkY++)
            {
                Vector2Int chunkPivotPos = new(
                    chunkX * m_size.x + m_size.x / 2,
                    chunkY * m_size.y + m_size.y / 2
                );
                Vector2Int chunkStartPos = new(
                    chunkX * m_size.x,
                    chunkY * m_size.y
                );

                GridMap gridSection = new(size);

                for (int x = 0; x < m_size.x; x++)
                {
                    for (int y = 0; y < m_size.y; y++)
                    {
                        Vector2Int tileCoord = chunkStartPos + new Vector2Int(x, y);
                        if (!gridMap.Data.ContainsKey(tileCoord)) continue;
                        gridSection.Data.Add(tileCoord, gridMap.Data[tileCoord]);
                    }
                }

                m_data.Add(chunkPivotPos, gridSection);
            }
        }
    }

    public Vector2Int Size => m_size;
    public Dictionary<Vector2Int, GridMap> Data => m_data;
}