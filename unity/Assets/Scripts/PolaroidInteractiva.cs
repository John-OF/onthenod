using System.Collections;
using UnityEngine;

/// <summary>
/// La Polaroid de Tomás en la repisa del teléfono público (Noche 2, vuelta 3; 6.4). Elías la
/// toma por arriba con la derecha, la mira (es la de Tomás) y la guarda: el clip tomar_polaroid.
/// Desde ahí la tiene CamaraPolaroid, que la saca de la repisa (la vuelta siguiente ya no la
/// muestra) y la usa en la mano cada vez que saca una foto.
///
/// Va en la Polaroid del pasillo (Vuelta3/Polaroid). No tiene colisión (es chica): se le pone una
/// caja que la cubre, para que la mirada de Elías la encuentre. Elías no choca con ella.
/// </summary>
public class PolaroidInteractiva : Interactuable
{
    [Tooltip("La raíz del escenario de Blender (el pasillo, en las mismas coordenadas que el 4B).")]
    public Transform espacio;
    public CamaraPolaroid camara;
    public Pensamientos pensamientos;
    [Tooltip("Lo que piensa al tenerla en la mano (en la correa, Tomás escribió «Si no hay foto, no pasó»).")]
    public string pensamiento = "«Si no hay foto, no pasó.» Lo escribió Tomás.";
    [Tooltip("Cuánto más grande que la cámara es la caja que la mirada tiene que tocar, en metros.")]
    public float margen = 0.03f;

    const string Clip = "tomar_polaroid";
    const string Pista = "Polaroid"; // su pista en el JSON de los brazos

    public bool Tomada { get; private set; }

    void Awake()
    {
        if (GetComponent<Collider>() == null && TryGetComponent<MeshFilter>(out var malla) && malla.sharedMesh != null)
        {
            var caja = gameObject.AddComponent<BoxCollider>();
            caja.center = malla.sharedMesh.bounds.center;
            caja.size = malla.sharedMesh.bounds.size + Vector3.one * (2f * margen);
        }
    }

    void Start()
    {
        var cuerpo = camara != null ? camara.elias.GetComponent<CharacterController>() : null;
        if (cuerpo != null)
            foreach (var colision in GetComponentsInChildren<Collider>())
                Physics.IgnoreCollision(cuerpo, colision);
    }

    public override bool PuedeUsar(Elias elias) => !Tomada && elias.LlegaAlInicio(Clip, espacio, transform);

    public override IEnumerator Usar(Elias elias)
    {
        // Dónde está en la repisa: desde ahí se cuentan las pistas de la cámara en los otros clips
        var enLaRepisa = transform.localToWorldMatrix;
        bool penso = false;
        yield return elias.Reproducir(Clip, espacio, true, t =>
        {
            if (!penso && t >= 2.3f && pensamientos != null) // ya la tiene frente a la cara
            {
                penso = true;
                pensamientos.Pensar(pensamiento, aunqueEsteOcupado: true);
            }
        }, (Pista, transform));
        Tomada = true;
        Partida.TomoLaCamara();
        camara.Guardar(transform, enLaRepisa);
    }
}
