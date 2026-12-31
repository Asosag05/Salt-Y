using UnityEngine;
using System;

public class WebLauncher : MonoBehaviour
{
    public event System.Action AlLanzar;
    public event System.Action AlSoltar;

    public bool telaranaDesbloqueada = true;
    public SpiderWeb telarana;
    public float distanciaMax = 15f;
    public LayerMask capasEnganchables;

    public LayerMask capasObstaculos;
    [SerializeField] private float velocidadRecoger = 5f; 
    [SerializeField] private float distanciaMinima = 0.8f; 
    [SerializeField] private float longitudMaximaCuerda = 6f; 

    public float radioAsistencia = 0.1f;


    public bool mostrarIndicador = true;
    public Material materialIndicador;
    public Color colorValido = new Color(0.2f, 1f, 0.4f, 0.9f);
    public Color colorInvalido = new Color(1f, 0.3f, 0.3f, 0.6f);
    public Color colorNoDisponible = new Color(0.7f, 0.7f, 0.7f, 0.35f);
    public float grosorLinea = 0.04f;
    public float radioMira = 0.25f;
    public int sortingOrder = 50;

    private DistanceJoint2D distanceJoint;
    private Vector2 puntoDeAnclaje;

    private movimiento scriptMovimiento;
    private bool puedeDisparar = true;
    private bool enganchado = false;

    private Camera cam;
    private LineRenderer mira;
    private const int SegmentosMira = 24;

    [SerializeField] private float margenCorteObstaculo = 0.35f;
    [SerializeField] private float tiempoGraciaCorte = 0.15f;
    private float contadorObstruccion = 0f;
    
    private bool enAvisoCorte =false;
    public event Action AlConectarFisicas;
    public event Action<float> AlCambiarLongitudCuerda;
    public event Action AlIniciarAvisoCorte;
    public event Action AlSoltarNormal;
    public event Action AlRomperPorObstaculo;


    // Variables para los tests
    public bool testMode = false;
    public Vector2 testMousePosition = new Vector2(0,0);
    public bool testClimbUpInput = false;
    public bool testClimbDownInput = false;

    void Awake()
    {
      distanceJoint = GetComponent<DistanceJoint2D>();
        if (distanceJoint != null)
        {
            distanceJoint.enabled = false;
            distanceJoint.autoConfigureConnectedAnchor = false;
            distanceJoint.autoConfigureDistance = false;
            distanceJoint.connectedBody = null;
            distanceJoint.anchor = Vector2.zero;
            distanceJoint.maxDistanceOnly = true; 
        }
        scriptMovimiento = GetComponent<movimiento>();
        cam = Camera.main;
        CrearIndicadores();
    }

    
    void Update()
    {
        if (scriptMovimiento != null && scriptMovimiento.IsGrounded()){
            puedeDisparar = true;
        }
        if (distanceJoint != null && distanceJoint.enabled){
            Vector2 posicionActual = transform.position;
            Vector2 direccionAlAnclaje = puntoDeAnclaje - posicionActual;
            float distancia = direccionAlAnclaje.magnitude;
            float distanciaRaycast = distancia - margenCorteObstaculo;
            bool hayObstaculo = false;
            if (distanciaRaycast > 0.05f){
                RaycastHit2D hitObstaculo = Physics2D.Raycast(posicionActual, direccionAlAnclaje.normalized, distanciaRaycast, capasObstaculos);
                hayObstaculo = hitObstaculo.collider != null;
            }

            if (hayObstaculo)
            {
                if (!enAvisoCorte)
                {
                    enAvisoCorte = true;
                    if(AlIniciarAvisoCorte != null){
                        AlIniciarAvisoCorte.Invoke();
                    }
                }
                contadorObstruccion += Time.deltaTime;
                if (contadorObstruccion >= tiempoGraciaCorte)
                {
                    SoltarEnganche(true); // true = rota por obstáculo
                }
            }
            else
            {
                enAvisoCorte = false;
                contadorObstruccion = 0f;
                GestionarLongitudCuerda();
            }
        }
        if (Input.GetMouseButtonDown(0)){
            IntentarEnganche();
        }
        else if (Input.GetMouseButtonUp(0) && enganchado){
            SoltarEnganche(false);
        }

        ActualizarIndicador();
    }

    private void GestionarLongitudCuerda()
    {
        bool cuerdaModificada = false;
        float direccion = 0f;

        if (testClimbUpInput || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))
        {
            float nuevaDistancia = Mathf.Max(distanciaMinima, distanceJoint.distance - velocidadRecoger * Time.deltaTime);
            if (!Mathf.Approximately(nuevaDistancia, distanceJoint.distance))
            {
                distanceJoint.distance = nuevaDistancia;
                cuerdaModificada = true;
                direccion = 1f;
            }
        }
        else if (testClimbDownInput || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
        {
            if (distanceJoint.distance < longitudMaximaCuerda)
            {
                distanceJoint.distance = Mathf.Min(longitudMaximaCuerda, distanceJoint.distance + velocidadRecoger * Time.deltaTime);
                cuerdaModificada = true;
                direccion = -1f;
            }
        }

        if (cuerdaModificada)
        {
            if (telarana != null)
            {
                telarana.SincronizarLongitudVisual(distanceJoint.distance);
            }
            if (AlCambiarLongitudCuerda != null)
            {
                AlCambiarLongitudCuerda.Invoke(direccion);
            }
        }
    }

    private Vector2 ObtenerPosicionRaton()
    {
        if (testMode) return testMousePosition;

        if (cam == null){
            cam = Camera.main;
        }
        return cam.ScreenToWorldPoint(Input.mousePosition);
    }

    //Ayuda de aim para el jugador.
    private bool BuscarObjetivo(Vector2 origen, Vector2 posicionRaton, out Vector2 punto)
    {
        punto = Vector2.zero;
        LayerMask mascaraVision = capasEnganchables | capasObstaculos;
  
        if (radioAsistencia > 0f){
            Collider2D[] cercanos = Physics2D.OverlapCircleAll(posicionRaton, radioAsistencia, capasEnganchables);
            float mejorDistRaton = float.MaxValue;
            bool encontrado = false;

            foreach (Collider2D col in cercanos){

                if (col.gameObject == gameObject) continue;

                Vector2 candidato = col.ClosestPoint(posicionRaton);
                Vector2 haciaCandidato = candidato - origen;
                float dist = haciaCandidato.magnitude;
                if (dist > distanciaMax || dist < 0.01f){
                    continue;
                }

                float distRaton = (candidato - posicionRaton).sqrMagnitude;
                if (distRaton >= mejorDistRaton){
                    continue;
                }

                // Comprobar línea de visión
                RaycastHit2D hit = Physics2D.Raycast(origen, haciaCandidato / dist, dist + 0.1f, mascaraVision);
                if (hit.collider == col){
                    mejorDistRaton = distRaton;
                    punto = hit.point;
                    encontrado = true;
                }
            }

            if (encontrado){
                return true;
            }
        }


        Vector2 direccion = posicionRaton - origen;
        if (direccion.sqrMagnitude < 0.0001f){
            return false;
        }
        RaycastHit2D directo = Physics2D.Raycast(origen, direccion.normalized, distanciaMax, mascaraVision);
        if (directo.collider != null){
            bool esEnganchable = ((1 << directo.collider.gameObject.layer) & capasEnganchables) != 0;
            if (esEnganchable){
                punto = directo.point;
                return true;
            }
        }
        return false;
    }


    private void CrearIndicadores()
    {
        Material mat = materialIndicador;
        if (mat == null){
            mat = new Material(Shader.Find("Sprites/Default"));
        }

        mira = CrearLinea("IndicadorMira", SegmentosMira, true, mat);
        mira.enabled = false;
    }

    private LineRenderer CrearLinea(string nombre, int puntos, bool cerrada, Material mat)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(transform, false);

        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.loop = cerrada;
        lr.positionCount = puntos;
        lr.startWidth = grosorLinea;
        lr.endWidth = grosorLinea;
        lr.sharedMaterial = mat;
        lr.sortingOrder = sortingOrder;
        return lr;
    }

    private void ActualizarIndicador()
    {
        bool visible = telaranaDesbloqueada && mostrarIndicador && !enganchado;
        mira.enabled = visible;
        if (!visible){
            return;
        }

        Vector2 origen = transform.position;
        Vector2 posicionRaton = ObtenerPosicionRaton();

        bool hayObjetivo = BuscarObjetivo(origen, posicionRaton, out Vector2 punto);

        Vector2 destino = hayObjetivo
            ? punto
            : origen + Vector2.ClampMagnitude(posicionRaton - origen, distanciaMax);

        Color color = !puedeDisparar ? colorNoDisponible
                    : hayObjetivo ? colorValido
                    : colorInvalido;


        // Criculo impacto
        float radio = hayObjetivo ? radioMira : radioMira * 0.6f;
        mira.startColor = color;
        mira.endColor = color;
        for (int i = 0; i < SegmentosMira; i++){
            float angulo = (i / (float)SegmentosMira) * Mathf.PI * 2f;
            Vector2 p = destino + new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo)) * radio;
            mira.SetPosition(i, p);
        }
    }


    public void IntentarEnganche()
    {
        if (!telaranaDesbloqueada || !puedeDisparar){
            return;
        }

        Vector2 posicionRaton = ObtenerPosicionRaton();
        Vector2 posicionActual = transform.position;

        if (BuscarObjetivo(posicionActual, posicionRaton, out Vector2 punto)){
            puntoDeAnclaje = punto;
            puedeDisparar = false;
            enganchado = true;
            if (telarana != null)
            {
                telarana.DispararAnimacion(puntoDeAnclaje, posicionActual, ConectarFisicas);
            }
            if(AlLanzar != null){
                AlLanzar.Invoke();
            }
        }
    }

    //Activador de las fisicas de la telarana.
    private void ConectarFisicas()
    {
       if (distanceJoint != null)
        {
            distanceJoint.autoConfigureConnectedAnchor = false;
            distanceJoint.autoConfigureDistance = false;
            distanceJoint.connectedBody = null;
            distanceJoint.anchor = Vector2.zero;
            distanceJoint.connectedAnchor = puntoDeAnclaje;
            distanceJoint.distance = Vector2.Distance(transform.position, puntoDeAnclaje);
            distanceJoint.maxDistanceOnly = true;
            distanceJoint.enabled = true;
           
            distanceJoint.distance = Vector2.Distance(transform.position, puntoDeAnclaje);

            distanceJoint.maxDistanceOnly = true;
        }
        if(AlConectarFisicas != null){
            AlConectarFisicas.Invoke();
        }
    }

    private void SoltarEnganche(bool porObstaculo = false)
    {
        if(!enganchado){
            return;
        }
        enganchado = false;
        enAvisoCorte = false;
        contadorObstruccion = 0f;
        if(telarana!=null)
        {
            telarana.Cortar();
        }        
        if (distanceJoint != null){
            distanceJoint.enabled = false;
        }
        puedeDisparar = true;
        if (porObstaculo)
        {
            if(AlRomperPorObstaculo != null)
            {
                AlRomperPorObstaculo.Invoke();
            }
        }
        else
        {
            if(AlSoltarNormal != null)
            {
                AlSoltarNormal.Invoke();
            }
        }

        if(AlSoltar != null){
            AlSoltar.Invoke();
        }
    }

    private void OnDrawGizmosSelected()
    {
        // Muestra el radio de asistencia alrededor del ratón al ejecutar con el objeto seleccionado
        if (Application.isPlaying && cam != null){
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(ObtenerPosicionRaton(), radioAsistencia);
        }
    }
}