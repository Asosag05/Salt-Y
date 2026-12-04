using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class MovimientoTest
{
    private GameObject player;
    private GameObject ground;
    private movimiento movimientoScript;
    private Rigidbody2D rb;
    private DistanceJoint2D distanceJoint;
    
    [SetUp]
    public void Setup()
    {
        //Creamos suelo
        ground = new GameObject("Ground");
        ground.transform.position = new Vector3(0, -2f, 0);
        BoxCollider2D groundCollider = ground.AddComponent<BoxCollider2D>();
        groundCollider.size = new Vector2(20f, 1f);

        //Creamos layer Ground 
        int groundLayerID = LayerMask.NameToLayer("Ground");
        if (groundLayerID == -1)
        {
            groundLayerID = 0;
        }

        ground.layer = groundLayerID;

        //Jugador
        player = new GameObject("Player");
        player.layer = LayerMask.NameToLayer("Ignore Raycast");
        player.transform.position = new Vector3(0, 0, 0);
        rb= player.AddComponent<Rigidbody2D>();
        rb.gravityScale = 6f;
        BoxCollider2D playerCollider = player.AddComponent<BoxCollider2D>();
        playerCollider.size = new Vector2(1f, 1f);

        distanceJoint = player.AddComponent<DistanceJoint2D>();
        distanceJoint.enabled = false;

        //Script de testeo
        movimientoScript = player.AddComponent<movimiento>();
        movimientoScript.groundLayer = LayerMask.GetMask(LayerMask.LayerToName(groundLayerID));
    }

    [TearDown]
    public void Teardown()
    {
        //Destruye los objetos para que cada test empiece de 0
        Object.Destroy(player);
        Object.Destroy(ground);
    }

    //QA01: Test para verificar que el jugador se desplaza al mantener presionado el botón de movimiento
    [UnityTest]
    public IEnumerator QA01_Movimiento_MantenerBoton_DesplazaObjeto()
    {
        Vector2 initialPosition = player.transform.position;
        movimientoScript.testHorizontalInput = 1f; // Simula mantener presionado el botón de movimiento hacia la derecha
        yield return new WaitForSeconds(1f); // Espera 1 segundo
        
        Assert.Greater(player.transform.position.x, initialPosition.x, "El jugador no se ha desplazado hacia la derecha al mantener presionado el botón de movimiento.");
    }

    //QA02: Test para verificar que el salto se corta al soltar el botón de salto
    [UnityTest]
    public IEnumerator QA02_Salto_CortarSalto_ReduceAlturaMaxima()
    {
        // Colocamos al jugador directamente sobre el suelo
        player.transform.position = new Vector3(0, -1f, 0);
        rb.linearVelocity = Vector2.zero;
        yield return new WaitForFixedUpdate();

        // Salto alto (sin soltar el botón)
        movimientoScript.testJumpInputDown = true;
        yield return null;
        movimientoScript.testJumpInputDown = false;
        yield return new WaitForFixedUpdate();

        yield return new WaitForSeconds(0.25f); // Altura alcanzada sin cortar el salto
        float maxJump = player.transform.position.y;

        // Reseteamos al jugador sobre el suelo para el segundo salto
        player.transform.position = new Vector3(0, -1f, 0);
        rb.linearVelocity = Vector2.zero;
        yield return new WaitForFixedUpdate();

        // Salto corto
        movimientoScript.testJumpInputDown = true;
        yield return null;
        movimientoScript.testJumpInputDown = false;
        yield return new WaitForFixedUpdate();

        yield return new WaitForSeconds(0.05f); // Cortamos el salto pronto
        movimientoScript.testJumpInputUp = true;
        yield return null;
        movimientoScript.testJumpInputUp = false;

        // Esperamos el resto del tiempo hasta igualar los 0.25s totales
        yield return new WaitForSeconds(0.20f);
        float notMaxJump = player.transform.position.y;

        // Assert: El salto cortado debe quedar claramente por debajo del salto completo
        Assert.Less(notMaxJump, maxJump, "El multiplicador de corte de salto no funcionó. El salto no fue más bajo al soltar el botón antes de alcanzar la altura máxima.");
    }

    //QA04: Test para verificar que el jugador acumula inercia al balancearse en la telaraña
    [UnityTest]
    public IEnumerator QA04_Inercia_BalancearseEnTelarana_AceleraJugador()
    {
        // Elevamos al jugador y lo colgamos del techo
        player.transform.position = new Vector3(0, 0, 0);
        rb.linearVelocity = new Vector2(0, 0);

        // Configuramos la cuerda
        distanceJoint.connectedAnchor = new Vector2(0, 5f);
        distanceJoint.distance = 5f;
        distanceJoint.enabled = true;

        // Simulamos input a la derecha mientras está colgado
        movimientoScript.testHorizontalInput = 1f;

        // Esperamos a que el jugador se balancee y acumule inercia
        yield return new WaitForSeconds(0.5f);

        // Assert: La velocidad horizontal debe ser mayor a 0, confirmando el impulso
        Assert.Greater(rb.linearVelocity.x, 0.5f, "El jugador no acumuló inercia al balancearse en la telaraña.");
    }

    // QA07: Verificar que Dirección + Clic Derecho ejecuta el dash y anula la gravedad
    [UnityTest]
    public IEnumerator QA07_Dash_DireccionYClickDerecho_ImpulsaJugador()
    {
        player.transform.position = new Vector3(0, -1f, 0);
        yield return new WaitForSeconds(0.1f);

        // Simulamos mantener derecha y pulsar clic derecho
        movimientoScript.testHorizontalInput = 1f;
        movimientoScript.testDashInputDown = true;
        yield return new WaitForFixedUpdate();
        movimientoScript.testDashInputDown = false;

        // Assert: La velocidad horizontal debe superar con creces maxSpeed (7f) y acercarse a dashSpeed (18f)
        Assert.Greater(rb.linearVelocity.x, 15f, "El jugador no alcanzó la velocidad de dash al pulsar dirección + clic derecho.");
        Assert.AreEqual(0f, rb.gravityScale, "La gravedad no se anuló durante la ejecución del dash.");
    }

    // QA08: Verificar que el dash no se puede activar mientras el jugador está enganchado
    [UnityTest]
    public IEnumerator QA08_Dash_EnganchadoATelarana_BloqueaDash()
    {
        // Suspendemos al jugador en el aire y activamos el enganche
        player.transform.position = new Vector3(0, 0, 0);
        rb.linearVelocity = new Vector2(0, 0);
        distanceJoint.connectedAnchor = new Vector2(0, 5f);
        distanceJoint.distance = 5f;
        distanceJoint.enabled = true;

        // Intentamos hacer dash hacia la derecha
        movimientoScript.testHorizontalInput = 1f;
        movimientoScript.testDashInputDown = true;
        yield return new WaitForFixedUpdate();
        movimientoScript.testDashInputDown = false;

        // Assert: La velocidad no debe dispararse a dashSpeed (solo debe actuar la fuerza normal de balanceo)
        Assert.Less(rb.linearVelocity.x, 5f, "El jugador ejecutó un dash estando enganchado a la telaraña.");
    }

    // QA09: Verificar que solo se puede hacer 1 dash en el aire hasta tocar el suelo
    [UnityTest]
    public IEnumerator QA09_Dash_EnElAire_SoloPermiteUnUso()
    {
        // Elevamos al jugador muy alto y anulamos gravedad base para probar dos dashes seguidos en el aire
        player.transform.position = new Vector3(0, 1000f, 0);
        rb.gravityScale = 0f;
        yield return new WaitForFixedUpdate();

        // Primer dash aéreo (debe funcionar)
        movimientoScript.testHorizontalInput = 1f;
        movimientoScript.testDashInputDown = true;
        yield return new WaitForFixedUpdate();
        movimientoScript.testDashInputDown = false;

        Assert.Greater(rb.linearVelocity.x, 15f, "El primer dash en el aire debería haberse ejecutado.");

        // Esperamos a que termine el dash (0.15s) y pase el cooldown completo (0.8s) sin tocar el suelo
        movimientoScript.testHorizontalInput = 0f;
        yield return new WaitForSeconds(1.0f);
        rb.linearVelocity = new Vector2(0, 0);

        // Segundo intento de dash aéreo (debe fallar porque canAirDash es false)
        movimientoScript.testHorizontalInput = 1f;
        movimientoScript.testDashInputDown = true;
        yield return new WaitForFixedUpdate();
        movimientoScript.testDashInputDown = false;

        Assert.Less(rb.linearVelocity.x, 5f, "El jugador pudo hacer un segundo dash en el aire sin haber tocado el suelo.");
    }
}