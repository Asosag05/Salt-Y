using UnityEngine;

public class AnimacionArana : MonoBehaviour
{
    [SerializeField] float velocidadMinimaCaminar = 0.5f;
    [SerializeField] float umbralCima = 2.5f;
    [SerializeField] float impactoMinimo = 4f;

    private Animator animator;
    private movimiento mov;
    private WebLauncher lanzador;
    private Rigidbody2D rb;
    private DistanceJoint2D joint;

    private string actual;
    private float bloqueo;      // tiempo restante de una animacion que no se interrumpe
    private bool lanzando;      // la telarana va de camino
    private bool enDash;
    private bool soltando;      // cayendo despues de soltarla

    void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        mov = GetComponent<movimiento>();
        lanzador = GetComponent<WebLauncher>();
        rb = GetComponent<Rigidbody2D>();
        joint = GetComponent<DistanceJoint2D>();
    }

    void OnEnable()
    {
        mov.AlAterrizar += Aterrizar;
        mov.AlIniciarDash += IniciarDash;
        mov.AlTerminarDash += TerminarDash;
        lanzador.AlLanzar += Lanzar;
        lanzador.AlSoltar += Soltar;
    }

    void OnDisable()
    {
        mov.AlAterrizar -= Aterrizar;
        mov.AlIniciarDash -= IniciarDash;
        mov.AlTerminarDash -= TerminarDash;
        lanzador.AlLanzar -= Lanzar;
        lanzador.AlSoltar -= Soltar;
    }

    void Update()
    {
        bloqueo -= Time.deltaTime;
        bool enSuelo = mov.IsGrounded();
        Vector2 v = rb.linearVelocity;

        if (joint.enabled) lanzando = false;
        if (enDash || bloqueo > 0f || lanzando) return;

        if (joint.enabled && !enSuelo)
        {
            soltando = false;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) Poner("Subir");
            else if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) Poner("Bajar");
            else Poner("Colgada");
        }
        else if (!enSuelo)
        {
            if (soltando) return;   // se queda en el ultimo frame de Soltar
            string fase = v.y > umbralCima ? "Subida" : v.y < -umbralCima ? "Caida" : "Cima";
            Poner(fase + "Vertical");
        }
        else
        {
            soltando = false;
            if (Mathf.Abs(v.x) > velocidadMinimaCaminar) Poner(v.x > 0f ? "CaminarDer" : "CaminarIzq");
            else Poner("Idle");
        }
    }

    void IniciarDash()
    {
        enDash = true;
        bloqueo = 0f;
        soltando = false;
        Poner(rb.linearVelocity.x > 0f ? "DashDer" : "DashIzq");
    }

    void TerminarDash()
    {
        enDash = false;
    }

    void Lanzar()
    {
        lanzando = true;
        enDash = false;
        soltando = false;
        Accion("Lanzar");
    }

    void Soltar()
    {
        // WebLauncher avisa en cada clic soltado: solo importa si habia telarana
        if (!lanzando && actual != "Lanzar" && actual != "Colgada" && actual != "Subir" && actual != "Bajar") return;

        lanzando = false;
        bloqueo = 0f;
        if (!mov.IsGrounded())
        {
            soltando = true;
            Poner("Soltar");
        }
    }

    void Aterrizar(float impacto)
    {
        if (enDash) return;
        if (soltando || impacto > impactoMinimo) Accion("AterrizarSaltoVertical");
        soltando = false;
    }

    void Accion(string clip)
    {
        actual = null;
        Poner(clip);
        bloqueo = Duracion(clip);
    }

    void Poner(string clip)
    {
        if (clip == actual) return;
        actual = clip;
        animator.Play(clip, 0, 0f);
    }

    float Duracion(string nombre)
    {
        foreach (AnimationClip c in animator.runtimeAnimatorController.animationClips)
            if (c.name == nombre) return c.length;
        Debug.LogWarning("Falta el clip " + nombre);
        return 0f;
    }
}
