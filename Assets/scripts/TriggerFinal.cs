using UnityEngine;

public class TriggerFinal : MonoBehaviour
{
    public MusicaNivel musica;

    void OnTriggerEnter2D(Collider2D otro)
    {
        if (otro.CompareTag("Player")) musica.EntrarFinal();
    }
}