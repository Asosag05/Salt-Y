using UnityEngine;
using UnityEngine.SceneManagement;

public class Coin : MonoBehaviour
{
    [SerializeField] private GameObject NivelCompletado;
    [SerializeField] private bool permitirReinicioConTecla = true;

    private bool completado = false;

    private void Start()
    {
        if (NivelCompletado != null)
        {
            NivelCompletado.SetActive(false);
        }
    }

    private void Update()
    {
        if (completado && permitirReinicioConTecla && Input.GetKeyDown(KeyCode.R))
        {
            ReiniciarNivel();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (completado)
        {
            return;
        }
        if (other.CompareTag("Player"))
        {
            completado = true;

            if (NivelCompletado != null)
            {
                NivelCompletado.SetActive(true);
            }

            Rigidbody2D rb = other.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.bodyType = RigidbodyType2D.Static;
            }

            movimiento scriptMov = other.GetComponent<movimiento>();
            if (scriptMov != null)
            {
                scriptMov.enabled = false;
            }

            WebLauncher scriptTela = other.GetComponent<WebLauncher>();
            if (scriptTela != null)
            {
                scriptTela.enabled = false;
            }

            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.enabled = false;
            }

            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.enabled = false;
            }
        }
    }

    public void ReiniciarNivel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}