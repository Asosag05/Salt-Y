using UnityEngine;
using UnityEngine.Audio;

[RequireComponent(typeof(SfxPlayer))]
public class PlayerAudioBridge : MonoBehaviour
{
    [SerializeField] private movimiento jugadorMovimiento;
    [SerializeField] private AudioMixerGroup grupoMovimiento;

    [SerializeField] private AudioClip[] clipsSalto;
    [SerializeField, Range(0f, 1f)] private float volumenSalto = 0.75f;
    [SerializeField] private Vector2 rangoPitchSalto = new Vector2(0.95f, 1.05f);

    [SerializeField] private AudioClip clipAterrizaje;
    [SerializeField] private float velocidadCaidaMaxima = 20f;
    [SerializeField] private float umbralMinimoImpacto= 2.0f;
    [SerializeField] private AnimationCurve curvaVolumenAterrizaje= AnimationCurve.EaseInOut(0f, 0.28f, 1f, 1f);
    [SerializeField] private Vector2 rangoPitchAterrizajeSuave =new Vector2(1.02f, 1.12f);
    [SerializeField] private Vector2 rangoPitchAterrizajeFuerte = new Vector2(0.84f, 0.94f);
    [SerializeField] private float cooldownAterrizaje = 0.08f;

    private SfxPlayer sfxPlayer;
    private float tiempoUltimoAterrizaje = -10f;

    private void Awake()
    {
        sfxPlayer = GetComponent<SfxPlayer>();
        if(jugadorMovimiento == null)
        {
            jugadorMovimiento = GetComponentInParent<movimiento>();
        }
    }

    private void OnEnable()
    {
        if(jugadorMovimiento != null)
        {
            jugadorMovimiento.AlSaltar += ManejarSalto;
            jugadorMovimiento.AlAterrizar += ManejarAterrizaje;
        }
    }

    private void OnDisable()
    {
        if(jugadorMovimiento != null)
        {
            jugadorMovimiento.AlSaltar -= ManejarSalto;
            jugadorMovimiento.AlAterrizar -= ManejarAterrizaje;
        }
    }

    private void ManejarSalto(){
        sfxPlayer.ReproducirAleatorio(clipsSalto, volumenSalto, rangoPitchSalto.x, rangoPitchSalto.y, grupoMovimiento);
    }

    private void ManejarAterrizaje (float rapidezImpacto)
    {
        if(clipAterrizaje == null) return;
        if(rapidezImpacto < umbralMinimoImpacto) return;
        if(Time.unscaledTime - tiempoUltimoAterrizaje < cooldownAterrizaje) return;

        tiempoUltimoAterrizaje = Time.unscaledTime;
        float intensidad = Mathf.InverseLerp(umbralMinimoImpacto, velocidadCaidaMaxima, rapidezImpacto);
        float volumen = Mathf.Clamp01(curvaVolumenAterrizaje.Evaluate(intensidad));
        float pitch = Mathf.Lerp(Random.Range(rangoPitchAterrizajeSuave.x, rangoPitchAterrizajeSuave.y),
            Random.Range(rangoPitchAterrizajeFuerte.x, rangoPitchAterrizajeFuerte.y),intensidad);
        sfxPlayer.Reproducir(clipAterrizaje, volumen, pitch, grupoMovimiento);
    } 
}