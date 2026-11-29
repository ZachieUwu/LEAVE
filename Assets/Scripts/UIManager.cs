
using UnityEngine;
using System.Collections;

public class UIManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject gameUI;
    [SerializeField] private CanvasGroup canvasGroup;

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
        playerMovement.SetControlEnabled(false);

        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;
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

        ambience.FadeInAmbience();
        playerMovement.SetControlEnabled(true);
    }

    public void QuitButton()
    {
        Application.Quit();
    }
}
