using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerDeath : MonoBehaviour
{
    [SerializeField] private MonsterMove monster;
    [SerializeField] private float restartDelay = 3f;

    [Header("Jumpscare")]
    [SerializeField] private GameObject jumpscareImage;
    [SerializeField] private Unity.Cinemachine.CinemachineImpulseSource impulseSource;
    [SerializeField] private float jumpscareDuration = 1.2f;
    [SerializeField] private float imageShakeStrength = 30f;
    [SerializeField] private float imageScalePulse = 0.05f;


    public PlayerMovement playerMovementScript;

    private bool isDead;

    private void Start()
    {
        if (playerMovementScript == null)
            playerMovementScript = FindAnyObjectByType<PlayerMovement>();

        if (monster == null)
            monster = GetComponentInParent<MonsterMove>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isDead || !other.CompareTag("Player"))
            return;

        isDead = true;

        Debug.Log("Player has died!");

        // Freeze the player (also unlocks the cursor) and the monster
        if (playerMovementScript != null)
            playerMovementScript.SetControlEnabled(false);

        if (monster != null)
            monster.StopMonster();

        StartCoroutine(DeathScene());
    }

    IEnumerator DeathScene()
    {
        SoundEffectManager.PlaySound("Jumpscare");
        SoundMute();

        // Instantly snap the player's body to face the monster
        if (playerMovementScript != null)
        {
            Vector3 dir = transform.position - playerMovementScript.transform.position;
            dir.y = 0f;

            if (dir.sqrMagnitude > 0.01f)
                playerMovementScript.transform.rotation = Quaternion.LookRotation(dir);
        }

        if (impulseSource != null)
            impulseSource.GenerateImpulseWithForce(1f);

        if (jumpscareImage != null)
            jumpscareImage.SetActive(true);

        yield return StartCoroutine(ShakeImage(restartDelay));

        RestartGame();
    }

    private void SoundMute()
    {
        Ambience ambience = FindAnyObjectByType<Ambience>();
        if (ambience != null)
        {
            ambience.StopMusic();
        }

        Chase chase = FindAnyObjectByType<Chase>();
        if (chase != null)
        {
            chase.StopMusic();
        }
    }

    public void RestartGame()
    {
#if !UNITY_WEBGL || UNITY_EDITOR

        UIManager.SkipMenuOnLoad = true;
#endif
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    IEnumerator ShakeImage(float duration)
    {
        if (jumpscareImage == null)
        {
            yield return new WaitForSeconds(duration);
            yield break;
        }

        RectTransform rect = jumpscareImage.GetComponent<RectTransform>();
        Vector2 startPosition = rect.anchoredPosition;
        Vector3 startScale = rect.localScale;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            Vector2 offset = Random.insideUnitCircle * imageShakeStrength;
            rect.anchoredPosition = startPosition + offset;
            rect.localScale = startScale * (1f + Random.Range(0f, imageScalePulse));

            yield return null;
        }

        rect.anchoredPosition = startPosition;
        rect.localScale = startScale;
    }
}