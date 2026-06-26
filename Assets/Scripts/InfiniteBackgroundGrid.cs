using UnityEngine;

public class InfiniteBackgroundGrid : MonoBehaviour
{
    [Header("Головні налаштування")]
    public GameObject tilePrefab; // префаб "Space"
    public Transform player;      // Шатл

    [Header("Налаштування Ширини (X)")]
    [Tooltip("Якщо 0 - скрипт візьме ширину спрайту")]
    public float customWidth = 0f;
    [Tooltip("Накладка по ширині в реал-таймі")]
    public float overlapX = 0f;

    [Header("Налаштування Висоти (Y)")]
    [Tooltip("Якщо 0 - скрипт візьме висоту спрайту")]
    public float customHeight = 0f;
    [Tooltip("Накладка по висоті в реал-таймі")]
    public float overlapY = 0f;

    //авто розмір
    private float m_defaultWidth;
    private float m_defaultHeight;

    //де яка плитка в сітці 3х3
    private class TileData
    {
        public Transform tileTransform;
        public int xIndex; // -1, 0, 1
        public int yIndex; // -1, 0, 1
    }

    private TileData[] m_spawnedTiles = new TileData[9];

    void Start()
    {
        if (player == null || tilePrefab == null) return;

        SpriteRenderer sr = tilePrefab.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            m_defaultWidth = sr.bounds.size.x;
            m_defaultHeight = sr.bounds.size.y;
        }
        else
        {
            m_defaultWidth = 192f;  //якщо щось піде не так
            m_defaultHeight = 108f;
        }

        //9 плиток і записуємо їхні координати в сітці
        //від -1 до 1
        int index = 0;
        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                GameObject tileGo = Instantiate(tilePrefab, Vector3.zero, Quaternion.identity, transform);

                m_spawnedTiles[index] = new TileData
                {
                    tileTransform = tileGo.transform,
                    xIndex = x,
                    yIndex = y
                };
                index++;
            }
        }
    }

    void LateUpdate()
    {
        if (player == null) return;

        //рахуємо фінальний розмір 
        float currentWidth = customWidth > 0.1f ? customWidth : m_defaultWidth;
        float currentHeight = customHeight > 0.1f ? customHeight : m_defaultHeight;

        //крок сітки = розмір мінус накладка
        float gridStepX = currentWidth - overlapX;
        float gridStepY = currentHeight - overlapY;

        //в якій саме клітинці сітки зараз перебуває гравець
        int playerCellX = Mathf.RoundToInt(player.position.x / gridStepX);
        int playerCellY = Mathf.RoundToInt(player.position.y / gridStepY);

        //всі 9 плиток навколо гравця з урахуванням накладок
        foreach (TileData tile in m_spawnedTiles)
        {
            //глобальний номер клітинки для конкретної плитки
            int targetCellX = playerCellX + tile.xIndex;
            int targetCellY = playerCellY + tile.yIndex;

            //переводимо номер клітинки в позицію у грі
            float finalX = targetCellX * gridStepX;
            float finalY = targetCellY * gridStepY;

            tile.tileTransform.position = new Vector3(finalX, finalY, tile.tileTransform.position.z);
        }
    }
}