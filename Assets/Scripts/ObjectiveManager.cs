using System.Collections;
using UnityEngine;
using TMPro;

public class ObjectiveManager : MonoBehaviour
{
    public static ObjectiveManager Instance { get; private set; }

    [SerializeField] private GameObject door;
    [SerializeField] private TMP_Text counterText;
    [SerializeField] private string label = "Switches";
    [SerializeField] private float showDuration = 3f;

    private int total;
    private int pressed;
    private Coroutine showRoutine;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        // Counts every DoorUnlock button in the scene automatically
        total = FindObjectsByType<DoorUnlock>(FindObjectsSortMode.None).Length;

        if (door != null)
            door.SetActive(false);

        if (counterText != null)
            counterText.gameObject.SetActive(false);
    }

    public void ButtonPressed()
    {
        pressed++;

        if (pressed >= total && door != null)
            door.SetActive(true);

        ShowCounter();
    }

    void ShowCounter()
    {
        if (counterText == null)
            return;

        counterText.text = label + ": " + pressed + "/" + total;

        if (showRoutine != null)
            StopCoroutine(showRoutine);

        showRoutine = StartCoroutine(ShowCounterRoutine());
    }

    IEnumerator ShowCounterRoutine()
    {
        counterText.gameObject.SetActive(true);
        yield return new WaitForSeconds(showDuration);
        counterText.gameObject.SetActive(false);
        showRoutine = null;
    }
}