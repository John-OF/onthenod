using System.Collections;
using UnityEngine;

/// <summary>
/// Una puerta que Elías abre con un clip de sus brazos: abrir_puerta (agarra la perilla, la gira
/// y empuja; para una puerta cerrada) o empujar_puerta (apoya la mano en la perilla y empuja;
/// para una entreabierta). Después queda abierta. Va en la puerta (el objeto con el origen en la
/// bisagra).
///
/// Los dos clips se hicieron con la puerta del dormitorio del 4B, desde el pasillo: desde el
/// dormitorio no se puede abrir (Elias.LlegaAlInicio). Para otra puerta (las del pasillo del 4º
/// piso), el clip se lleva a esta: la bisagra del clip a la de esta, girada lo que diga giro. Sirve
/// si la puerta es como la del dormitorio: se abre empujando, con la bisagra a la derecha de Elías
/// y la perilla a 69 cm de la bisagra (PERILLA_CLIP en pasillo_piso4.py). Esas solo se abren desde
/// ese lado.
/// </summary>
public class PuertaInteractiva : Interactuable
{
    [Tooltip("La raíz del escenario de Blender (el 4B): las pistas del clip están en sus coordenadas.")]
    public Transform espacio;
    public string clip = "abrir_puerta";
    public bool abierta;

    [Header("Otra puerta con el clip de la del dormitorio")]
    [Tooltip("La pista de la puerta en el clip (puerta_dormitorio). Vacío: la de este objeto, que es la del clip.")]
    public string pista;
    [Tooltip("Cuánto se gira la puerta del clip alrededor del eje vertical de Blender, en grados, para que quede " +
             "como esta: 90 si la del dormitorio cierra hacia -Y y esta hacia +X.")]
    public float giro;

    [Tooltip("Ponerle una caja que la cubre entera: en una puerta de celosía, la mirada de Elías pasa entre las tablillas.")]
    public bool cubrir;

    [Header("Se cierra sola")]
    [Tooltip("Tiene brazo cierrapuertas (las de las escaleras): cuando Elías se aleja, se cierra sola y se puede " +
             "volver a abrir. Así cada vuelta de la Noche 2 empieza con las puertas cerradas.")]
    public bool seCierraSola;
    [Tooltip("Cuando Elías está más lejos que esto (en metros, sin contar la altura) de la bisagra, empieza a cerrarse.")]
    public float cerrarDesde = 1.6f;
    [Tooltip("Segundos que espera antes de empezar a cerrarse.")]
    public float esperaParaCerrarse = 0.6f;
    [Tooltip("Segundos que tarda en cerrarse.")]
    public float tardaEnCerrarse = 2.2f;
    [Tooltip("puerta_escalera_cierra: el soplido del brazo, el golpe contra el marco (a los 0,5 s) y el pestillo.")]
    public AudioClip sonidoAlCerrarse;

    /// <summary>Segundo del sonido en que la hoja golpea el marco (ver audio/scripts/sonidos.py).</summary>
    const float GolpeDelSonido = 0.5f;

    bool Llevada => !string.IsNullOrEmpty(pista);

    Quaternion cerrada;
    AudioSource parlante;

    void Awake()
    {
        // Para que su colisión se mueva con ella al abrirse.
        if (!TryGetComponent<Rigidbody>(out var cuerpo))
            cuerpo = gameObject.AddComponent<Rigidbody>();
        cuerpo.isKinematic = true;
        if (cubrir && TryGetComponent<MeshFilter>(out var malla) && malla.sharedMesh != null)
        {
            var caja = gameObject.AddComponent<BoxCollider>();
            caja.center = malla.sharedMesh.bounds.center;
            caja.size = malla.sharedMesh.bounds.size;
        }
        cerrada = transform.localRotation;
        if (seCierraSola)
        {
            parlante = gameObject.AddComponent<AudioSource>();
            parlante.spatialBlend = 1f;
            parlante.rolloffMode = AudioRolloffMode.Linear;
            parlante.minDistance = 1f;
            parlante.maxDistance = 9f;
            parlante.playOnAwake = false;
        }
    }

    void OnDisable()
    {
        // Si la vuelta la esconde a mitad de camino (la vuelta 4 se lleva la puerta), queda cerrada.
        if (seCierraSola && abierta)
        {
            transform.localRotation = cerrada;
            abierta = false;
        }
    }

    /// <summary>
    /// Cuando Elías se aleja, la puerta vuelve sola a cerrarse, como con un brazo cierrapuertas:
    /// rápido al principio y despacio al final, hasta que golpea el marco. Si Elías vuelve a
    /// acercarse, se detiene, para no pasarle por encima.
    /// </summary>
    IEnumerator CerrarseSola(Elias elias)
    {
        float Lejos() => Vector3.ProjectOnPlane(elias.transform.position - transform.position, Vector3.up).magnitude;

        while (Lejos() < cerrarDesde)
            yield return null;
        yield return new WaitForSeconds(esperaParaCerrarse);

        var abiertaEn = transform.localRotation;
        bool sono = false;
        for (float t = 0f; t < tardaEnCerrarse;)
        {
            if (Lejos() < cerrarDesde * 0.7f)
            {
                yield return null; // Elías está en el camino de la hoja
                continue;
            }
            t += Time.deltaTime;
            float u = 1f - (1f - Mathf.Clamp01(t / tardaEnCerrarse)) * (1f - Mathf.Clamp01(t / tardaEnCerrarse));
            transform.localRotation = Quaternion.Slerp(abiertaEn, cerrada, u);
            if (!sono && sonidoAlCerrarse != null && t >= tardaEnCerrarse - GolpeDelSonido)
            {
                sono = true;
                parlante.PlayOneShot(sonidoAlCerrarse);
            }
            yield return null;
        }
        transform.localRotation = cerrada;
        abierta = false;
    }

    /// <summary>Lleva el clip de la puerta del dormitorio a esta: de bisagra a bisagra, girado.</summary>
    Matrix4x4 Reubicar(Elias elias)
    {
        if (!Llevada)
            return Matrix4x4.identity;
        var delClip = elias.ReposoDePista(clip, pista).GetPosition();
        var aqui = espacio.InverseTransformPoint(transform.position);
        // Un giro de Blender alrededor de Z es uno de Unity alrededor de Y con el signo cambiado.
        return Matrix4x4.Translate(aqui) * Matrix4x4.Rotate(Quaternion.Euler(0f, -giro, 0f)) * Matrix4x4.Translate(-delClip);
    }

    public override bool PuedeUsar(Elias elias)
    {
        if (abierta)
            return false;
        var reubicar = Reubicar(elias);
        if (!elias.LlegaAlInicio(clip, espacio, transform, reubicar))
            return false;
        if (!Llevada)
            return true;
        // Solo desde el lado del clip: para llegar a donde empieza, no se atraviesa la puerta.
        var inicio = (espacio.localToWorldMatrix * reubicar * elias.CabezaAlEmpezar(clip)).GetPosition();
        return !(Physics.Linecast(elias.camara.position, inicio, out var golpe, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                 && golpe.collider.transform.IsChildOf(transform));
    }

    public override IEnumerator Usar(Elias elias)
    {
        var opciones = new Elias.OpcionesClip { reubicar = Reubicar(elias), desdeElInicio = Llevada };
        yield return elias.Reproducir(clip, espacio, true, opciones, (Llevada ? pista : name, transform));
        abierta = true;
        if (seCierraSola)
            StartCoroutine(CerrarseSola(elias));
    }
}
