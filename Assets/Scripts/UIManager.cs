using UnityEngine;
using System.Collections;

public class UIManager : MonoBehaviour
{
    // Set by PlayerDeath so a retry skips the main menu
    public static bool SkipMenuOnLoad;

    [Header("UI References")]
    [SerializeField] private GameObject gameUI;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private GameObject playerUI;

    [Header("Fade Settings")]
    [SerializeField] private float fadeDuration = 1.5f;

    private PlayerMovement playerMovement;
    private Ambience ambience;
    private bool gameStarted = false;

    private void Awake()
    {
        ambience = FindAnyObjectByType<Ambience>();
        playerMovement = FindAnyObjectByType<PlayerMovement>();

        if (canvasGroup == null && gameUI != null)
            canvasGroup = gameUI.GetComponent<CanvasGroup>();
    }

    private void Start()
    {
        if (SkipMenuOnLoad)
        {
            SkipMenuOnLoad = false;
            gameStarted = true;

            if (gameUI != null)
                gameUI.SetActive(false);

            BeginGame();
            return;
        }

        // Main menu: player and monster stay frozen until Play is pressed
        if (playerMovement != null)
            playerMovement.SetControlEnabled(false);

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }

        playerUI.SetActive(false);
    }

    public void PlayButton()
    {
        if (gameStarted) return;

        gameStarted = true;
        StartCoroutine(FadeOutUI());
    }

    private IEnumerator FadeOutUI()
    {
        float elapsedTime = 0f;

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;

            canvasGroup.alpha = Mathf.Lerp(
                1f,
                0f,
                elapsedTime / fadeDuration
            );

            yield return null;
        }

        canvasGroup.alpha = 0f;
        gameUI.SetActive(false);

        BeginGame();
    }

    private void BeginGame()
    {
        if (ambience != null)
            ambience.FadeInAmbience();

        if (playerMovement != null)
            playerMovement.SetControlEnabled(true);
        
        playerUI.SetActive(true);
    }

    public void QuitButton()
    {
        Application.Quit();
    }
}