using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Contener la respiración (6.7): mientras el jugador mantiene HoldBreath (el clic derecho o el
/// gatillo izquierdo), Elías aguanta el aire. Sirve en los escondites: Tomás oye respirar a Elías
/// si pasa cerca (TomasEnElPasillo, con Ruido), y contenido no lo oye.
///
/// Aguanta menos con la abstinencia alta (aguantaSano a aguantaEnAbstinencia), y respira más fuerte,
/// así que se lo oye desde más lejos. Al soltar el aire queda agitado un rato (se lo oye un poco más).
/// Si se le acaba, jadea y tose: Tomás lo oye desde lejos. No hay indicador (6.9): cuando se le acaba
/// el aire, el corazón late cada vez más fuerte, la imagen se nubla por los bordes y la cámara tiembla
/// (lo pone Abstinencia con Ahogo). Va en Elías.
/// </summary>
public class Aliento : MonoBehaviour
{
    public Elias elias;
    public Abstinencia abstinencia;
    public Pensamientos pensamientos;
    [Tooltip("Tomás en la vuelta 5: la primera vez que Elías se esconde mientras Tomás está, piensa que lo puede oír.")]
    public TomasEnElPasillo tomas;

    [Header("Cuánto aguanta (segundos)")]
    [Tooltip("Con la abstinencia baja (hasta 25) o bajo el efecto.")]
    public float aguantaSano = 16f;
    [Tooltip("Con la abstinencia en 100.")]
    public float aguantaEnAbstinencia = 8f;
    [Tooltip("Cuántos segundos tarda en recuperar todo el aire, respirando.")]
    public float seRecupera = 6f;
    [Tooltip("Con menos aire que esto (de 0 a 1), no puede volver a aguantar.")]
    public float aireParaAguantar = 0.15f;
    [Tooltip("Después del jadeo, cuántos segundos no puede volver a aguantar.")]
    public float despuesDelJadeo = 2.5f;

    [Header("Hasta dónde se lo oye respirar (metros)")]
    [Tooltip("Respirando, con la abstinencia baja (25).")]
    public float oyeCalmo = 1.6f;
    [Tooltip("Respirando, con la abstinencia en 100.")]
    public float oyeAgitado = 2.4f;
    [Tooltip("Respirando, bajo el efecto: tranquilo.")]
    public float oyeBajoElEfecto = 1.2f;
    [Tooltip("Cuánto más se lo oye recién soltado el aire (se va con la agitación).")]
    public float oyeSoltando = 1f;
    [Tooltip("Mientras jadea.")]
    public float oyeJadeo = 8f;

    [Header("Sonidos (en la cabeza de Elías)")]
    public AudioClip aguantar;
    public AudioClip soltar;
    public AudioClip jadeo;

    [Header("Pensamiento")]
    [Tooltip("La primera vez que se esconde con Tomás en el pasillo.")]
    public string alEsconderse = "Si respiro, me va a oír.";

    /// <summary>Si está aguantando el aire.</summary>
    public bool Contenida { get; private set; }

    /// <summary>Si está jadeando (se le acabó el aire).</summary>
    public bool Jadeando => jadeando > 0f;

    /// <summary>Cuánto aire le queda para aguantar, de 0 a 1.</summary>
    public float Aire { get; private set; } = 1f;

    /// <summary>Cuánto le falta el aire, de 0 a 1: el corazón, el sudor y el temblor (Abstinencia).</summary>
    public float Ahogo => Contenida ? Mathf.InverseLerp(0.5f, 0f, Aire) : jadeo != null && Jadeando ? jadeando / jadeo.length : 0f;

    /// <summary>Lo agitado que quedó después de aguantar, de 0 a 1: respira más fuerte y rápido.</summary>
    public float Agitacion { get; private set; }

    /// <summary>Hasta cuántos metros se lo oye respirar ahora (0 si aguanta el aire).</summary>
    public float Ruido
    {
        get
        {
            if (Contenida)
                return 0f;
            if (Jadeando)
                return oyeJadeo;
            float calmo = abstinencia.BajoElEfecto ? oyeBajoElEfecto
                : Mathf.Lerp(oyeCalmo, oyeAgitado, Mathf.InverseLerp(abstinencia.respiracionDesde, 100f, abstinencia.nivel));
            return calmo + oyeSoltando * Agitacion;
        }
    }

    /// <summary>Cuántos segundos aguanta con todo el aire, con la abstinencia de ahora.</summary>
    public float Aguanta => abstinencia.BajoElEfecto ? aguantaSano
        : Mathf.Lerp(aguantaSano, aguantaEnAbstinencia, Mathf.InverseLerp(25f, 100f, abstinencia.nivel));

    InputAction accion;
    AudioSource boca;
    float aguantado, jadeando, bloqueo;
    bool yaLoPenso;

    void Awake()
    {
        accion = elias.controles.FindActionMap("Player", true).FindAction("HoldBreath", true);
        boca = gameObject.AddComponent<AudioSource>();
        boca.spatialBlend = 0f;
        boca.playOnAwake = false;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        jadeando = Mathf.Max(0f, jadeando - dt);
        bloqueo = Mathf.Max(0f, bloqueo - dt);

        bool quiere = accion.IsPressed() && elias.Libre && Fundido.Oscuridad <= 0f;
        if (Contenida)
        {
            aguantado += dt;
            Aire = Mathf.Max(0f, Aire - dt / Aguanta);
            if (Aire <= 0f)
                Jadear();
            else if (!quiere)
                Soltar(Fundido.Oscuridad < 0.5f); // si lo atraparon, sin sonido
        }
        else
        {
            Aire = Mathf.MoveTowards(Aire, 1f, dt / seRecupera);
            Agitacion = Mathf.MoveTowards(Agitacion, 0f, dt / seRecupera);
            if (quiere && accion.WasPressedThisFrame() && bloqueo <= 0f && Aire >= aireParaAguantar)
                Aguantar();
        }

        if (!yaLoPenso && Escondite.AlguienEscondido && tomas != null && tomas.isActiveAndEnabled && !tomas.SeFue
            && pensamientos != null && !string.IsNullOrEmpty(alEsconderse))
        {
            yaLoPenso = true;
            pensamientos.Pensar(alEsconderse);
        }
    }

    void Aguantar()
    {
        Contenida = true;
        aguantado = 0f;
        if (aguantar != null)
            boca.PlayOneShot(aguantar, 0.8f);
    }

    void Soltar(bool conSonido)
    {
        Contenida = false;
        float cuanto = Mathf.Clamp01(aguantado / Aguanta);
        Agitacion = Mathf.Max(Agitacion, cuanto);
        if (conSonido && soltar != null)
            boca.PlayOneShot(soltar, Mathf.Lerp(0.45f, 1f, cuanto));
    }

    void Jadear()
    {
        Contenida = false;
        Aire = 0f;
        Agitacion = 1f;
        jadeando = jadeo != null ? jadeo.length : 2.5f;
        bloqueo = jadeando + despuesDelJadeo;
        if (jadeo != null)
            boca.PlayOneShot(jadeo);
    }
}
