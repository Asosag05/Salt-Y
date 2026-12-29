using UnityEngine;
using UnityEngine.Audio;

public class MusicaNivel : MonoBehaviour
{
    public AudioClip calma;   // seccion1_calma
    public AudioClip drop;    // seccion2_drop
    public AudioClip final;   // seccion3_final

    [SerializeField] private AudioMixerGroup grupoMusica;

    const double Compas = 4 * 60.0 / 148;

    AudioSource fuenteCalma, fuenteDrop, fuenteFinal;
    bool enFinal;
    double inicio;
    bool cambiado;

    void Start()
    {
        fuenteCalma = CrearFuente(calma);
        fuenteDrop = CrearFuente(drop);
        fuenteFinal = CrearFuente(final);
        fuenteDrop.volume = 0.45f;
        fuenteFinal.volume = 0.45f;
        inicio = AudioSettings.dspTime + 0.1;
        fuenteCalma.PlayScheduled(inicio);
    }

    AudioSource CrearFuente(AudioClip clip)
    {
        var fuente = gameObject.AddComponent<AudioSource>();
        fuente.clip = clip;
        fuente.loop = true;
        fuente.playOnAwake = false;
        if (grupoMusica != null)
        {
            fuente.outputAudioMixerGroup = grupoMusica;
        }
        return fuente;
    }

    void OnTriggerEnter2D(Collider2D otro)
    {
        if (cambiado || !otro.CompareTag("Player")) return;
        cambiado = true;

        // Espera al siguiente compás para que el cambio vaya a ritmo
        double ahora = AudioSettings.dspTime + 0.1;
        double compases = System.Math.Ceiling(System.Math.Max(0, ahora - inicio) / Compas);
        double cambio = inicio + compases * Compas;


        int compasCalma = (int)System.Math.Round(compases) % 8;
        fuenteDrop.timeSamples = (12 + compasCalma) * (drop.samples / 20);

        fuenteDrop.PlayScheduled(cambio);
        fuenteCalma.SetScheduledEndTime(cambio);
    }

    public void EntrarFinal()
    {
        if (enFinal) return;
        enFinal = true;

        double ahora = AudioSettings.dspTime + 0.1;
        double compases = System.Math.Ceiling(System.Math.Max(0, ahora - inicio) / Compas);
        double cambio = inicio + compases * Compas;

        // Mismo acorde en el que va la canción anterior
        int compas = (int)System.Math.Round(compases) % 4;
        fuenteFinal.timeSamples = compas * (final.samples / 20);

        fuenteFinal.PlayScheduled(cambio);
        if (cambiado) fuenteDrop.SetScheduledEndTime(cambio);
        else fuenteCalma.SetScheduledEndTime(cambio);
        cambiado = true;
    }
}