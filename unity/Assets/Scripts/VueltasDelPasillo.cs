using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using Random = UnityEngine.Random;

/// <summary>
/// La vuelta de la Noche 2 (sección 5, Cómo se juega): el pasillo del 4º piso se repite. Elías
/// baja por la escalera B y, en el descanso, pasa sin notarlo a la escalera A, que es igual, y
/// sale otra vez al comienzo del pasillo largo. En cada vuelta cambia una sola cosa (un estado
/// del JSON del pasillo: vuelta1 a vuelta5). Cuando Elías la mira, piensa algo, y recién
/// entonces la escalera lleva a la vuelta siguiente. Si baja sin haberla visto, la vuelta se
/// repite, con la diferencia más notoria: una luz que parpadea cerca, el goteo más seguido, el
/// teléfono que suena más fuerte y por más tiempo.
///
/// El salto: en la mitad de abajo de la escalera B, Elías se mueve lo que separa las dos
/// escaleras (anclas_escalera en el JSON), sin girar, si no está viendo la puerta de arriba de
/// la B (puede estar abierta, y la de la A no). Lo de abajo de las dos escaleras es igual, así
/// que el salto no se nota. Las puertas de las escaleras se abren desde un solo lado y se cierran
/// solas (PuertaInteractiva.seCierraSola): la vuelta va en un solo sentido.
///
/// Bajo el efecto el pasillo está limpio y las diferencias no se ven: la vuelta no avanza ni se
/// vuelve más notoria. Empieza con la Noche 2 (NocheDos). Va en un objeto de la escena.
///
/// La Polaroid de Tomás (CamaraPolaroid) muestra lo que es real: mientras dibuja una foto, el
/// pasillo queda como en la vuelta 0 (Verdad). En la vuelta 3 hay que llevársela para seguir. En la
/// vuelta 4, una foto de donde estaba la puerta de la escalera B la trae de vuelta (Revelar).
/// </summary>
[DefaultExecutionOrder(10)] // después de que Elías camina y antes de que la niebla elija sus luces
public class VueltasDelPasillo : MonoBehaviour
{
    public Elias elias;
    public Abstinencia abstinencia;
    public NocheDos noche;
    public Pensamientos pensamientos;
    [Tooltip("Los mundos del pasillo: cada vuelta es uno de sus estados.")]
    public EstadosDelMundo pasillo;
    [Tooltip("pasillo_piso4_escena.json: dónde están las dos escaleras (anclas_escalera).")]
    public TextAsset datos;
    [Tooltip("La raíz del pasillo (el FBX): las anclas y los lugares están en sus coordenadas de Blender.")]
    public Transform espacio;
    [Tooltip("La Polaroid de Tomás: para saber si Elías ya la tiene (vuelta 3).")]
    public CamaraPolaroid camara;
    [Tooltip("Hasta cuántos metros una foto revela la diferencia.")]
    public float distanciaFoto = 10f;

    [Header("El salto")]
    [Tooltip("La hoja de la puerta de arriba de la escalera B: mientras se vea, no hay salto.")]
    public Renderer puertaB;
    [Tooltip("La mitad de abajo de la escalera B, desde su ancla (Blender): donde puede pasar el salto. " +
             "Cuenta dónde están los pies de Elías.")]
    public Vector3 abajoDesde = new Vector3(-1.2f, -4.3f, -2.7f);
    public Vector3 abajoHasta = new Vector3(1.2f, 0.1f, -1.0f);
    [Tooltip("El pasillo largo (Blender): cuando los pies llegan ahí desde la escalera A, Elías salió.")]
    public Vector3 largoDesde = new Vector3(0.8f, -1.94f, -0.5f);
    public Vector3 largoHasta = new Vector3(16f, -0.14f, 1f);

    [Header("Mirar")]
    [Tooltip("Qué tan al centro de la vista tiene que estar lo que se mira (fracción de la imagen desde cada borde).")]
    public float margenMirada = 0.25f;
    [Tooltip("Cuántos segundos hay que mirarlo.")]
    public float tiempoMirando = 0.5f;

    [Header("Pensamientos al salir de la escalera A")]
    public string primeraLlegada = "Bajé un piso. Sigue siendo el cuarto.";
    [Tooltip("Cuando la vuelta se repite porque no vio la diferencia: la primera vez y las siguientes.")]
    public string repetida = "Otra vez el cuarto. Algo es distinto.";
    public string repetidaOtraVez = "Fíjate bien. Algo cambió.";

    [Tooltip("Las vueltas, de la 0 a la 5.")]
    public List<Vuelta> vueltas = new List<Vuelta>();

    [Tooltip("Lo que se piensa una sola vez al mirarlo, en cualquier vuelta (el plato de Doña Carmen, el elevador).")]
    public List<Mirable> siempre = new List<Mirable>();

    /// <summary>Algo que Elías mira y le hace pensar algo.</summary>
    [Serializable]
    public class Mirable
    {
        public string nombre;
        [Tooltip("En coordenadas de Blender del pasillo: un punto un poco delante de la superficie, para que nada lo tape.")]
        public Vector3 lugar;
        [Tooltip("Desde cuántos metros (de los ojos) cuenta.")]
        public float distancia = 3.5f;
        [TextArea] public string pensamiento;
        [Tooltip("Solo mientras este objeto esté (el plato, mientras no se lo comió). Vacío: siempre.")]
        public GameObject soloSiEsta;
        [Tooltip("Si es la diferencia de la vuelta: haberla mirado deja bajar a la siguiente.")]
        public bool esLaDiferencia = true;
        [Tooltip("Hasta qué vuelta cuenta, incluida (el elevador cerrado, hasta la 4). -1: en todas.")]
        public int hastaLaVuelta = -1;
        [NonSerialized] public float mirando;
        [NonSerialized] public bool visto;
    }

    /// <summary>Una vuelta: su estado del pasillo, su diferencia y cómo se hace más notoria.</summary>
    [Serializable]
    public class Vuelta
    {
        [Tooltip("El estado del JSON del pasillo: abstinencia (la vuelta 0), vuelta1 a vuelta5.")]
        public string estado;
        [Tooltip("La diferencia y lo que se piensa al mirarla. La vuelta 0 no tiene: siempre se baja a la 1.")]
        public List<Mirable> mirables = new List<Mirable>();

        [Header("Su sonido")]
        public AudioClip sonido;
        [Tooltip("De dónde sale, en coordenadas de Blender.")]
        public Vector3 lugarSonido;
        [Tooltip("Cada cuántos segundos suena, al azar entre los dos (el goteo). En cero: en bucle (el teléfono).")]
        public Vector2 cadaCuanto;
        [Range(0f, 1f)] public float volumen = 0.6f;
        [Tooltip("Hasta cuántos metros se oye.")]
        public float alcance = 6f;
        [Tooltip("En bucle: cuántas veces suena antes de callarse (el teléfono, sus timbres). Si la vuelta se repite, el doble.")]
        public int veces = 8;
        [Tooltip("Empieza cuando Elías sale al pasillo largo (el teléfono suena cuando llega), no al empezar la vuelta.")]
        public bool alLlegar;

        [Header("El teléfono")]
        [Tooltip("El teléfono que suena cuando Elías sale al pasillo largo (vuelta 3): contestar o no cuenta para el final. " +
                 "Suena veces timbres; si la vuelta se repite, el doble.")]
        public TelefonoInteractivo telefono;

        [Header("La Polaroid")]
        [Tooltip("Para pasar a la vuelta siguiente, además de mirar la diferencia hay que llevarse la Polaroid (vuelta 3).")]
        public bool hayQueTomarLaCamara;
        [Tooltip("El estado del pasillo después de una foto de la diferencia, cuando se revela (vuelta 4: abstinencia, " +
                 "la vuelta 0, con la puerta). Vacío: ninguna foto la cambia.")]
        public string estadoRevelado;
        [TextArea] public string pensamientoRevelado;

        [Header("Más notoria, si se repite")]
        [Tooltip("Una luz cerca de la diferencia que parpadea.")]
        public Light parpadea;
        [Tooltip("Si esa luz está apagada (un foco quemado): de cuál copia el color y la potencia al prenderse.")]
        public Light comoEsta;
        [Tooltip("Su bombilla, y el material que lleva mientras la luz está al revés de como está siempre.")]
        public Renderer bombilla;
        public Material bombillaAlReves;

        [Header("Lo demás de la vuelta")]
        [Tooltip("Lo que no se puede usar mientras dura (en la vuelta 5, la puerta de la escalera B y la del 4B).")]
        public List<Behaviour> desactivar = new List<Behaviour>();
        [Tooltip("Lo que pasa al ponerse, mientras Elías baja (vuelta 5: se cierra el 4B, se abre el elevador, Tomás espera).")]
        public UnityEvent alPonerse = new UnityEvent();
        [Tooltip("Lo que pasa cuando Elías sale al pasillo largo (vuelta 5: Tomás empieza a contar).")]
        public UnityEvent alSalirAlPasillo = new UnityEvent();
    }

    /// <summary>La vuelta de ahora (de 0 a 5).</summary>
    public int Actual { get; private set; }

    /// <summary>Cuántas veces se repitió la vuelta de ahora sin ver la diferencia.</summary>
    public int Repeticiones { get; private set; }

    /// <summary>Si en esta vuelta hay algo que una foto tiene que revelar y todavía no lo reveló (vuelta 4).</summary>
    public bool FaltaRevelar => empezo && !string.IsNullOrEmpty(vueltas[Actual].estadoRevelado) && !revelada;

    [Serializable]
    class Anclas
    {
        public float[] A, B;
    }

    [Serializable]
    class DatosDelPasillo
    {
        public Anclas anclas_escalera;
    }

    [NonSerialized] Vector3 anclaB, salto; // anclaB en Blender; salto en el mundo de Unity
    bool empezo, esperandoLlegada, revelada;
    int saltos;
    AudioSource fuente;
    Coroutine sonando, parpadeando;
    Action restaurar; // deja como estaba la luz que parpadea

    static Vector3 ABlender(Vector3 unity) => new Vector3(unity.x, unity.z, unity.y);
    Vector3 AlMundo(Vector3 blender) => espacio.TransformPoint(EscenaBlender.DeBlender(new[] { blender.x, blender.y, blender.z }));
    Vector3 PiesEnBlender() => ABlender(espacio.InverseTransformPoint(elias.transform.position));

    static bool Dentro(Vector3 p, Vector3 desde, Vector3 hasta) =>
        p.x >= desde.x && p.x <= hasta.x && p.y >= desde.y && p.y <= hasta.y && p.z >= desde.z && p.z <= hasta.z;

    void Awake()
    {
        var anclas = JsonUtility.FromJson<DatosDelPasillo>(datos.text).anclas_escalera;
        anclaB = new Vector3(anclas.B[0], anclas.B[1], anclas.B[2]);
        var a = new Vector3(anclas.A[0], anclas.A[1], anclas.A[2]);
        salto = espacio.TransformVector(EscenaBlender.DeBlender(new[] { a.x - anclaB.x, a.y - anclaB.y, a.z - anclaB.z }));

        var objeto = new GameObject("Sonido de la vuelta");
        objeto.transform.SetParent(transform, false);
        fuente = objeto.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.spatialBlend = 1f;
        fuente.rolloffMode = AudioRolloffMode.Linear;
        fuente.minDistance = 1f;
    }

    void Update()
    {
        if (noche == null || !noche.Empezo || vueltas.Count == 0)
            return;
        if (!empezo)
        {
            empezo = true;
            PonerVuelta(0);
        }
        Mirar();
        if (!elias.Libre)
            return;
        var pies = PiesEnBlender();
        if (Dentro(pies - anclaB, abajoDesde, abajoHasta) && !VePuertaB())
            Saltar();
        else if (esperandoLlegada && Dentro(pies, largoDesde, largoHasta))
            Llegar();
    }

    // ------------------------------------------------------------------------------------
    // El salto de una escalera a la otra
    // ------------------------------------------------------------------------------------

    /// <summary>Si Elías ve algo de la puerta de arriba de la B (la hoja o el vano, por si está abierta).</summary>
    bool VePuertaB()
    {
        if (puertaB != null && puertaB.gameObject.activeInHierarchy && elias.Ve(puertaB.bounds.center, -0.1f))
            return true;
        foreach (var p in new[] { new Vector3(0f, -0.05f, 1.05f), new Vector3(-0.4f, -0.05f, 1.9f), new Vector3(0.4f, -0.05f, 1.9f),
                                  new Vector3(-0.4f, -0.05f, 0.3f), new Vector3(0.4f, -0.05f, 0.3f) })
            if (elias.Ve(AlMundo(anclaB + p), -0.1f))
                return true;
        return false;
    }

    void Saltar()
    {
        var cuerpo = elias.GetComponent<CharacterController>();
        cuerpo.enabled = false;
        elias.transform.position += salto;
        cuerpo.enabled = true;
        saltos++;

        // A la vuelta siguiente, si vio la diferencia; si no, se repite más notoria.
        var v = vueltas[Actual];
        bool vio = !v.mirables.Exists(m => m.esLaDiferencia) || v.mirables.Exists(m => m.esLaDiferencia && m.visto);
        if (v.hayQueTomarLaCamara && (camara == null || !camara.Tiene))
            vio = false; // se fue sin la Polaroid: sin ella, la vuelta 4 no tiene salida
        if (abstinencia != null && abstinencia.BajoElEfecto)
            PonerVuelta(Actual); // no vio nada: el pasillo estaba limpio
        else if (vio && Actual + 1 < vueltas.Count)
        {
            Repeticiones = 0;
            PonerVuelta(Actual + 1);
        }
        else
        {
            Repeticiones++;
            PonerVuelta(Actual);
        }
        esperandoLlegada = true;
    }

    /// <summary>Elías sale de la escalera A al pasillo largo: piensa algo y empieza lo que espera su llegada.</summary>
    void Llegar()
    {
        esperandoLlegada = false;
        bool limpio = abstinencia != null && abstinencia.BajoElEfecto;
        string texto = saltos == 1 ? primeraLlegada
                     : limpio || Repeticiones == 0 ? null
                     : Repeticiones == 1 ? repetida : repetidaOtraVez;
        if (pensamientos != null && !string.IsNullOrEmpty(texto))
            pensamientos.Pensar(texto);
        var v = vueltas[Actual];
        if (v.sonido != null && v.alLlegar)
            sonando = StartCoroutine(Sonar(v, Repeticiones));
        if (v.telefono != null)
        {
            v.telefono.vueltas = v.veces * (Repeticiones > 0 ? 2 : 1);
            v.telefono.Sonar();
        }
        v.alSalirAlPasillo?.Invoke();
    }

    /// <summary>
    /// Tomás atrapó a Elías (vuelta 5) y lo dejó al pie de la escalera A: la vuelta empieza de
    /// nuevo cuando vuelva a salir al pasillo largo. Es el último punto de guardado (6.7).
    /// </summary>
    public void Reintentar() => esperandoLlegada = true;

    // ------------------------------------------------------------------------------------
    // Las vueltas
    // ------------------------------------------------------------------------------------

    void PonerVuelta(int n)
    {
        if (sonando != null)
            StopCoroutine(sonando);
        if (parpadeando != null)
            StopCoroutine(parpadeando);
        sonando = parpadeando = null;
        restaurar?.Invoke();
        restaurar = null;
        fuente.Stop();
        if (vueltas[Actual].telefono != null)
            vueltas[Actual].telefono.Callar(); // si todavía suena, es una llamada perdida
        foreach (var b in vueltas[Actual].desactivar)
            if (b != null)
                b.enabled = true;
        revelada = false;

        Actual = n;
        Partida.EmpezarVuelta(n);
        var v = vueltas[n];
        foreach (var m in v.mirables)
        {
            m.visto = false;
            m.mirando = 0f;
        }
        // Lo que se ve: bajo el efecto, el pasillo sigue limpio y la vuelta queda para después del bajón.
        pasillo.estadoNormal = v.estado;
        if (abstinencia == null || !abstinencia.BajoElEfecto)
            pasillo.Poner(v.estado); // también deja las luces como son en esta vuelta
        if (v.sonido != null && !v.alLlegar)
            sonando = StartCoroutine(Sonar(v, Repeticiones));
        if (Repeticiones > 0 && v.parpadea != null)
            parpadeando = StartCoroutine(Parpadear(v, Repeticiones));
        foreach (var b in v.desactivar)
            if (b != null)
                b.enabled = false;
        v.alPonerse?.Invoke();
    }

    /// <summary>Si la vuelta de ahora es la que se ve (bajo el efecto, no).</summary>
    bool SeVe(Vuelta v) => pasillo.Actual == v.estado || (revelada && pasillo.Actual == v.estadoRevelado);

    // ------------------------------------------------------------------------------------
    // La Polaroid
    // ------------------------------------------------------------------------------------

    readonly Dictionary<GameObject, bool> antesDeLaVerdad = new Dictionary<GameObject, bool>();

    /// <summary>
    /// Mientras la Polaroid dibuja una foto (con <paramref name="si"/>), el pasillo queda como en la
    /// vuelta 0: lo que cambia en cada vuelta no es real. Después, vuelve a como estaba. Solo cambia
    /// qué grupos de las vueltas se ven, en el mismo cuadro: la cámara del juego no lo ve.
    /// </summary>
    public void Verdad(bool si)
    {
        if (!si)
        {
            foreach (var par in antesDeLaVerdad)
                par.Key.SetActive(par.Value);
            antesDeLaVerdad.Clear();
            return;
        }
        var ocultas = pasillo.Ocultas(vueltas[0].estado);
        foreach (Transform grupo in pasillo.modelo)
            if (grupo.name.StartsWith("Vuelta"))
            {
                antesDeLaVerdad[grupo.gameObject] = grupo.gameObject.activeSelf;
                grupo.gameObject.SetActive(Array.IndexOf(ocultas, grupo.name) < 0);
            }
    }

    /// <summary>
    /// Si la foto que va a sacar <paramref name="lente"/> revela la diferencia de esta vuelta: está
    /// en el cuadro (no en el borde), a menos de distanciaFoto y sin nada que la tape.
    /// </summary>
    public bool FotoRevela(Camera lente)
    {
        if (!FaltaRevelar || !SeVe(vueltas[Actual]))
            return false;
        var m = vueltas[Actual].mirables.Find(x => x.esLaDiferencia);
        if (m == null)
            return false;
        var punto = AlMundo(m.lugar);
        var v = lente.WorldToViewportPoint(punto);
        if (v.z <= 0f || v.z > distanciaFoto || v.x < 0.1f || v.x > 0.9f || v.y < 0.1f || v.y > 0.9f)
            return false;
        return !Physics.Linecast(lente.transform.position, punto, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    /// <summary>La foto de la diferencia terminó de revelarse: el pasillo queda como en la foto.</summary>
    public void Revelar()
    {
        if (!FaltaRevelar)
            return;
        var v = vueltas[Actual];
        revelada = true;
        foreach (var m in v.mirables)
            if (m.esLaDiferencia)
                m.visto = true;
        pasillo.estadoNormal = v.estadoRevelado;
        if (abstinencia == null || !abstinencia.BajoElEfecto)
            pasillo.Poner(v.estadoRevelado);
        if (pensamientos != null && !string.IsNullOrEmpty(v.pensamientoRevelado))
            pensamientos.Pensar(v.pensamientoRevelado);
    }

    void Mirar()
    {
        if (!elias.Libre || Fundido.Oscuridad > 0f)
            return;
        var v = vueltas[Actual];
        if (SeVe(v))
            foreach (var m in v.mirables)
                Revisar(m, v.mirables);
        foreach (var m in siempre)
            Revisar(m, siempre);
    }

    /// <summary>
    /// Si Elías mira <paramref name="m"/> el tiempo suficiente, piensa su frase. Las demás de la
    /// misma lista con la misma frase quedan vistas también (la mancha y el charco de la vuelta 2),
    /// para que no la piense dos veces.
    /// </summary>
    void Revisar(Mirable m, List<Mirable> lista)
    {
        if (m.visto || (m.soloSiEsta != null && !m.soloSiEsta.activeInHierarchy) || (m.hastaLaVuelta >= 0 && Actual > m.hastaLaVuelta))
            return;
        var punto = AlMundo(m.lugar);
        bool mira = Vector3.Distance(elias.camara.position, punto) <= m.distancia && elias.Ve(punto, margenMirada);
        m.mirando = mira ? m.mirando + Time.deltaTime : 0f;
        if (m.mirando < tiempoMirando)
            return;
        foreach (var otra in lista)
            if (otra == m || (!string.IsNullOrEmpty(m.pensamiento) && otra.pensamiento == m.pensamiento))
                otra.visto = true;
        if (pensamientos != null && !string.IsNullOrEmpty(m.pensamiento))
            pensamientos.Pensar(m.pensamiento);
    }

    /// <summary>
    /// El sonido de la vuelta: el goteo, de vez en cuando; el teléfono, en bucle hasta que se
    /// cansa. Si la vuelta se repite, más fuerte y más seguido (o más largo). Bajo el efecto calla.
    /// </summary>
    IEnumerator Sonar(Vuelta v, int repeticiones)
    {
        fuente.transform.position = AlMundo(v.lugarSonido);
        fuente.maxDistance = v.alcance;
        fuente.pitch = 1f;
        bool notoria = repeticiones > 0;
        if (v.cadaCuanto == Vector2.zero)
        {
            fuente.clip = v.sonido;
            fuente.loop = true;
            fuente.volume = Mathf.Min(1f, v.volumen * (notoria ? 1.3f : 1f));
            int veces = v.veces * (notoria ? 2 : 1);
            float falta = veces > 0 ? v.sonido.length * veces : float.PositiveInfinity;
            fuente.Play();
            while (falta > 0f)
            {
                bool seVe = SeVe(v);
                if (seVe && !fuente.isPlaying)
                    fuente.UnPause();
                else if (!seVe && fuente.isPlaying)
                    fuente.Pause();
                if (seVe)
                    falta -= Time.deltaTime;
                yield return null;
            }
            fuente.Stop();
            yield break;
        }
        fuente.loop = false;
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(v.cadaCuanto.x, v.cadaCuanto.y) * (notoria ? 0.55f : 1f));
            if (!SeVe(v))
                continue;
            fuente.pitch = Random.Range(0.9f, 1.12f);
            fuente.PlayOneShot(v.sonido, Mathf.Min(1f, v.volumen * (notoria ? 1.4f : 1f)));
        }
    }

    /// <summary>
    /// Una luz cerca de la diferencia que falla: rachas de parpadeos (un foco quemado que se
    /// prende un instante, uno prendido que se corta). Con más repeticiones, rachas más seguidas.
    /// </summary>
    IEnumerator Parpadear(Vuelta v, int repeticiones)
    {
        var luz = v.parpadea;
        bool normal = luz.enabled;
        var material = v.bombilla != null ? v.bombilla.sharedMaterial : null;
        if (!normal && v.comoEsta != null)
        {
            luz.color = v.comoEsta.color;
            luz.intensity = v.comoEsta.intensity;
            luz.range = v.comoEsta.range;
        }

        void Poner(bool alReves)
        {
            luz.enabled = alReves ? !normal : normal;
            if (v.bombilla != null && v.bombillaAlReves != null)
                v.bombilla.sharedMaterial = alReves ? v.bombillaAlReves : material;
        }

        // Unity no corre los finally de una corrutina detenida: la vuelta siguiente la deja como estaba.
        restaurar = () => Poner(false);
        while (true)
        {
            yield return new WaitForSeconds(repeticiones >= 2 ? Random.Range(0.8f, 2.5f) : Random.Range(3f, 7f));
            if (!SeVe(v))
                continue;
            for (int i = Random.Range(3, 8); i > 0; i--)
            {
                Poner(true);
                yield return new WaitForSeconds(Random.Range(0.04f, 0.14f));
                Poner(false);
                yield return new WaitForSeconds(Random.Range(0.04f, 0.22f));
            }
        }
    }
}
