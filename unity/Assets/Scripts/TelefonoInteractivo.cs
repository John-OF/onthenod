using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Un teléfono (6.5): el del 4B o el teléfono público del pasillo (Noche 2, vuelta 3). Puede
/// sonar (Sonar); Elías contesta (levanta el auricular y se lo lleva a la oreja), escucha hasta
/// que se vuelve a apretar Interactuar, y cuelga. En el 4B, al contestar queda mirando hacia el
/// pasillo y la puerta del baño, como en Blender. Por ahora, al contestar solo hay estática. Si
/// suena y nadie contesta, es una llamada perdida: las dos cosas cuentan para el final (Partida).
///
/// Cada teléfono tiene sus clips (telefono_contestar y telefono_colgar en el 4B;
/// telefono_publico_contestar y telefono_publico_colgar en el pasillo). Va en la base del
/// teléfono, con una colisión para que la mirada de Elías lo encuentre. Los sonidos salen de
/// Assets/Audio (audio/scripts/sonidos.py).
/// </summary>
public class TelefonoInteractivo : Interactuable
{
    [Tooltip("La raíz del escenario de Blender (el 4B): las pistas de los clips están en sus coordenadas.")]
    public Transform espacio;
    [Tooltip("El auricular.")]
    public Transform auricular;
    [Tooltip("Su pista en el JSON de los brazos. Vacío: el nombre del auricular (en el 4B, telefono_auricular).")]
    public string pista;
    [Tooltip("Lo que se esconde mientras el auricular no está colgado: el cable del teléfono público, que es una barra quieta.")]
    public GameObject cable;

    [Header("Clips de los brazos")]
    public string clipContestar = "telefono_contestar";
    public string clipColgar = "telefono_colgar";
    [Tooltip("Segundo de clipContestar en que la mano agarra el auricular (ver brazos_animaciones.py).")]
    public float agarraAlContestar = 0.75f;
    [Tooltip("Segundo de clipColgar en que la mano lo suelta en la base.")]
    public float sueltaAlColgar = 0.95f;

    [Header("Sonidos")]
    public AudioClip timbre;
    public AudioClip descolgar;
    public AudioClip colgar;
    [Tooltip("Lo que se oye en la oreja al contestar (en la Noche 1, la estática).")]
    public AudioClip linea;

    [Tooltip("Cuántas veces suena antes de cortarse.")]
    public int vueltas = 8;
    [Tooltip("Hasta cuántos metros se oye el timbre.")]
    public float alcanceTimbre = 14f;

    /// <summary>Si está sonando ahora.</summary>
    public bool Sonando { get; private set; }

    /// <summary>Avisa al terminar una llamada: true si la contestó, false si la dejó sonar.</summary>
    public event Action<bool> Termino;

    AudioSource parlante, oreja;
    bool llamadaEnCurso;

    void Awake()
    {
        // El timbre y los golpes del auricular salen del teléfono; la línea, de la oreja.
        parlante = gameObject.AddComponent<AudioSource>();
        parlante.spatialBlend = 1f;
        parlante.rolloffMode = AudioRolloffMode.Linear;
        parlante.minDistance = 1f;
        parlante.maxDistance = alcanceTimbre;
        parlante.playOnAwake = false;
        oreja = gameObject.AddComponent<AudioSource>();
        oreja.spatialBlend = 0f;
        oreja.loop = true;
        oreja.volume = 0.45f;
        oreja.playOnAwake = false;
    }

    /// <summary>Empieza a sonar. Si nadie contesta en <see cref="vueltas"/> timbres, se corta.</summary>
    public void Sonar()
    {
        if (Sonando)
            return;
        Sonando = true;
        llamadaEnCurso = true;
        parlante.clip = timbre;
        parlante.loop = true;
        parlante.Play();
        StartCoroutine(Cortarse());
    }

    /// <summary>Deja de sonar ya (Elías se fue): si nadie contestó, es una llamada perdida.</summary>
    public void Callar()
    {
        if (!Sonando)
            return;
        StopAllCoroutines();
        Sonando = false;
        parlante.Stop();
        llamadaEnCurso = false;
        Partida.Llamada(false);
        Termino?.Invoke(false);
    }

    IEnumerator Cortarse()
    {
        // El clip del timbre es un ciclo entero: suena y calla.
        yield return new WaitForSeconds(timbre.length * vueltas);
        if (!Sonando)
            yield break;
        Sonando = false;
        parlante.Stop();
        llamadaEnCurso = false;
        Partida.Llamada(false);
        Termino?.Invoke(false);
    }

    string Pista => string.IsNullOrEmpty(pista) ? auricular.name : pista;

    public override bool PuedeUsar(Elias elias) => elias.LlegaAlInicio(clipContestar, espacio, transform);

    public override IEnumerator Usar(Elias elias)
    {
        bool contesta = Sonando;
        bool agarro = false, solto = false;
        yield return elias.Reproducir(clipContestar, espacio, false, t =>
        {
            if (agarro || t < agarraAlContestar)
                return;
            agarro = true;
            if (Sonando)
            {
                Sonando = false;
                parlante.Stop();
            }
            parlante.PlayOneShot(descolgar);
            if (cable != null)
                cable.SetActive(false);
        }, (Pista, auricular));
        oreja.clip = linea;
        oreja.Play();

        yield return elias.EsperarInteraccion();

        yield return elias.Reproducir(clipColgar, espacio, true, t =>
        {
            if (!solto && t >= sueltaAlColgar * 0.8f)
                oreja.Stop(); // se aparta de la oreja
            if (solto || t < sueltaAlColgar)
                return;
            solto = true;
            parlante.PlayOneShot(colgar);
            if (cable != null)
                cable.SetActive(true);
        }, (Pista, auricular));

        if (contesta && llamadaEnCurso)
        {
            llamadaEnCurso = false;
            Partida.Llamada(true);
            Termino?.Invoke(true);
        }
    }
}
