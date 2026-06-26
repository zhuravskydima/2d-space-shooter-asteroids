using UnityEngine;

public class AsteroidSpawner : MonoBehaviour
{
    [Header("Prefabs & Targets")]
    //МАСИВ
    //для великих
    public GameObject[] bigAsteroidPrefabs;
    public Transform player;


    [Header("Spawn Settings")]
    public float spawnInterval = 2f;
    public float bufferDistance = 3f;

    [Header("Speed Settings")]
    public float minSpeed = 2f;
    public float maxSpeed = 7f;

    void Start()
    {
        InvokeRepeating("Spawn", 1f, spawnInterval);
    }

    void Spawn()
    {
        //чи гравець
        //чи завантажили один префаб
        if (player == null || bigAsteroidPrefabs == null || bigAsteroidPrefabs.Length == 0) return;

        Camera mainCam = Camera.main;
        if (mainCam == null) return;

        float camHeight = mainCam.orthographicSize;
        float camWidth = camHeight * mainCam.aspect;
        float screenDiagonal = Mathf.Sqrt(camWidth * camWidth + camHeight * camHeight);
        float finalSpawnRadius = screenDiagonal + bufferDistance;

        Vector2 randomCircleDir = Random.insideUnitCircle.normalized;
        Vector2 spawnPos = (Vector2)mainCam.transform.position + randomCircleDir * finalSpawnRadius;

        //випадковий
        //ВЕЛИКИЙ
        int randomIndex = Random.Range(0, bigAsteroidPrefabs.Length);
        GameObject selectedBigPrefab = bigAsteroidPrefabs[randomIndex];

        //Спавн
        GameObject asteroid = Instantiate(selectedBigPrefab, spawnPos, Quaternion.identity);

        Rigidbody2D rb = asteroid.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            Vector2 directionToPlayer = ((Vector2)player.position - spawnPos).normalized;
            Vector2 spread = new Vector2(Random.Range(-0.15f, 0.15f), Random.Range(-0.15f, 0.15f));
            float randomSpeed = Random.Range(minSpeed, maxSpeed);

            rb.linearVelocity = (directionToPlayer + spread).normalized * randomSpeed;
        }
    }
}