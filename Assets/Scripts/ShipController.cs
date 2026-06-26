using UnityEngine;
using UnityEngine.InputSystem;
using System;

public class ShipController : MonoBehaviour
{
    private Rigidbody2D m_rigidbody;

    [Header("Space Newtonian Physics")]
    [SerializeField] private float m_thrustForce = 88f; // тяга
    [SerializeField] private float m_rotationTorque = 250f; // маневр. двигуни

    [Header("Flight Assist (RCS/SAS)")]
    [SerializeField] private bool m_autoStabilizeRotation = false;
    [SerializeField] private float m_stabilizationSpeed = 10f;
    [SerializeField] private float m_brakeSpeed = 35f; // швидкість повної зупинки ходу

    [Header("Dash Settings (Shift)")]
    [SerializeField] private float m_dashForce = 50f;      // імпульс
    [SerializeField] private float m_dashCooldown = 1f;    // кд ривка
    private float m_nextDashTime = 0f;

    [Header("Visual Effects")]
    [SerializeField] private GameObject m_mainThrusterFire;   // гол двиг (задні)
    [SerializeField] private GameObject m_leftThrusterFire;
    [SerializeField] private GameObject m_rightThrusterFire;
    [SerializeField] private GameObject m_explosionPrefab;    // Вибух при геймовері


    [Header("Health & Damage")]
    [SerializeField] private float m_maxHealth = 100f;
    [SerializeField] private float m_minImpactForce = 40f;    // для дрібного урону
    [SerializeField] private float m_fatalImpactForce = 120f; // для миттєвої смерті
    private float m_currentHealth;

    [Header("Shooting Settings")]
    [SerializeField] private GameObject m_bulletPrefab;       // префаб кулі
    [SerializeField] private Transform[] m_bulletSpawnPoints;
    [SerializeField] private float m_bulletSpeed = 250f;       // польот кулі
    [SerializeField] private float m_bulletLifeTime = 4f;     // 4 сек і зникне

    [Header("Visual Damage Phases")]
    [SerializeField] private SpriteRenderer m_spriteRenderer;
    [Tooltip("0 = Цілий, 1 = Побитий (перший удар), 2 = Дим/Критичний (другий удар)")]
    [SerializeField] private Sprite[] m_damageSprites;

    [Header("Repair System")]
    [SerializeField] private float m_repairSpeed = 25f;       // скільки HP відновлюється за секунду
    [SerializeField] private float m_criticalCountdown = 4f;  // скільки секунд є на відновлення при 0 HP
    private float m_criticalTimer;
    private bool m_isRepairing = false;
    private bool m_isCritical = false;

    [Header("Dash Visual & Audio Tweaks")]
    [Tooltip("Ривок")]
    [SerializeField] private GameObject m_dashVisualEffect;
    [Tooltip("AudioSource суто для Дешу")]
    [SerializeField] private AudioSource m_dashSource;
    [Range(0f, 1f)]
    [Tooltip("Гучність від 0% до 100%")]
    [SerializeField] private float m_dashMaxVolume = 1f;
    [SerializeField] private float m_dashVisualDuration = 0.25f; 
    private float m_dashVisualTimer = 0f;

    [Header("Loop Volumes Control (%)")]
    [Range(0f, 1f)][SerializeField] private float m_mainThrusterMaxVolume = 0.8f;
    [Range(0f, 1f)][SerializeField] private float m_rcsMaxVolume = 0.5f;
    [Range(0f, 1f)][SerializeField] private float m_brakeMaxVolume = 0.6f;
    [Range(0f, 1f)][SerializeField] private float m_repairMaxVolume = 0.7f;

    [Header("Audio Sources")]
    [Tooltip("Для одиночних ефектів (лазер, ривок)")]
    [SerializeField] private AudioSource m_sfxSource;
    [Tooltip("Для гулу головного двигуна (W)")]
    [SerializeField] private AudioSource m_mainThrusterSource;
    [Tooltip("Для маневрових двигунів / повітря (A/D)")]
    [SerializeField] private AudioSource m_rcsSource;
    [Tooltip("Для звуку гальмування (Пробіл)")]
    [SerializeField] private AudioSource m_brakeSource;
    [Tooltip("Для звуку ремонту")]
    [SerializeField] private AudioSource m_repairSource;

    [Header("Audio Clips")]
    [SerializeField] private AudioClip m_laserClip;
    [SerializeField] private AudioClip m_dashClip;
    [SerializeField] private AudioClip m_mainThrusterClip;
    [SerializeField] private AudioClip m_rcsClip;
    [SerializeField] private AudioClip m_brakeClip;
    [SerializeField] private AudioClip m_repairClip;

    [Tooltip("Звук вибуху Ship")]
    [SerializeField] private AudioClip m_shipExplosionClip;
    [Range(0f, 1f)][SerializeField] private float m_shipExplosionVolume = 1f;

    [Header("Dynamic Impact Audio Lists")]
    [Tooltip("Звуки удару (малі уламки)")]
    [SerializeField] private AudioClip[] m_smallImpactClips;
    [Tooltip("Звуки удару (великі астероїди)")]
    [SerializeField] private AudioClip[] m_largeImpactClips;
    [Tooltip("Поріг сили удару, після якого грає великий звук замість малого")]
    [SerializeField] private float m_largeImpactSoundThreshold = 70f;

    [Header("Audio Fade Settings")]
    [Tooltip("Швидкість зміни гучності")]
    [SerializeField] private float m_audioFadeSpeed = 5f;

    //щоб шкала HP на екрані оновлювалася
    public static event Action<float, float> OnHealthChanged; // поточне, макс
    public static event Action<float> OnCriticalTimerChanged; // час до вибуху

    private Vector2 m_moveInput;
    private bool m_isBraking = false;

    void Awake()
    {
        m_rigidbody = GetComponent<Rigidbody2D>();
        m_rigidbody.gravityScale = 0f;
        m_rigidbody.linearDamping = 0f;
        m_rigidbody.angularDamping = 0f;

        m_currentHealth = m_maxHealth;
    }

    void Start()
    {
        //щоб інтерфейс відобразив повний запас здоров'я
        OnHealthChanged?.Invoke(m_currentHealth, m_maxHealth);
    }

    void Update()
    {
        HandleRepairLogic();
        HandleAudioLoops(); //керування всіма циклічними звуками корабля

        if (m_dashVisualTimer > 0f)
        {
            m_dashVisualTimer -= Time.deltaTime;
            if (m_dashVisualTimer <= 0f && m_dashVisualEffect != null)
            {
                m_dashVisualEffect.SetActive(false);
            }
        }
    }

    void OnMove(InputValue value)
    {
        m_moveInput = value.Get<Vector2>();
    }

    void OnBrake(InputValue value)
    {
        m_isBraking = value.isPressed;
    }

    void OnDash()
    {
        if (m_isRepairing || m_isCritical) return;

        if (Time.time >= m_nextDashTime)
        {
            m_rigidbody.AddForce(transform.up * m_dashForce, ForceMode2D.Impulse);
            m_nextDashTime = Time.time + m_dashCooldown;

            //ДЕШ
            if (m_dashVisualEffect != null)
            {
                m_dashVisualEffect.SetActive(true);
                m_dashVisualTimer = m_dashVisualDuration;
            }

            //ЗВУК РИВКА
            if (m_dashSource != null && m_dashClip != null)
            {
                m_dashSource.clip = m_dashClip;
                m_dashSource.volume = m_dashMaxVolume; // відсоток гучності
                m_dashSource.time = 1.0f;              // на 1-у секунду
                m_dashSource.Play();
            }

            Debug.Log("РИВОК!");
        }
    }

    void OnAttack()
    {
        if (m_isRepairing || m_isCritical) return;

        if (m_bulletPrefab == null || m_bulletSpawnPoints == null || m_bulletSpawnPoints.Length == 0) return;

        //ЗВУК ПОСТРІЛУ
        if (m_sfxSource != null && m_laserClip != null)
        {
            m_sfxSource.PlayOneShot(m_laserClip);
        }

        foreach (Transform spawnPoint in m_bulletSpawnPoints)
        {
            if (spawnPoint == null) continue;

            GameObject bullet = Instantiate(m_bulletPrefab, spawnPoint.position, spawnPoint.rotation);
            Rigidbody2D bulletRb = bullet.GetComponent<Rigidbody2D>();
            if (bulletRb != null)
            {
                bulletRb.linearVelocity = spawnPoint.up * m_bulletSpeed;
            }
            Destroy(bullet, m_bulletLifeTime);
        }
    }

    //кнопка ремонту 
    void OnRepair(InputValue value)
    {
        m_isRepairing = value.isPressed;
    }

    void FixedUpdate()
    {
        //ми не рухаємося - двигуни заблоковані, корабель дрейфує за інерцією
        if (m_isRepairing || m_isCritical)
        {
            UpdateThrusterVisuals(Vector2.zero, false);
            return;
        }

        HandleRotationPhysics();
        HandleThrustPhysics();
        HandleBrakingPhysics();
        UpdateThrusterVisuals(m_moveInput, m_isBraking);
    }


    private void HandleAudioLoops()
    {
        bool shouldPlayThrust = m_moveInput.y > 0 && !m_isBraking && !m_isRepairing && !m_isCritical;
        bool shouldPlayRotation = Mathf.Abs(m_moveInput.x) > 0.01f && !m_isRepairing && !m_isCritical;
        bool shouldPlayBrake = m_isBraking && !m_isRepairing && !m_isCritical;
        bool shouldPlayRepair = m_isRepairing && (m_currentHealth < m_maxHealth || m_isCritical);

        UpdateSingleLoopSound(m_mainThrusterSource, m_mainThrusterClip, shouldPlayThrust, m_mainThrusterMaxVolume);
        UpdateSingleLoopSound(m_rcsSource, m_rcsClip, shouldPlayRotation, m_rcsMaxVolume);
        UpdateSingleLoopSound(m_brakeSource, m_brakeClip, shouldPlayBrake, m_brakeMaxVolume);
        UpdateSingleLoopSound(m_repairSource, m_repairClip, shouldPlayRepair, m_repairMaxVolume);
    }

    private void UpdateSingleLoopSound(AudioSource source, AudioClip clip, bool isActive, float maxVolume)
    {
        if (source == null || clip == null) return;

        if (source.clip != clip)
        {
            source.clip = clip;
            source.loop = true;
        }

        float targetVolume = isActive ? maxVolume : 0f;

        if (isActive && !source.isPlaying)
        {
            source.volume = 0f;
            source.Play();
        }

        source.volume = Mathf.MoveTowards(source.volume, targetVolume, m_audioFadeSpeed * Time.deltaTime);

        if (!isActive && source.volume <= 0.001f && source.isPlaying)
        {
            source.Stop();
        }
    }


    private void HandleRepairLogic()
    {
        if (m_isCritical)
        {
            if (m_isRepairing)
            {
                //у критичному стані
                m_currentHealth += m_repairSpeed * Time.deltaTime;
                OnHealthChanged?.Invoke(m_currentHealth, m_maxHealth);

                if (m_currentHealth > 0f)
                {
                    m_isCritical = false;
                    Debug.Log("Корабель врятовано!");
                    UpdateDamageSprite();
                }
            }
            else
            {
                //відлік часу до вибуху
                m_criticalTimer -= Time.deltaTime;
                OnCriticalTimerChanged?.Invoke(m_criticalTimer);

                if (m_criticalTimer <= 0f)
                {
                    ExplodeAndDie();
                }
            }
        }
        else
        {
            //ремонт
            if (m_isRepairing && m_currentHealth < m_maxHealth)
            {
                m_currentHealth = Mathf.MoveTowards(m_currentHealth, m_maxHealth, m_repairSpeed * Time.deltaTime);
                OnHealthChanged?.Invoke(m_currentHealth, m_maxHealth);
                UpdateDamageSprite();
            }
        }
    }

    private void HandleRotationPhysics()
    {
        if (Mathf.Abs(m_moveInput.x) > 0.01f)
        {
            float torque = -m_moveInput.x * m_rotationTorque;
            m_rigidbody.AddTorque(torque, ForceMode2D.Force);
        }

        else if (m_autoStabilizeRotation)
        {
            m_rigidbody.angularVelocity = Mathf.MoveTowards(m_rigidbody.angularVelocity, 0f, m_stabilizationSpeed * Time.fixedDeltaTime);
        }
    }

    private void HandleThrustPhysics()
    {
        if (m_isBraking) return;

        if (m_moveInput.y > 0)
        {
            m_rigidbody.AddForce(transform.up * m_thrustForce, ForceMode2D.Force);
        }
    }

    private void HandleBrakingPhysics()
    {
        if (m_isBraking)
        {
            m_rigidbody.linearVelocity = Vector2.MoveTowards(m_rigidbody.linearVelocity, Vector2.zero, m_brakeSpeed * Time.fixedDeltaTime);
        }
    }

    private void UpdateThrusterVisuals(Vector2 moveInput, bool isBraking)
    {
        if (m_mainThrusterFire != null) m_mainThrusterFire.SetActive(moveInput.y > 0 && !isBraking);
        if (m_leftThrusterFire != null) m_leftThrusterFire.SetActive(moveInput.x > 0);
        if (m_rightThrusterFire != null) m_rightThrusterFire.SetActive(moveInput.x < 0);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Asteroid"))
        {
            float impactForce = collision.relativeVelocity.magnitude;
            Debug.Log($"Зіткнення! Сила: {impactForce}");

            //звук залежно від сили зіткнення
            if (impactForce > 8f && m_sfxSource != null)
            {
                if (impactForce >= m_largeImpactSoundThreshold)
                {
                    PlayRandomImpactSound(m_largeImpactClips);
                }
                else
                {
                    PlayRandomImpactSound(m_smallImpactClips);
                }
            }

            //ЛОГІКА ПОШКОДЖЕНЬ ТА МИТТЄВОЇ СМЕРТІ
            if (impactForce >= m_fatalImpactForce)
            {
                Debug.LogWarning($"ФАТАЛЬНИЙ УДАР! Швидкість {impactForce}. Миттєвий вибух корабля!");
                ExplodeAndDie(); //без переходу в ремонт
            }
            else if (impactForce >= m_minImpactForce)
            {
                float damageCalculated = 15f + (impactForce - m_minImpactForce) * 1.5f;
                TakeDamage(damageCalculated);
            }
        }
    }

    private void PlayRandomImpactSound(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0) return;
        int randomIndex = UnityEngine.Random.Range(0, clips.Length);
        if (clips[randomIndex] != null)
        {
            m_sfxSource.PlayOneShot(clips[randomIndex]);
        }
    }

    private void TakeDamage(float amount)
    {
        if (m_isCritical) return; //на межі смерті, УРОН тимчасово не завдається!!!

        m_currentHealth -= amount;
        m_currentHealth = Mathf.Clamp(m_currentHealth, 0f, m_maxHealth);
        OnHealthChanged?.Invoke(m_currentHealth, m_maxHealth);

        UpdateDamageSprite();

        if (m_currentHealth <= 0f)
        {
            m_isCritical = true;
            m_criticalTimer = m_criticalCountdown;
            Debug.LogWarning("УВАГА! КРИТИЧНИЙ ЗБІЙ СИСТЕМ! НАТИСНІТЬ КНОПКУ РЕМОНТУ!");
        }
    }

    private void UpdateDamageSprite()
    {
        if (m_spriteRenderer == null || m_damageSprites == null || m_damageSprites.Length < 3) return;

        float healthPercent = m_currentHealth / m_maxHealth;

        if (healthPercent > 0.66f)
        {
            m_spriteRenderer.sprite = m_damageSprites[0]; // Цілий
        }
        else if (healthPercent > 0.33f)
        {
            m_spriteRenderer.sprite = m_damageSprites[1]; // Перший удар (Зім'ятий)
        }
        else
        {
            m_spriteRenderer.sprite = m_damageSprites[2]; // Другий удар (сильно побитий)
        }
    }

    private void ExplodeAndDie()
    {
        if (m_explosionPrefab != null)
        {
            Instantiate(m_explosionPrefab, transform.position, Quaternion.identity);
        }

        //не обірвався при видаленні корабля
        if (m_shipExplosionClip != null)
        {
            GameObject audioObj = new GameObject("2D_ShipExplosionAudio");
            AudioSource audioSource = audioObj.AddComponent<AudioSource>();

            audioSource.clip = m_shipExplosionClip;
            audioSource.volume = m_shipExplosionVolume;
            audioSource.spatialBlend = 0f;

            audioSource.Play();
            Destroy(audioObj, m_shipExplosionClip.length);
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.TriggerGameOver();
        }

        Destroy(gameObject);
    }
}