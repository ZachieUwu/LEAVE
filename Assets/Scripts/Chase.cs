
using UnityEngine;
using System.Collections;

public class Chase : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private AudioSource chaseSound;

    [Header("Volume Settings")]
    [Range(0f, 1f)]
    [SerializeField] private float startingVolume = 0.15f;

    [Range(0f, 1f)]
    [SerializeField] private float targetVolume = 1f;

    [SerializeField] private float fadeDuration = 3f;

    private Coroutine fadeCoroutine;

    private void Start()
    {
        if (chaseSound == null)
        {
            Debug.LogError("Chase: AudioSource is missing!");
            return;
        }

        chaseSound.loop = true;
        chaseSound.volume = startingVolume;
        chaseSound.Play();
    }

    public void FadeInAmbience()
    {
        FadeTo(targetVolume);
    }

    public void FadeOutAmbience()
    {
        FadeTo(startingVolume);
    }

    private void FadeTo(float target)
    {
        if (chaseSound == null)
            return;

        if (!chaseSound.isPlaying)
            chaseSound.Play();

        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);

        fadeCoroutine = StartCoroutine(FadeVolume(target));
    }

    private IEnumerator FadeVolume(float target)
    {
        float startVolume = chaseSound.volume;
        float elapsedTime = 0f;

        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;

            chaseSound.volume = Mathf.Lerp(
                startVolume,
                target,
                Mathf.Clamp01(elapsedTime / fadeDuration)
            );

            yield return null;
        }

        chaseSound.volume = target;
        fadeCoroutine = null;
    }

    public void StopMusic()
    {
        if (chaseSound != null && chaseSound.isPlaying)
        {
            chaseSound.Stop();
        }
    }
}
