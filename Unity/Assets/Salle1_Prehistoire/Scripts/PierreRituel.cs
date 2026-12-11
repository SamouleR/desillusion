using UnityEngine;

public class PierreRituel : MonoBehaviour
{
    public int index;
    public RituelBraises rituel;
    void OnMouseDown() { rituel?.Toucher(index); }
    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<Camera>() != null || other.GetComponentInParent<CharacterController>() != null || other.CompareTag("MainCamera"))
            rituel?.Toucher(index);
    }
}
