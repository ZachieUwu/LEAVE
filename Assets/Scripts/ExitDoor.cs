using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ExitDoor : MonoBehaviour
{
    [SerializeField] private GameObject exitDoorUI;
    [SerializeField] private float exitDelay = 3f;

    [SerializeField] private bool reloadSceneInsteadOfQuit = false;

    private bool hasExited;

    private void OnTriggerEnter(Collider other)
    {
        if (hasExited || !other.CompareTag("Player"))
            return;

        hasExited = true;
        StartCoroutine(Exit());
    }

    private IEnumerator Exit()
    {
        PlayerMovement player = FindAnyObjectByType<PlayerMovement>();
        if (player != null)
            player.SetControlEnabled(false);

        MonsterMove monster = FindAnyObjectByType<MonsterMove>();
        if (monster != null)
            monster.StopMonster();

        Ambience ambience = FindAnyObjectByType<Ambience>();
        if (ambience != null)
            ambience.StopMusic();

        Chase chase = FindAnyObjectByType<Chase>();
        if (chase != null)
            chase.StopMusic();

        if (exitDoorUI != null)
            exitDoorUI.SetActive(true);

        SoundEffectManager.PlaySound("Exit");

        yield return new WaitForSeconds(exitDelay);

        if (reloadSceneInsteadOfQuit)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            yield break;
        }

        // Closes the built application
        Application.Quit();

#if UNITY_EDITOR
        // Stops play mode inside the Unity Editor
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}