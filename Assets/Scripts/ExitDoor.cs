using Unity.VisualScripting;
using UnityEngine;
using System.Collections;
using System;

public class ExitDoor : MonoBehaviour
{
    [SerializeField] private GameObject exitDoorUI;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            StartCoroutine(Exit());
        }
    }

    IEnumerator Exit()
    {
        exitDoorUI.SetActive(true);
        SoundEffectManager.PlaySound("Exit");
        yield return new WaitForSeconds(3f);

        // Closes the built application
        Application.Quit();

        // Stops play mode inside the Unity Editor
        #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }
}
