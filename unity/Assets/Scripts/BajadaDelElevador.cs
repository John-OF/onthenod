using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// El final de la Noche 2 y de la demo (sección 5): cuando Tomás se va, el elevador queda abierto,
/// esperando. Adentro, en la botonera, solo responde la N (BotonDelElevador). Las puertas se cierran
/// y la cabina baja: el indicador pasa por el 3, el 2, el 1 y la PB, y sigue bajando sin pisos
/// («And I dropped down, and down», el poema rayado en la pared del fondo). La luz falla, se corta y
/// en el indicador queda la N. Corte a negro.
///
/// Entre noches, como entre la 1 y la 2 (NocheDos): sobre el negro, lo que Elías escribe en el
/// cuaderno, y se guarda la partida, ya en la Noche 3. Como la Noche 3 todavía no existe, en lugar
/// de despertar en el 4B queda un cartel de fin de la demo.
///
/// Mientras baja, Elías mira pero no camina. Los tiempos de la bajada son los del sonido
/// elevador_baja (audio/scripts/sonidos.py, BAJADA_*). Va en un objeto de la escena.
/// </summary>
public class BajadaDelElevador : MonoBehaviour
{
    public Elias elias;
    public Abstinencia abstinencia;
    public Pensamientos pensamientos;
    [Tooltip("Tomás en la vuelta 5: la N responde recién cuando se fue.")]
    public TomasEnElPasillo tomas;
    public ElevadorDelPasillo elevador;

    [Header("La cabina")]
    [Tooltip("La luz de la cabina (luz_cabina): falla y se corta.")]
    public Light luz;
    [Tooltip("El panel de luz del techo (cabina_panel_luz): se apaga con la luz.")]
    public Renderer panel;
    [Tooltip("Los números del indicador, en orden: el 4 (cabina_indicador_numero), el 3, el 2, el 1, la PB y la N.")]
    public GameObject[] pisos;
    [Tooltip("El botón N (cabina_boton_7): queda prendido, del color del indicador, al apretarlo.")]
    public Renderer botonN;

    [Header("Sonidos")]
    [Tooltip("boton_cabina: el clic de un botón.")]
    public AudioClip clic;
    [Tooltip("elevador_baja: la bajada, oída desde adentro (24 s).")]
    public AudioClip baja;

    [Header("Tiempos (segundos desde que arranca, como en elevador_baja)")]
    [Tooltip("Cuando pasa por el 3, el 2, el 1 y la PB.")]
    public float[] pasaPorLosPisos = { 3.0f, 5.5f, 8.0f, 10.5f };
    [Tooltip("El tirón: ya no hay pisos. El indicador se apaga.")]
    public float sinPiso = 12.5f;
    [Tooltip("Cuando aparece la N en el indicador.")]
    public float apareceLaN = 15.5f;
    [Tooltip("Desde cuándo falla la luz.")]
    public float fallaLaLuz = 14f;
    [Tooltip("Cuando se corta la luz (queda la N).")]
    public float seCorta = 20f;
    [Tooltip("Cuando empieza el corte a negro.")]
    public float aNegro = 21.5f;
    [Tooltip("Cuánto tiembla la cámara, en grados, al final de la caída.")]
    public float temblorMaximo = 1.2f;

    [Header("Textos")]
    [Tooltip("Lo que piensa al apretar un botón que no responde.")]
    public string noResponde = "No responde.";
    [Tooltip("El cartel del final: la Noche 3 todavía no existe.")]
    public string cartel = "Fin de la demo.";
    [Tooltip("Cuántos segundos queda en pantalla lo que escribe en el cuaderno.")]
    public float leer = 3f;

    /// <summary>Si ya está bajando (o terminó).</summary>
    public bool Bajando { get; private set; }

    /// <summary>Si se puede apretar un botón ahora: el elevador está abierto y no está bajando.</summary>
    public bool SePuedeApretar => !Bajando && elevador != null && elevador.Abierto && Fundido.Oscuridad <= 0f;

    static readonly int IdEmision = Shader.PropertyToID("_EmissionColor");

    AudioSource cabina, botonera;
    MaterialPropertyBlock apagado;
    float volumenAntes = 1f;

    void Awake()
    {
        // Los números por los que pasa no se ven hasta que pasa (en Blender no salen en los renders)
        for (int i = 1; i < pisos.Length; i++)
            pisos[i].SetActive(false);
        cabina = Fuente(luz != null ? luz.transform.position : transform.position, 2f, 12f);
        botonera = Fuente(botonN != null ? botonN.bounds.center : transform.position, 0.5f, 4f);
        apagado = new MaterialPropertyBlock();
        apagado.SetColor(IdEmision, Color.black);
    }

    AudioSource Fuente(Vector3 donde, float min, float max)
    {
        var objeto = new GameObject("Sonido de la cabina");
        objeto.transform.SetParent(transform, false);
        objeto.transform.position = donde;
        var f = objeto.AddComponent<AudioSource>();
        f.playOnAwake = false;
        f.spatialBlend = 1f;
        f.rolloffMode = AudioRolloffMode.Linear;
        f.minDistance = min;
        f.maxDistance = max;
        return f;
    }

    void OnDisable()
    {
        if (Bajando)
            AudioListener.volume = volumenAntes;
    }

    /// <summary>El índice tocó un botón (BotonDelElevador): suena el clic y, si es la N y Tomás ya se fue, baja.</summary>
    public void Apretado(BotonDelElevador boton)
    {
        if (clic != null)
        {
            botonera.transform.position = boton.transform.position;
            botonera.PlayOneShot(clic);
        }
        if (Bajando)
            return;
        if (!boton.EsLaN || tomas == null || !tomas.SeFue)
        {
            if (pensamientos != null && !string.IsNullOrEmpty(noResponde))
                pensamientos.Pensar(noResponde);
            return;
        }
        Bajando = true;
        elias.quieto = true; // ya no sale de la cabina
        if (pensamientos != null)
            pensamientos.Callar(); // el «No responde.» de otro botón
        if (botonN != null && pisos.Length > 0)
            botonN.sharedMaterial = pisos[0].GetComponent<Renderer>().sharedMaterial;
        StartCoroutine(Bajar());
    }

    IEnumerator Bajar()
    {
        yield return new WaitForSeconds(0.8f);
        elevador.Cerrar();
        yield return new WaitForSeconds(elevador.tarda + 0.4f);

        cabina.clip = baja;
        cabina.Play();
        int piso = 0;
        bool final = false;
        for (float t = 0f; t < aNegro + 3f; t += Time.deltaTime)
        {
            // El indicador: el 4, los pisos que pasa, nada y la N
            int ahora = 0;
            while (ahora < pasaPorLosPisos.Length && t >= pasaPorLosPisos[ahora])
                ahora++;
            if (t >= sinPiso)
                ahora = t >= apareceLaN ? pisos.Length - 1 : -1;
            if (ahora != piso)
            {
                for (int i = 0; i < pisos.Length; i++)
                    pisos[i].SetActive(i == ahora);
                piso = ahora;
            }

            // La luz: falla cada vez más y se corta
            bool prendida = t < seCorta && (t < fallaLaLuz || Random.value > Mathf.InverseLerp(fallaLaLuz, seCorta, t) * 0.6f);
            Luz(prendida);

            // La cabina tiembla: un poco al pasar los pisos, cada vez más sin ellos
            float temblor = t < sinPiso ? 0.15f : Mathf.Lerp(0.4f, temblorMaximo, Mathf.InverseLerp(sinPiso, seCorta, t));
            elias.temblorCamara = Mathf.Max(elias.temblorCamara, temblor);

            if (!final && t >= aNegro)
            {
                final = true;
                StartCoroutine(Final());
            }
            yield return null;
        }
    }

    void Luz(bool prendida)
    {
        if (luz != null)
            luz.enabled = prendida;
        if (panel != null)
            panel.SetPropertyBlock(prendida ? null : apagado);
    }

    /// <summary>Corte a negro, lo que escribe en el cuaderno y el cartel. Elías ya no responde.</summary>
    IEnumerator Final()
    {
        elias.Interrumpir(); // si estaba sacando una foto, la guarda
        volumenAntes = AudioListener.volume;
        StartCoroutine(Fundido.A(1f, 2.5f));
        for (float t = 0f; t < 3f; t += Time.deltaTime)
        {
            AudioListener.volume = Mathf.Lerp(volumenAntes, 0f, t / 3f);
            yield return null;
        }
        AudioListener.volume = 0f;
        cabina.Stop();
        yield return new WaitForSeconds(1f);

        // Entre noches: otro día, y Elías escribe (como entre la Noche 1 y la 2)
        bool consumio = Partida.DiasLimpio == 0;
        Partida.EmpezarNoche(3);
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
        int turno = TextoPS1.Escribir(texto);
        yield return TextoPS1.A(1f, 1f, turno);
        yield return new WaitForSeconds(leer);
        yield return TextoPS1.A(0f, 1f, turno);
        yield return new WaitForSeconds(1.5f);

        turno = TextoPS1.Escribir(cartel);
        yield return TextoPS1.A(1f, 2f, turno);
    }
}
