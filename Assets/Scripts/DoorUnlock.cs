using UnityEngine;
using System.Collections;

public class DoorUnlock : MonoBehaviour
{
    [SerializeField] private GameObject door;
    [SerializeField] private GameObject dialogue;

    void Start()
    {
        door.SetActive(false);
        dialogue.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if(other.CompareTag("Player"))
        {
            SoundEffectManager.PlaySound("Button");
            door.SetActive(true);
            StartCoroutine(ShowDialogue());
        }
    }

    IEnumerator ShowDialogue()
    {
        dialogue.SetActive(true);
        yield return new WaitForSeconds(5f);
        dialogue.SetActive(false);
    }
}
