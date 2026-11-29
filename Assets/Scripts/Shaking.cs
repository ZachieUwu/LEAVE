using UnityEngine;
using Unity.Cinemachine;

public class Shaking : MonoBehaviour
{
    public static Shaking instance;

    [SerializeField] private float globalShakeForce = 1f;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
    }

    public void CameraShaking(CinemachineImpulseSource impulseSource)
    {
        if (instance != null)
        {
            impulseSource.GenerateImpulseWithForce(globalShakeForce);
        }
    }
}
