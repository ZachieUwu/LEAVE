using System;
using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ExitDoorWeb : MonoBehaviour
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
        yield return new WaitForSeconds(5f);
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
