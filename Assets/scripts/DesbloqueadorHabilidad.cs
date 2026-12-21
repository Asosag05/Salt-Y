using UnityEngine;

public class DesbloqueadorHabilidad : MonoBehaviour
{
    public enum TipoHabilidad { Telarana, Dash}
    
    public TipoHabilidad habilidadDesbloquear;
    private bool yaActivado = false;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if(yaActivado || !collision.CompareTag("Player")) return;
        if(habilidadDesbloquear == TipoHabilidad.Telarana){
            WebLauncher webLauncher = collision.GetComponent<WebLauncher>();
            if (webLauncher != null){
                webLauncher.telaranaDesbloqueada = true;
                yaActivado = true;
                Debug.Log("Telaraña desbloqueada");
            }
        } else if (habilidadDesbloquear == TipoHabilidad.Dash){
            movimiento movimientoScript = collision.GetComponent<movimiento>();
            if (movimientoScript != null){
                movimientoScript.dashUnlocked = true;
                yaActivado = true;
                Debug.Log("Dash desbloqueado");
            }
        }
    }
}