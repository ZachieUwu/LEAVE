using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerDeath : MonoBehaviour
{
    [SerializeField] private GameObject deathScreen;
    [SerializeField] private MonsterMove monster;
    public PlayerMovement playerMovementScript;

    private bool isDead;

    private CinemachineImpulseSource impulseSource;

    private void Start()
    {
        playerMovementScript = FindAnyObjectByType<PlayerMovement>();
        impulseSource = GetComponent<CinemachineImpulseSource>();
        monster = GetComponent<MonsterMove>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isDead || !other.CompareTag("Player"))
            return;

        isDead = true;

        Debug.Log("Player has died!");

        if (playerMovementScript != null)
            playerMovementScript.enabled = false;
        
        StartCoroutine(DeathScene());
    }

    IEnumerator DeathScene()
    {
        SoundEffectManager.PlaySound("Death");
        deathScreen.SetActive(true);
        SoundMute();

        yield return new WaitForSeconds(3f);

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
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}