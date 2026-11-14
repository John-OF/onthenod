using System.Collections;
using UnityEngine;

/// <summary>
/// Las puertas del elevador del pasillo del 4º piso. Están cerradas (con el papel de NO FUNCIONA)
/// hasta la vuelta 5, en que quedan abiertas con la cabina prendida (sección 5): Tomás cuenta
/// frente a ellas y, cuando se va, el elevador sigue abierto, esperando. Las dos hojas se corren
/// hacia los costados, como en pasillo_piso4.py (set_state). Va en un objeto de la escena.
/// </summary>
public class ElevadorDelPasillo : MonoBehaviour
{
    [Tooltip("La raíz del pasillo: las hojas se corren a lo largo de su eje Y de Blender.")]
    public Transform espacio;
    public Transform hojaSur;
    public Transform hojaNorte;
    [Tooltip("Cuánto se corre cada hoja, en metros (como en Blender).")]
    public float corre = 0.56f;
    [Tooltip("Cuántos segundos tardan en abrirse o cerrarse.")]
    public float tarda = 1.6f;
    [Tooltip("elevador_puertas: el riel y el golpe al final.")]
    public AudioClip sonido;

    /// <summary>Si están abiertas (o abriéndose).</summary>
    public bool Abierto { get; private set; }

    Vector3 surCerrada, norteCerrada;
    bool guardo;
    AudioSource parlante;
    Coroutine moviendo;

    void Guardar()
    {
        if (guardo)
            return;
        guardo = true;
        surCerrada = hojaSur.position;
        norteCerrada = hojaNorte.position;
    }

    /// <summary>Las abre; <paramref name="alInstante"/>: sin moverse ni sonar (nadie las ve).</summary>
    public void Abrir(bool alInstante = false) => Mover(true, alInstante);

    public void Cerrar(bool alInstante = false) => Mover(false, alInstante);

    void Mover(bool abrir, bool alInstante)
    {
        Guardar();
        Abierto = abrir;
        if (moviendo != null)
            StopCoroutine(moviendo);
        moviendo = null;
        // Blender +Y es Unity +Z: la hoja sur se corre hacia -Y, la norte hacia +Y
        var lado = espacio.TransformVector(EscenaBlender.DeBlender(new[] { 0f, corre, 0f }));
        Vector3 sur = abrir ? surCerrada - lado : surCerrada, norte = abrir ? norteCerrada + lado : norteCerrada;
        if (alInstante || !isActiveAndEnabled)
        {
            hojaSur.position = sur;
            hojaNorte.position = norte;
            return;
        }
        if (sonido != null)
        {
            if (parlante == null)
            {
                parlante = gameObject.AddComponent<AudioSource>();
                parlante.spatialBlend = 1f;
                parlante.rolloffMode = AudioRolloffMode.Linear;
                parlante.minDistance = 1.5f;
                parlante.maxDistance = 20f;
                parlante.playOnAwake = false;
            }
            parlante.transform.position = (sur + norte) / 2f;
            parlante.PlayOneShot(sonido);
        }
        moviendo = StartCoroutine(Correr(sur, norte));
    }

    IEnumerator Correr(Vector3 sur, Vector3 norte)
    {
        Vector3 sur0 = hojaSur.position, norte0 = hojaNorte.position;
        for (float t = 0f; t < tarda; t += Time.deltaTime)
        {
            float u = Mathf.SmoothStep(0f, 1f, t / tarda);
            hojaSur.position = Vector3.Lerp(sur0, sur, u);
            hojaNorte.position = Vector3.Lerp(norte0, norte, u);
            yield return null;
        }
        hojaSur.position = sur;
        hojaNorte.position = norte;
        moviendo = null;
    }
}
