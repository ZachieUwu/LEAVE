using UnityEngine;
using System.Collections;

public class DoorUnlock : MonoBehaviour
{
    [SerializeField] private GameObject dialogue;
    [SerializeField] private float noiseDistance = 40f;   // 0 = the monster hears it from anywhere
    [SerializeField] private float dialogueDuration = 5f;

    private bool pressed;

    void Start()
    {
        if (dialogue != null)
            dialogue.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        MonsterMove monster = FindAnyObjectByType<MonsterMove>();
        if (monster != null)
            monster.HearNoise(transform.position, noiseDistance);

        if (pressed || !other.CompareTag("Player"))
            return;

        pressed = true;

        SoundEffectManager.PlaySound("Button");

        if (ObjectiveManager.Instance != null)
            ObjectiveManager.Instance.ButtonPressed();
    }
}