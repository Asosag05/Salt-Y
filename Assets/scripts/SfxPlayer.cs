using UnityEngine;
using UnityEngine.Audio;

public class SfxPlayer : MonoBehaviour
{
    [SerializeField, Range(4,24)] private int tamanoPool = 10;
    [SerializeField] private AudioMixerGroup grupoPorDefecto;

    private AudioSource[] fuentes;
    private int indiActual = 0;

    private void Awake()
    {
        fuentes = new AudioSource[tamanoPool];
        for (int i = 0; i < tamanoPool; i++)
        {
            AudioSource fuente = gameObject.AddComponent<AudioSource>();
            fuente.playOnAwake = false;
            fuente.loop = false;
            fuente.spatialBlend = 0f;
            fuente.outputAudioMixerGroup = grupoPorDefecto;
            fuentes[i] = fuente;
        }
    }

    public void ReproducirAleatorio(AudioClip[] clips, float volumen = 1f, float pitchMin = 0.95f, float pitchMax = 1.05f, AudioMixerGroup grupoOpcional = null)
    {
        if (clips == null || clips.Length == 0) return;
        AudioClip clip = clips[Random.Range(0, clips.Length)];
        if (clip == null) return;
        Reproducir(clip, volumen, Random.Range(pitchMin, pitchMax), grupoOpcional);
    }

    public void Reproducir(AudioClip clip, float volumen = 1f, float pitch = 1f, AudioMixerGroup grupoOpcional = null)
    {
        if(clip == null || fuentes == null || fuentes.Length == 0) return;
        AudioSource fuente = ObtenerFuente();
        fuente.outputAudioMixerGroup = grupoOpcional != null ? grupoOpcional : grupoPorDefecto;
        fuente.clip = clip;
        fuente.volume = Mathf.Clamp01(volumen);
        fuente.pitch = Mathf.Clamp(pitch, 0.25f, 3f);
        fuente.Play();
    }

    private AudioSource ObtenerFuente()
    {
        for(int i = 0; i < fuentes.Length; i++)
        {
            int indice = (indiActual + i) % fuentes.Length;
            if (!fuentes[indice].isPlaying)
            {
                indiActual = (indice + 1) % fuentes.Length;
                return fuentes[indice];
            }
        }

        AudioSource fuente = fuentes[indiActual];
        indiActual = (indiActual + 1) % fuentes.Length;
        return fuente;
    }
}