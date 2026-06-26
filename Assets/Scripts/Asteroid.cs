using UnityEngine;

public class Asteroid : MonoBehaviour
{
    public bool isBig = true;

    [Header("Small Asteroid Variants")]
    // МАСИВ
    public GameObject[] smallAsteroidPrefabs;
    public int smallCount = 3;

    [Header("Settings for small parts")]
    public float spawnRadius = 5f;
    public float scatterSpeed = 15f;

    [Header("Lifetime Settings")]
    public float offScreenLifetime = 10f;

    [Header("Visual Effects")]
    public GameObject explosionPrefab;

    [Header("Audio Settings")]
    public AudioClip bigExplosionClip;
    [Range(0f, 1f)] public float bigExplosionVolume = 1f;
    public AudioClip smallExplosionClip;
    [Range(0f, 1f)] public float smallExplosionVolume = 0.7f;

    [Header("Asteroid Collision Settings")]
    [Tooltip("Мінімальна сила удару між двома астероїдами для їх знищення")]
    public float crashSpeedThreshold = 4f;

    private Rigidbody2D rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (rb.linearVelocity.magnitude < 0.1f)
        {
            Vector2 randomDir = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)).normalized;
            rb.linearVelocity = randomDir * Random.Range(1f, 3f);
        }

        rb.angularVelocity = Random.Range(-50f, 50f);

        Invoke("SelfDestroy", offScreenLifetime);
    }

    //астероїд на екрані
    void OnBecameVisible()
    {
        //скасовуємо знищення, поки він на екрані - живе
        CancelInvoke("SelfDestroy");
    }

    //астероїд зник з екрана
    void OnBecameInvisible()
    {
        //за 10 секунд поза екраном — видаляємо
        Invoke("SelfDestroy", offScreenLifetime);
    }

    private void SelfDestroy()
    {
        Destroy(gameObject);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        //зіткнулися два астероїди на швидкості - розбиваються
        if (collision.gameObject.CompareTag("Asteroid"))
        {
            float impactForce = collision.relativeVelocity.magnitude;
            if (impactForce >= crashSpeedThreshold)
            {
                ExplodeAsteroid(false); // false = гравець не отримує очки
            }
        }
        else
        {
            CheckHit(collision.gameObject);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        CheckHit(other.gameObject);
    }

    private void CheckHit(GameObject hitObject)
    {
        if (hitObject.CompareTag("Bullet"))
        {
            Destroy(hitObject);    //знищуємо кулю
            ExplodeAsteroid(true); //новий метод (true = дати очки гравцю)
        }
    }

    private void ExplodeAsteroid(bool killedByPlayer)
    {
        //очки ТІЛЬКИ якщо вбив гравець
        if (killedByPlayer && GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(isBig ? 10 : 5);
        }

        //звук вибуху (великий / малий)
        AudioClip clipToPlay = isBig ? bigExplosionClip : smallExplosionClip;
        float volumeToPlay = isBig ? bigExplosionVolume : smallExplosionVolume;

        if (clipToPlay != null)
        {
            //тимчасовий невидимий об'єкт для звуку
            GameObject audioObj = new GameObject("2D_ExplosionAudio");
            AudioSource audioSource = audioObj.AddComponent<AudioSource>();

            audioSource.clip = clipToPlay;
            audioSource.volume = volumeToPlay;

            //з обох боків
            audioSource.spatialBlend = 0f;

            audioSource.Play();

            //знищуємо тимчасовий об'єкт рівно тоді, коли закінчиться сам звук
            Destroy(audioObj, clipToPlay.length);
        }

        //це великий астероїд - розбиваємо на дрібні частини
        if (isBig && smallAsteroidPrefabs != null && smallAsteroidPrefabs.Length > 0)
        {
            Vector2 parentVelocity = rb.linearVelocity;

            for (int i = 0; i < smallCount; i++)
            {
                float angle = i * (360f / smallCount);
                float angleRad = angle * Mathf.Deg2Rad;

                Vector2 offset = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad)) * spawnRadius;
                Vector2 spawnPosition = (Vector2)transform.position + offset;

                int randomIndex = Random.Range(0, smallAsteroidPrefabs.Length);
                GameObject randomPrefab = smallAsteroidPrefabs[randomIndex];

                GameObject small = Instantiate(randomPrefab, spawnPosition, Quaternion.identity);

                Rigidbody2D smallRb = small.GetComponent<Rigidbody2D>();
                if (smallRb != null)
                {
                    Vector2 scatterDirection = offset.normalized;
                    smallRb.linearVelocity = parentVelocity + (scatterDirection * Random.Range(scatterSpeed * 0.5f, scatterSpeed * 1.5f));
                    smallRb.angularVelocity = Random.Range(-150f, 150f);
                }
            }
        }

        //eфект вибуху
        if (explosionPrefab != null)
        {
            Instantiate(explosionPrefab, transform.position, Quaternion.identity);
        }

        //Знищуємо сам астероїд
        Destroy(gameObject);
    }
}