using UnityEngine;
using UnityEngine.Tilemaps;

public class TerrainManager : MonoBehaviour
{
    [Header("Map")]
    [SerializeField] Vector2Int m_mapSize = new(100, 100);
    [SerializeField] Vector2Int m_chunkSize = new(10, 10);
    [SerializeField] float m_chunkLoadRadius = 30f;
    [SerializeField] Transform m_chunkLoader;

    [Header("Terrain")]
    [SerializeField] NoiseConfig m_noise;
    [SerializeField][Range(0, 1)] float m_waterTreshold = 0.4f;
    [SerializeField][Range(0, 1)] float m_coastTreshold = 0.1f;
    [SerializeField][Range(0, 1)] float m_forestTreshold = 0.1f;
    [SerializeField][Range(0, 1)] float m_landTreeFrequency = 0.01f;
    [SerializeField][Range(0, 1)] float m_forestTreeFrequency = 0.5f;

    [Header("Asset")]
    [SerializeField] Sprite m_waterSprite;
    [SerializeField] Sprite m_coastSprite;
    [SerializeField] Sprite m_grassSprite;
    [SerializeField] Sprite m_coastTreeSprite;
    [SerializeField] Sprite m_grassTreeSprite;

    private ChunkMap m_chunkMap;

    private Tile m_waterTile;
    private Tile m_coastTile;
    private Tile m_grassTile;
    private Tile m_coastTreeTile;
    private Tile m_grassTreeTile;

    private Tilemap m_waterTilemap;
    private Tilemap m_landTilemap;
    private Tilemap m_treeTilemap;

    void Awake()
    {
        if (m_chunkLoader)
        {
            InitMap();
        }
        else
        {
            Debug.LogError("Chunk Loader is NULL");
        }
    }

    void Start()
    {
        if (m_chunkLoader)
        {
            InitTiles();
            InitTilemaps();
        }
    }

    void Update()
    {
        if (!m_chunkLoader) return;

        foreach (var chunk in m_chunkMap.Data)
        {
            Vector2 chunkPos = chunk.Key;
            GridMap gridSection = chunk.Value;

            float playerToChunkDist = Vector2.Distance(m_chunkLoader.position, chunkPos);
            if (playerToChunkDist <= m_chunkLoadRadius)
            {
                LoadChunk(gridSection);
            }
            else
            {
                UnloadChunk(gridSection);
            }
        }
    }

    private void InitMap()
    {
        float randomOffset = Random.Range(-999999.0f, 999999.0f);
        GridMap gridMap = new IslandShapeNoiseGridMap(m_mapSize, m_noise, randomOffset);
        m_chunkMap = new(m_chunkSize, gridMap);
    }

    private void InitTiles()
    {
        m_waterTile = CreateTile(m_waterSprite, "Water_Tile");
        m_coastTile = CreateTile(m_coastSprite, "Coast_Tile");
        m_grassTile = CreateTile(m_grassSprite, "Grass_Tile");
        m_coastTreeTile = CreateTile(m_coastTreeSprite, "CoastTree_Tile");
        m_grassTreeTile = CreateTile(m_grassTreeSprite, "GrassTree_Tile");
    }

    private void InitTilemaps()
    {
        m_waterTilemap = CreateTilemap(true, "Water_Tilemap");
        m_landTilemap = CreateTilemap(false, "Land_Tilemap");
        m_treeTilemap = CreateTilemap(true, "Tree_Tilemap");
    }

    private Tile CreateTile(Sprite tileSprite, string name = "tile")
    {
        Tile tile = ScriptableObject.CreateInstance<Tile>();
        tile.name = name;
        tile.sprite = tileSprite;

        return tile;
    }

    private Tilemap CreateTilemap(bool addCollider, string name = "Tilemap")
    {
        GameObject tilemapObj = new(name);
        Tilemap tilemap = tilemapObj.AddComponent<Tilemap>();
        tilemapObj.AddComponent<TilemapRenderer>();
        tilemapObj.transform.parent = transform;

        if (addCollider)
        {
            tilemapObj.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            tilemapObj.AddComponent<TilemapCollider2D>().compositeOperation = Collider2D.CompositeOperation.Merge;
            tilemapObj.AddComponent<CompositeCollider2D>().geometryType = CompositeCollider2D.GeometryType.Polygons;
            tilemapObj.GetComponent<CompositeCollider2D>().useDelaunayMesh = true;
        }

        return tilemap;
    }

    private void LoadChunk(GridMap gridSection)
    {
        if (gridSection.isDirty) return;

        foreach (var tile in gridSection.Data)
        {
            Vector3Int pos = (Vector3Int)tile.Key;
            float value = tile.Value;

            float waterValue = m_waterTreshold;
            float coastValue = waterValue + (1 - waterValue) * m_coastTreshold;

            if (value <= waterValue)
            {
                m_waterTilemap.SetTile(pos, m_waterTile);
            }
            else if (value > waterValue && value <= coastValue)
            {
                m_landTilemap.SetTile(pos, m_coastTile);
            }
            else
            {
                m_landTilemap.SetTile(pos, m_grassTile);
            }

            float landValue = 1 - coastValue;
            float forestValue = coastValue + (landValue - landValue * m_forestTreshold);

            if (value > waterValue && value <= coastValue && Random.value <= m_landTreeFrequency)
            {
                m_treeTilemap.SetTile(pos, m_coastTreeTile);
            }
            else if (value > coastValue && value <= forestValue && Random.value <= m_landTreeFrequency)
            {
                m_treeTilemap.SetTile(pos, m_grassTreeTile);
            }
            else if (value > forestValue && Random.value <= m_forestTreeFrequency)
            {
                m_treeTilemap.SetTile(pos, m_grassTreeTile);
            }
        }

        gridSection.isDirty = true;
    }

    private void UnloadChunk(GridMap gridSection)
    {
        if (!gridSection.isDirty) return;

        foreach (var tile in gridSection.Data)
        {
            Vector3Int pos = (Vector3Int)tile.Key;

            m_waterTilemap.SetTile(pos, null);
            m_landTilemap.SetTile(pos, null);
            m_treeTilemap.SetTile(pos, null);
        }

        gridSection.isDirty = false;
    }

#if UNITY_EDITOR
    public void GenerateEntireMap()
    {
        Clear();

        InitMap();
        InitTiles();
        InitTilemaps();

        foreach (var chunk in m_chunkMap.Data)
        {
            GridMap gridSection = chunk.Value;
            LoadChunk(gridSection);
        }
    }

    public void Clear()
    {
        if (m_waterTilemap)
        {
            DestroyImmediate(m_waterTilemap.gameObject);
            DestroyImmediate(m_landTilemap.gameObject);
            DestroyImmediate(m_treeTilemap.gameObject);
        }

        m_chunkMap = null;

        m_waterTile = null;
        m_coastTile = null;
        m_grassTile = null;
        m_coastTreeTile = null;
        m_grassTreeTile = null;

        m_waterTilemap = null;
        m_landTilemap = null;
        m_treeTilemap = null;
    }
#endif
}