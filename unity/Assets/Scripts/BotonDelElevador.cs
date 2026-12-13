using System.Collections;
using UnityEngine;

/// <summary>
/// Un botón de la botonera de la cabina del elevador (vuelta 5 de la Noche 2): del 6 al 1, PB y la
/// N, la tierra de Nod (sección 3.4). Elías lo aprieta con el índice izquierdo (el clip
/// apretar_&lt;rótulo&gt; de los brazos). Solo responde la N, y solo cuando Tomás ya se fue: la
/// cabina baja (BajadaDelElevador). Los demás no hacen nada.
///
/// Va en cada botón (cabina_boton_0 a cabina_boton_7 del pasillo). Son tan chicos que el
/// importador no les pone colisión: la pone este componente, un poco más grande que el botón,
/// para que la mirada lo encuentre.
/// </summary>
public class BotonDelElevador : Interactuable
{
    public BajadaDelElevador bajada;
    [Tooltip("La raíz del pasillo (el FBX): las pistas del clip están en sus coordenadas de Blender.")]
    public Transform espacio;
    [Tooltip("Lo que dice el botón: del 6 al 1, PB o N. El clip de los brazos es apretar_<rótulo>.")]
    public string rotulo;
    [Tooltip("En qué segundo del clip el índice toca el botón.")]
    public float toca = 0.7f;

    /// <summary>Si es el botón que baja a Nod.</summary>
    public bool EsLaN => rotulo == "N";

    string Clip => "apretar_" + rotulo;

    void Awake()
    {
        if (GetComponent<Collider>() != null || !TryGetComponent<MeshFilter>(out var malla) || malla.sharedMesh == null)
            return;
        var caja = gameObject.AddComponent<BoxCollider>();
        caja.center = malla.sharedMesh.bounds.center;
        caja.size = malla.sharedMesh.bounds.size + new Vector3(0.015f, 0.015f, 0.015f);
    }

    public override bool PuedeUsar(Elias elias) =>
        bajada != null && bajada.SePuedeApretar && elias.LlegaAlInicio(Clip, espacio, transform);

    public override IEnumerator Usar(Elias elias)
    {
        bool toco = false;
        yield return elias.Reproducir(Clip, espacio, true, t =>
        {
            if (toco || t < toca)
                return;
            toco = true;
            bajada.Apretado(this);
        });
        if (!toco)
            bajada.Apretado(this);
    }
}
