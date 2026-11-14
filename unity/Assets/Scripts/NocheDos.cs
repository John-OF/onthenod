using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Entre la Noche 1 y la Noche 2, y el comienzo de la Noche 2 (sección 5: entre noches, Elías
/// despierta en el 4B y escribe en su cuaderno). La puerta de entrada (PuertaDeEntrada) llama a
/// Abrir dos veces, con la pantalla a oscuras:
///   1. Al final de la Noche 1: la puerta abierta, el pasillo vacío («No hay nadie.») y corte a
///      negro. Sobre el negro, lo que Elías escribe en el cuaderno («Día 2. No consumí.», o
///      «Día 0.» si consumió) y se guarda la partida. Elías despierta sentado en el colchón del
///      dormitorio, con la puerta de entrada cerrada. Un rato después, Doña Carmen toca suave y
///      deja el plato (6.10); por la mirilla no hay nadie.
///   2. Al abrir otra vez: la puerta queda abierta (el 4B sigue siendo el refugio) y Elías queda
///      en el umbral, mirando el pasillo hacia el elevador. Es la vuelta 0; desde ahí, las vueltas
///      las lleva VueltasDelPasillo.
/// Va en un objeto de la escena.
/// </summary>
public class NocheDos : MonoBehaviour
{
    public Elias elias;
    [Tooltip("La puerta de entrada del 4B (el objeto con el origen en la bisagra).")]
    public Transform puerta4B;
    [Tooltip("La mirilla de esa puerta: con la puerta abierta ya no se usa.")]
    public MirillaInteractiva mirilla;
    [Tooltip("Los golpes en la puerta: los de la Noche 1 y los de Doña Carmen.")]
    public GolpesEnLaPuerta golpes;
    public Pensamientos pensamientos;
    [Tooltip("El plato que Doña Carmen deja frente a la puerta (6.10): aparece cuando toca.")]
    public GameObject plato;

    [Header("Al abrir la puerta")]
    [Tooltip("Dónde quedan los ojos de Elías, en coordenadas de Blender: en la puerta del 4B, del lado del pasillo.")]
    public Vector3 ojos = new Vector3(3.45f, -0.45f, 1.6f);
    [Tooltip("Hacia dónde mira, en coordenadas de Blender: el pasillo largo, hacia el elevador.")]
    public Vector3 mira = new Vector3(12f, -1.25f, 1.4f);
    [Tooltip("Cuánto queda abierta la puerta del 4B, en grados (se abre hacia adentro).")]
    public float apertura = 100f;
    [Tooltip("Segundos a oscuras antes de que aclare.")]
    public float aOscuras = 0.8f;
    [Tooltip("Segundos que tarda en aclarar.")]
    public float aclarar = 2.5f;
    [Tooltip("Lo que piensa Elías al ver el pasillo vacío, al final de la Noche 1.")]
    public string pensamiento = "No hay nadie.";
    [Tooltip("Cuántos segundos mira el pasillo vacío antes del corte a negro que termina la Noche 1.")]
    public float mirarPasillo = 4f;

    [Header("Entre noches")]
    public Abstinencia abstinencia;
    [Tooltip("La raíz del 4B: las pistas de los clips están en sus coordenadas.")]
    public Transform espacio;
    [Tooltip("Cuántos segundos queda en pantalla lo que escribe en el cuaderno.")]
    public float leer = 3f;
    [Tooltip("La abstinencia al despertar, como mínimo (6.2: si no consume, sube hasta la Noche 2 o 3).")]
    public float abstinenciaAlDespertar = 50f;
    [Tooltip("Dónde despierta, en coordenadas de Blender: la cabeza, sentado en el colchón del dormitorio.")]
    public Vector3 despierta = new Vector3(1.15f, 6.4f, 1.03f);
    [Tooltip("La altura de arriba del colchón (Blender): ahí quedan los pies al levantarse.")]
    public float colchon = 0.18f;
    [Tooltip("Hacia dónde mira al despertar, en grados alrededor del eje vertical de Blender (0 mira hacia +Y): " +
             "-125, hacia la puerta del dormitorio.")]
    public float giro = -125f;

    [Header("La mañana: toca Doña Carmen")]
    [Tooltip("Segundos desde que se levanta hasta que tocan.")]
    public float esperaGolpes = 12f;
    [Tooltip("golpes_carmen: dos golpes suaves.")]
    public AudioClip golpesSuaves;
    [Tooltip("Cuántas veces toca, como mucho.")]
    public int tandas = 4;
    [Tooltip("Segundos entre una vez y la siguiente.")]
    public float entreGolpes = 9f;

    /// <summary>Si Elías ya salió al pasillo en la Noche 2: empiezan las vueltas.</summary>
    public bool Empezo { get; private set; }

    /// <summary>Si ya terminó la Noche 1: Elías despertó en el colchón.</summary>
    public bool Desperto { get; private set; }

    const string ClipDespertar = "mirar_manos"; // el mismo despertar de la Noche 1

    Quaternion cerrada;
    bool guardoCerrada;

    /// <summary>
    /// Lo que pasa al abrir la puerta de entrada. Corre con la pantalla a oscuras, dentro del uso
    /// de la puerta (Elías no responde). Al terminar, Elías queda donde quedó la cámara.
    /// </summary>
    public IEnumerator Abrir() => Desperto ? SalirAlPasillo() : FinDeLaNocheUno();

    IEnumerator FinDeLaNocheUno()
    {
        if (golpes != null)
            golpes.Terminar(); // se van los pies de abajo de la puerta
        yield return AbrirYMirar();
        if (pensamientos != null && !string.IsNullOrEmpty(pensamiento))
            pensamientos.Pensar(pensamiento, aunqueEsteOcupado: true);
        yield return new WaitForSeconds(mirarPasillo);
        yield return Fundido.A(1f, 1.2f);

        // Entre noches, a oscuras: la puerta vuelve a estar cerrada, es otro día y Elías escribe.
        puerta4B.rotation = cerrada;
        bool consumio = Partida.DiasLimpio == 0;
        Partida.EmpezarNoche(2);
        if (abstinencia != null)
            abstinencia.EntreNoches(abstinenciaAlDespertar);
        string texto = consumio ? "Día 0." : CuadernoInteractivo.LoQueEscribe();
        try
        {
            Guardado.Escribir(abstinencia);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            texto = "No se pudo guardar la partida.";
        }
        yield return new WaitForSeconds(1f);
        int turno = TextoPS1.Escribir(texto);
        yield return TextoPS1.A(1f, 1f, turno);
        yield return new WaitForSeconds(leer);
        yield return TextoPS1.A(0f, 1f, turno);
        yield return new WaitForSeconds(1f);

        // Despierta sentado en el colchón, se mira las manos y se levanta.
        Desperto = true;
        var cuerpo = elias.GetComponent<CharacterController>();
        cuerpo.enabled = false;
        elias.transform.position = espacio.TransformPoint(EscenaBlender.DeBlender(new[] { despierta.x, despierta.y, colchon }));
        cuerpo.enabled = true;
        StartCoroutine(Fundido.A(0f, 3f));
        yield return elias.Despertar(ClipDespertar, espacio, reubicar: AlColchon());
        StartCoroutine(Manana());
    }

    /// <summary>Lleva el despertar de la Noche 1 (en el suelo de la sala) al colchón: de cabeza a cabeza, girado.</summary>
    Matrix4x4 AlColchon()
    {
        var delClip = elias.CabezaAlEmpezar(ClipDespertar).GetPosition();
        var aqui = EscenaBlender.DeBlender(new[] { despierta.x, despierta.y, despierta.z });
        // Un giro de Blender alrededor de Z es uno de Unity alrededor de Y con el signo cambiado.
        return Matrix4x4.Translate(aqui) * Matrix4x4.Rotate(Quaternion.Euler(0f, -giro, 0f)) * Matrix4x4.Translate(-delClip);
    }

    /// <summary>Un rato después de despertar, Doña Carmen toca suave y deja el plato. Desde ahí la puerta abre.</summary>
    IEnumerator Manana()
    {
        yield return new WaitForSeconds(esperaGolpes);
        if (Empezo)
            yield break;
        if (plato != null)
            plato.SetActive(true);
        golpes.TocarSuave(golpesSuaves, tandas, entreGolpes);
    }

    IEnumerator SalirAlPasillo()
    {
        Empezo = true;
        if (golpes != null)
            golpes.Terminar();
        if (mirilla != null)
            mirilla.enabled = false;
        if (plato != null)
            plato.SetActive(true);
        yield return AbrirYMirar();
    }

    /// <summary>
    /// La puerta del 4B vuelve a estar cerrada (en la vuelta 5 no abre: sección 5). Elías no está
    /// cerca: la vuelta empieza mientras baja por la escalera.
    /// </summary>
    public void CerrarPuerta()
    {
        if (guardoCerrada)
            puerta4B.rotation = cerrada;
    }

    /// <summary>La puerta abierta y Elías en el umbral, mirando el pasillo; la imagen aclara.</summary>
    IEnumerator AbrirYMirar()
    {
        if (!guardoCerrada)
        {
            cerrada = puerta4B.rotation;
            guardoCerrada = true;
        }
        // Se abre hacia adentro: en Blender, un giro positivo alrededor de Z; en Unity, negativo alrededor de Y.
        puerta4B.rotation = Quaternion.AngleAxis(-apertura, Vector3.up) * cerrada;
        elias.brazos.Reposo(); // la mano soltó la perilla

        var p = EscenaBlender.DeBlender(new[] { ojos.x, ojos.y, ojos.z });
        var m = EscenaBlender.DeBlender(new[] { mira.x, mira.y, mira.z });
        elias.camara.SetPositionAndRotation(p, Quaternion.LookRotation(m - p, Vector3.up));

        yield return new WaitForSeconds(aOscuras);
        yield return Fundido.A(0f, aclarar);
    }
}
