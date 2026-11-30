using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SoundEffectManager : MonoBehaviour
{
    public static AudioClip
        Alert,
        Death,
        Exit,
        MonsterScream,
        Jumpscare,
        Button,
        MonsterFootstep,
        PlayerFootstep;

    static AudioSource audioSRC;

    void Start()
    {
        Alert = Resources.Load<AudioClip>("Alert");
        Death = Resources.Load<AudioClip>("Death");
        Exit = Resources.Load<AudioClip>("Exit");
        MonsterScream = Resources.Load<AudioClip>("MonsterScream");
        Jumpscare = Resources.Load<AudioClip>("Jumpscare");
        Button = Resources.Load<AudioClip>("Button");
        MonsterFootstep = Resources.Load<AudioClip>("MonsterFootstep");
        PlayerFootstep = Resources.Load<AudioClip>("PlayerFootstep");

        audioSRC = GetComponent<AudioSource>();
    }

    public static void PlaySound (string clip)
    {
        switch (clip)
        {
            case "Alert":
                audioSRC.PlayOneShot (Alert);
            break;
            
            case "Death":
                audioSRC.PlayOneShot (Death); 
            break;
            
            case "Exit":
                audioSRC.PlayOneShot (Exit);
            break;
            
            case "MonsterScream":
                audioSRC.PlayOneShot (MonsterScream);
            break;

            case "Jumpscare":
                audioSRC.PlayOneShot (Jumpscare);
             break;
            case "Button":
                audioSRC.PlayOneShot (Button);
            break;

            case "MonsterFootstep":
                audioSRC.PlayOneShot(MonsterFootstep);
            break;

            case "PlayerFootstep":
                audioSRC.PlayOneShot(PlayerFootstep);
            break;
        }
    }
}
