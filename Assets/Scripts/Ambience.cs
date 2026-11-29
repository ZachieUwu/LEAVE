using UnityEngine;
using System.Collections;

public class Ambience : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private AudioSource ambienceSound;

    [Header("Volume Settings")]
    [SerializeField] private float startingVolume = 0.15f;
    [SerializeField] private float targetVolume = 1f;
    [SerializeField] private float fadeDuration = 3f;

    private Coroutine fadeCoroutine;

    private void Start()
    {
        ambienceSound.volume = startingVolume;
        ambienceSound.loop = true;
        ambienceSound.Play();
    }

    public void FadeInAmbience()
    {
        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);

        fadeCoroutine = StartCoroutine(FadeVolume());
    }

    private IEnumerator FadeVolume()
    {
        float startVolume = ambienceSound.volume;
        float elapsedTime = 0f;

        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;

            ambienceSound.volume = Mathf.Lerp(
                startVolume,
                targetVolume,
                elapsedTime / fadeDuration
            );

            yield return null;
        }

        ambienceSound.volume = targetVolume;
        fadeCoroutine = null;
    }

    public void StopMusic()
    {
        if (ambienceSound != null && ambienceSound.isPlaying)
        {
            ambienceSound.Stop();
        }
    }
}
