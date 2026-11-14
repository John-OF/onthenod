using System.Collections;
using UnityEngine;

/// <summary>
/// Un escondite de la vuelta 5 (6.7): el ropero del 4C o el cuarto de limpieza del tramo corto.
/// Desde afuera, Elías abre la puerta, se mete y la cierra desde adentro (clipEntrar); adentro
/// puede mirar, pero no camina (Elias.quieto), y Tomás no lo ve, salvo que lo haya visto meterse
/// (TomasEnElPasillo). Para salir, se vuelve a usar la puerta (clipSalir): Elías sale y la puerta
/// vuelve sola a como estaba.
///
/// Los clips mueven la puerta con su propia pista (en el JSON de los brazos se llama como la
/// puerta). Va en la puerta (el objeto con el origen en la bisagra). Si es de celosía, se le pone
/// una caja que la cubre, para que la mirada de Elías no pase entre las tablillas.
/// </summary>
public class Escondite : Interactuable
{
    [Tooltip("La raíz del escenario de Blender (el pasillo): las pistas de los clips están en sus coordenadas.")]
    public Transform espacio;
    public string clipEntrar = "esconderse_ropero";
    public string clipSalir = "salir_ropero";
    [Tooltip("Ponerle una caja que la cubre entera (la puerta de celosía del cuarto de limpieza).")]
    public bool cubrir;

    /// <summary>Si Elías está adentro, escondido.</summary>
    public bool Ocupado { get; private set; }

    /// <summary>Si Elías está escondido en algún escondite (ya adentro, con la puerta cerrada).</summary>
    public static bool AlguienEscondido { get; private set; }

    /// <summary>El escondite que Elías está usando (entrando, adentro o saliendo), o null.</summary>
    public static Escondite Usado { get; private set; }

    Elias quien;
    Vector3 posicionEnReposo;
    Quaternion giroEnReposo;

    // Por si el editor no recarga el código al darle a Play: que no quede escondido de la vez anterior
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void AlEmpezar()
    {
        AlguienEscondido = false;
        Usado = null;
    }

    void Awake()
    {
        // Para que su colisión se mueva con ella
        if (!TryGetComponent<Rigidbody>(out var cuerpo))
            cuerpo = gameObject.AddComponent<Rigidbody>();
        cuerpo.isKinematic = true;
        if (cubrir && TryGetComponent<MeshFilter>(out var malla) && malla.sharedMesh != null)
        {
            var caja = gameObject.AddComponent<BoxCollider>();
            caja.center = malla.sharedMesh.bounds.center;
            caja.size = malla.sharedMesh.bounds.size;
        }
        posicionEnReposo = transform.localPosition;
        giroEnReposo = transform.localRotation;
    }

    void OnDisable()
    {
        if (Usado == this)
            Soltar();
    }

    public override bool PuedeUsar(Elias elias) => Ocupado || (Usado == null && elias.LlegaAlInicio(clipEntrar, espacio, transform));

    public override IEnumerator Usar(Elias elias)
    {
        quien = elias;
        Usado = this;
        if (!Ocupado)
        {
            yield return elias.Reproducir(clipEntrar, espacio, true, new Elias.OpcionesClip(), (name, transform));
            Ocupado = AlguienEscondido = true;
            elias.quieto = true;
            yield break;
        }
        // Al empezar a salir ya se lo ve: la puerta se abre
        Ocupado = AlguienEscondido = false;
        yield return elias.Reproducir(clipSalir, espacio, true, new Elias.OpcionesClip(), (name, transform));
        Soltar();
    }

    void Soltar()
    {
        Ocupado = AlguienEscondido = false;
        if (quien != null)
            quien.quieto = false;
        quien = null;
        if (Usado == this)
            Usado = null;
    }

    /// <summary>
    /// Lo sacan de golpe (Tomás lo atrapó): deja de estar escondido y la puerta vuelve a como
    /// estaba, aunque el clip la haya dejado a mitad de camino.
    /// </summary>
    public static void Nadie()
    {
        foreach (var e in FindObjectsByType<Escondite>(FindObjectsSortMode.None))
        {
            if (e.quien != null || e.Ocupado)
                e.Soltar();
            e.transform.SetLocalPositionAndRotation(e.posicionEnReposo, e.giroEnReposo);
        }
        AlguienEscondido = false;
        Usado = null;
    }
}
