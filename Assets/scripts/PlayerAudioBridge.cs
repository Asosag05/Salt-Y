using UnityEngine;
using UnityEngine.Audio;

[RequireComponent(typeof(SfxPlayer))]
public class PlayerAudioBridge : MonoBehaviour
{
    [SerializeField] private movimiento jugadorMovimiento;
    [SerializeField] private WebLauncher webLauncher;
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private DistanceJoint2D distanceJoint;
    [SerializeField] private AudioMixerGroup grupoMovimiento;
    [SerializeField] private AudioMixerGroup grupoHabilidades;

    //Salto
    [SerializeField] private AudioClip[] clipsSalto;
    [SerializeField, Range(0f, 1f)] private float volumenSalto = 0.75f;
    [SerializeField] private Vector2 rangoPitchSalto = new Vector2(0.95f, 1.05f);

    //Aterrizaje
    [SerializeField] private AudioClip clipAterrizaje;
    [SerializeField] private float velocidadCaidaMaxima = 20f;
    [SerializeField] private float umbralMinimoImpacto= 1.0f;
    [SerializeField] private AnimationCurve curvaVolumenAterrizaje= AnimationCurve.EaseInOut(0f, 0.28f, 1f, 1f);
    [SerializeField] private Vector2 rangoPitchAterrizajeSuave =new Vector2(1.02f, 1.12f);
    [SerializeField] private Vector2 rangoPitchAterrizajeFuerte = new Vector2(0.84f, 0.94f);
    [SerializeField] private float cooldownAterrizaje = 0.08f;

    //Pasos
    [SerializeField] private AudioClip[] clipsPasos;
    [SerializeField, Range(0f, 1f)] private float volumenPasos = 0.32f;
    [SerializeField] private Vector2 rangoPitchPasos = new Vector2(0.92f, 1.15f);
    [SerializeField] private float velocidadMinimaPasos = 0.6f;
    [SerializeField] private float velocidadMaximaPasos = 7f;
    [SerializeField] private float intervaloPasoLento = 0.24f;
    [SerializeField] private float intervaloPasoRapido = 0.10f;

    //Dash y recarga de dash
    [SerializeField] private AudioClip clipDash;
    [SerializeField, Range(0f, 1f)] private float volumenDash = 0.8f;
    [SerializeField] private Vector2 rangoPitchDash = new Vector2(0.95f, 1.08f);
    [SerializeField] private AudioClip clipRecargaAirDash;
    [SerializeField, Range(0f, 1f)] private float volumenRecargaAirDash = 0.45f;
    [SerializeField] private bool soloSonarRecargaPorTelarana = true;

    //Telarana
    [SerializeField] private AudioClip clipDisparoWeb;
    [SerializeField, Range(0f, 1f)] private float volumenDisparoWeb = 0.65f;
    [SerializeField] private Vector2 rangoPitchDisparoWeb = new Vector2(0.95f, 1.08f);
    [SerializeField] private AudioClip clipConectarWeb;
    [SerializeField, Range(0f, 1f)] private float volumenConectarWeb = 0.8f;
    [SerializeField] private Vector2 rangoPitchConectarWeb = new Vector2(0.92f, 1.06f);
    [SerializeField] private AudioClip clipEnrollarWeb;
    [SerializeField, Range(0f, 1f)] private float volumenEnrollarWeb = 0.35f;
    [SerializeField] private float intervaloSonidoEnrollar = 0.12f;
    [SerializeField] private AudioClip clipAvisoCorteWeb;
    [SerializeField, Range(0f, 1f)] private float volumenAvisoCorteWeb = 0.5f;
    [SerializeField] private AudioClip clipSoltarWebNormal;
    [SerializeField, Range(0f, 1f)] private float volumenSoltarWebNormal = 0.5f;
    [SerializeField] private AudioClip clipRomperWebObstaculo;
    [SerializeField, Range(0f, 1f)] private float volumenRomperWebObstaculo = 0.9f;

    private SfxPlayer sfxPlayer;
    private float tiempoUltimoAterrizaje = -10f;
    private float temporizadorPasos = 0.05f;
    private bool estaEnDash;
    private float ultimoSonidoEnrollar = -10f;
    private float ultimoAvisoCorte = -10f;

    private void Awake()
    {
        sfxPlayer = GetComponent<SfxPlayer>();
        if(jugadorMovimiento == null)
        {
            jugadorMovimiento = GetComponentInParent<movimiento>();
        }
        if (rb == null)
        {
            rb = GetComponentInParent<Rigidbody2D>();
        }
        if (distanceJoint == null)
        {
            distanceJoint = GetComponentInParent<DistanceJoint2D>();
        }
        if (webLauncher == null)
        {
            webLauncher = GetComponentInParent<WebLauncher>();
        }
    }

    private void OnEnable()
    {
        if(jugadorMovimiento != null)
        {
            jugadorMovimiento.AlSaltar += ManejarSalto;
            jugadorMovimiento.AlAterrizar += ManejarAterrizaje;
            jugadorMovimiento.AlIniciarDash += ManejarIniciarDash;
            jugadorMovimiento.AlTerminarDash += ManejarTerminarDash;
            jugadorMovimiento.AlRecargarAirDash += ManejarRecargaAirDash;
        }
        if(webLauncher != null)
        {
            webLauncher.AlLanzar += ManejarDisparoWeb;
            webLauncher.AlConectarFisicas += ManejarConectarWeb;
            webLauncher.AlCambiarLongitudCuerda += ManejarEnrolladoWeb;
            webLauncher.AlIniciarAvisoCorte += ManejarAvisoCorteWeb;
            webLauncher.AlSoltarNormal += ManejarSoltarWebNormal;
            webLauncher.AlRomperPorObstaculo += ManejarRomperWebObstaculo;
        }
    }

    private void OnDisable()
    {
        if(jugadorMovimiento != null)
        {
            jugadorMovimiento.AlSaltar -= ManejarSalto;
            jugadorMovimiento.AlAterrizar -= ManejarAterrizaje;
            jugadorMovimiento.AlIniciarDash -= ManejarIniciarDash;
            jugadorMovimiento.AlTerminarDash -= ManejarTerminarDash;
            jugadorMovimiento.AlRecargarAirDash -= ManejarRecargaAirDash;
            estaEnDash = false;
        }
        if(webLauncher != null)
        {
            webLauncher.AlLanzar -= ManejarDisparoWeb;
            webLauncher.AlConectarFisicas -= ManejarConectarWeb;
            webLauncher.AlCambiarLongitudCuerda -= ManejarEnrolladoWeb;
            webLauncher.AlIniciarAvisoCorte -= ManejarAvisoCorteWeb;
            webLauncher.AlSoltarNormal -= ManejarSoltarWebNormal;
            webLauncher.AlRomperPorObstaculo -= ManejarRomperWebObstaculo;
        }
        estaEnDash = false;
    }

    private void Update()
    {
        ActualizarPasos();
    }

    private void ActualizarPasos()
    {
        if (clipsPasos == null || clipsPasos.Length == 0) return;
        if (jugadorMovimiento == null || rb == null) return;

        bool enBalanceo = distanceJoint != null && distanceJoint.enabled;
        float velocidadHorizontal = Mathf.Abs(rb.linearVelocity.x);
        bool caminando = jugadorMovimiento.IsGrounded() && !estaEnDash && !enBalanceo && velocidadHorizontal > velocidadMinimaPasos;

        if (!caminando)
        {
            temporizadorPasos = Mathf.Min(temporizadorPasos, 0.05f);
            return;
        }

        temporizadorPasos -= Time.deltaTime;
        if(temporizadorPasos <= 0f)
        {
            float t = Mathf.InverseLerp(velocidadMinimaPasos, velocidadMaximaPasos, velocidadHorizontal);
            temporizadorPasos = Mathf.Lerp(intervaloPasoLento, intervaloPasoRapido, t);
            float volumenFinal= volumenPasos * Mathf.Lerp(0.7f, 1f, t);
            sfxPlayer.ReproducirAleatorio(clipsPasos, volumenFinal, rangoPitchPasos.x, rangoPitchPasos.y, grupoMovimiento);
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

    private void ManejarIniciarDash()
    {
        estaEnDash = true;
        if(clipDash == null) return ;
        float pitch= Random.Range(rangoPitchDash.x, rangoPitchDash.y);
        sfxPlayer.Reproducir(clipDash, volumenDash, pitch, grupoHabilidades);
    }

    private void ManejarTerminarDash()
    {
        estaEnDash = false;
    }

    private void ManejarRecargaAirDash(bool porBalanceo)
    {
        if(soloSonarRecargaPorTelarana && !porBalanceo) return;
        if(clipRecargaAirDash == null) return;
        sfxPlayer.Reproducir(clipRecargaAirDash, volumenRecargaAirDash, 1f, grupoHabilidades);
    }

    private void ManejarDisparoWeb()
    {
        if(clipDisparoWeb == null) return;
        float pitch = Random.Range(rangoPitchDisparoWeb.x, rangoPitchDisparoWeb.y);
        sfxPlayer.Reproducir(clipDisparoWeb, volumenDisparoWeb, pitch, grupoHabilidades);
    }

    private void ManejarConectarWeb()
    {
        if(clipConectarWeb == null) return;
        float pitch = Random.Range(rangoPitchConectarWeb.x, rangoPitchConectarWeb.y);
        sfxPlayer.Reproducir(clipConectarWeb, volumenConectarWeb, pitch, grupoHabilidades);
    }

    private void ManejarEnrolladoWeb(float direccion)
    {
        if(clipEnrollarWeb == null) return;
        if(Time.unscaledTime - ultimoSonidoEnrollar < intervaloSonidoEnrollar) return;
        ultimoSonidoEnrollar = Time.unscaledTime;
        float pitch = direccion > 0f ? 1.08f : 0.92f;
        sfxPlayer.Reproducir(clipEnrollarWeb, volumenEnrollarWeb, pitch, grupoHabilidades);
    }

    private void ManejarAvisoCorteWeb()
    {
        if(clipAvisoCorteWeb == null) return;
        if(Time.unscaledTime - ultimoAvisoCorte < 0.2f) return;
        ultimoAvisoCorte = Time.unscaledTime;
        sfxPlayer.Reproducir(clipAvisoCorteWeb, volumenAvisoCorteWeb, 1f, grupoHabilidades);
    }

    private void ManejarSoltarWebNormal()
    {
        if(clipSoltarWebNormal == null) return;
        float pitch = Random.Range(0.95f, 1.05f);
        sfxPlayer.Reproducir(clipSoltarWebNormal, volumenSoltarWebNormal, pitch, grupoHabilidades);
    }

    private void ManejarRomperWebObstaculo()
    {
        if(clipRomperWebObstaculo == null) return;
        float pitch = Random.Range(0.95f, 1.05f);
        sfxPlayer.Reproducir(clipRomperWebObstaculo, volumenRomperWebObstaculo, pitch, grupoHabilidades);
    }
}