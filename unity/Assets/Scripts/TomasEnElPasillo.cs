using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Random = UnityEngine.Random;

/// <summary>
/// Tomás muerto en la vuelta 5 de la Noche 2 (sección 5; 6.7): las escondidas. Con los focos
/// apagados, espera frente al elevador abierto, de espaldas, a contraluz de la cabina. Cuando Elías
/// sale al pasillo largo, cuenta hasta diez como en las escondidas de niños («…ocho, nueve, diez.
/// ¡Listo o no, ahí voy!») y sale a buscarlo por un recorrido fijo (recorrido): el pasillo, el 4C,
/// la escalera A, el tramo corto con el cuarto de limpieza y la escalera B.
///
/// Si ve a Elías, lo persigue, más rápido; si lo pierde de vista un rato, sigue buscando. Escondido
/// (Escondite) no lo ve, salvo que lo haya visto meterse: entonces va derecho al escondite y lo saca.
/// Tampoco si lo oye respirar al pasar cerca: Elías puede contener la respiración (Aliento).
/// Si lo atrapa, el recuerdo de aquella noche y Elías vuelve al pie de la escalera A (el último punto
/// de guardado, 6.7): la vuelta empieza de nuevo cuando sale otra vez al pasillo largo. Cuando
/// termina de buscar, entra al elevador y, en cuanto Elías no lo mira, ya no está.
///
/// Camina con un NavMeshAgent sobre una navegación que se arma en el momento con las colisiones
/// del pasillo (con un agente angosto, para que pase por las puertas). Sus animaciones son las de
/// tomas.py (contar, buscar, caminar_muerto, perseguir), en el lugar: lo mueve el agente.
/// Va en el modelo de Tomás (tomas.fbx) puesto en la escena, apagado hasta la vuelta 5.
/// </summary>
[RequireComponent(typeof(Animator))]
public class TomasEnElPasillo : MonoBehaviour
{
    public Elias elias;
    [Tooltip("Los mundos del pasillo: bajo el efecto se ve vivo.")]
    public EstadosDelMundo mundo;
    public VueltasDelPasillo vueltas;
    public Pensamientos pensamientos;
    [Tooltip("La raíz del pasillo: los lugares están en sus coordenadas de Blender.")]
    public Transform espacio;
    [Tooltip("tomas_escena.json: los estados (textura, formas, la Polaroid).")]
    public TextAsset datos;
    [Tooltip("Las texturas de los estados (tomas_estado0 a tomas_estado4).")]
    public Texture2D[] texturas;

    [Header("Animaciones (clips de tomas.fbx)")]
    public AnimationClip contar;
    public AnimationClip buscar;
    public AnimationClip caminar;
    public AnimationClip perseguir;

    [Header("Sonidos")]
    [Tooltip("voz_tomas_contando: un número por segundo y «¡Listo o no, ahí voy!».")]
    public AudioClip voz;
    [Tooltip("Segundo de la voz en que termina de contar y sale a buscar.")]
    public float terminaDeContar = 12.8f;
    [Tooltip("paso_arrastrado: un paso (dos por cada vuelta de la animación).")]
    public AudioClip paso;
    [Tooltip("atrapado: el recuerdo de aquella noche.")]
    public AudioClip atrapado;

    [Header("Las escondidas (coordenadas de Blender)")]
    [Tooltip("Dónde cuenta: frente al elevador, de espaldas al pasillo.")]
    public Vector3 dondeCuenta = new Vector3(17.25f, -1.0f, 0f);
    [Tooltip("La cabina del elevador: al final entra ahí y ya no está.")]
    public Vector3 cabina = new Vector3(18.6f, -1.04f, 0f);
    [Tooltip("Por dónde busca, en orden, y cuántos segundos se queda mirando en cada lugar.")]
    public List<Parada> recorrido = new List<Parada>();
    public float velocidadBuscando = 0.5f;
    public float velocidadPersiguiendo = 1.05f;
    [Tooltip("Hasta cuántos metros ve a Elías, y en qué ángulo (grados, de lado a lado).")]
    public float alcanceVista = 9f;
    public float anguloVista = 110f;
    [Tooltip("A cuántos metros lo atrapa.")]
    public float distanciaAtrapa = 0.8f;
    [Tooltip("Cuántos segundos sin verlo hasta que sigue buscando.")]
    public float olvida = 5f;
    [Tooltip("Si lo vio hasta tantos segundos antes de que quedara escondido, sabe dónde está.")]
    public float loVioMeterse = 1.2f;
    [Tooltip("Cuántos segundos seguidos tiene que oír respirar a Elías escondido para ir a sacarlo " +
             "(hasta dónde se lo oye lo dice Aliento.Ruido).")]
    public float oyeDurante = 0.6f;
    [Tooltip("Lo que piensa Elías cuando Tomás se fue (ya afuera del escondite).")]
    public string seFue = "Se fue. El elevador sigue abierto.";

    [Header("Si lo atrapa")]
    [Tooltip("Dónde vuelve Elías (los pies, en Blender): al pie de la escalera A, frente a su puerta.")]
    public Vector3 volverA = new Vector3(1.5f, -2.8f, 0f);
    [Tooltip("Hacia dónde mira ahí (Blender): la puerta de la escalera, el pasillo.")]
    public Vector3 mirandoHacia = new Vector3(0f, 1f, 0f);

    [Serializable]
    public class Parada
    {
        public Vector3 lugar;
        [Tooltip("Cuántos segundos se queda buscando ahí (0: sigue de largo).")]
        public float mira;
    }

    /// <summary>Si ya terminó de buscar y se fue.</summary>
    public bool SeFue { get; private set; }

    enum Anim { Contar, Buscar, Caminar, Perseguir }

    [NonSerialized] EscenaBlender escena;
    NavMeshAgent agente;
    NavMeshDataInstance navegacion;
    PlayableGraph grafo;
    AnimationMixerPlayable mezcla;
    readonly AnimationClipPlayable[] clips = new AnimationClipPlayable[4];
    Anim anim;
    Transform cabeza;
    AudioSource boca, pies, recuerdo;
    float paraElPaso, vistoPorUltimaVez = float.NegativeInfinity, oido;
    Aliento aliento;
    Coroutine juego;
    readonly Dictionary<Renderer, string> materiales = new Dictionary<Renderer, string>();
    NavMeshBuildSettings? ajustes;

    static Vector3 B(Vector3 v) => EscenaBlender.DeBlender(new[] { v.x, v.y, v.z });
    Vector3 AlMundo(Vector3 blender) => espacio.TransformPoint(B(blender));
    Vector3 Direccion(Vector3 blender) => espacio.TransformDirection(B(blender));

    void Awake()
    {
        escena = JsonUtility.FromJson<EscenaBlender>(datos.text);
        aliento = elias.GetComponent<Aliento>();
        cabeza = Array.Find(GetComponentsInChildren<Transform>(true), t => t.name == "Head");
        boca = Fuente(cabeza.gameObject, 2f, 26f);
        pies = Fuente(gameObject, 1f, 12f);
        // El recuerdo suena en la cabeza de Elías, no en el pasillo
        recuerdo = gameObject.AddComponent<AudioSource>();
        recuerdo.spatialBlend = 0f;
        recuerdo.playOnAwake = false;
        agente = GetComponent<NavMeshAgent>();
        if (agente == null)
            agente = gameObject.AddComponent<NavMeshAgent>();
        agente.enabled = false;
        var animator = GetComponent<Animator>();
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        // En el pasillo no hay sondas de luz (las del 4B están del otro lado de la pared y lo apagarían)
        foreach (var r in GetComponentsInChildren<Renderer>(true))
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
    }

    static AudioSource Fuente(GameObject donde, float min, float max)
    {
        var f = donde.AddComponent<AudioSource>();
        f.spatialBlend = 1f;
        f.rolloffMode = AudioRolloffMode.Linear;
        f.minDistance = min;
        f.maxDistance = max;
        f.playOnAwake = false;
        return f;
    }

    void OnDisable()
    {
        juego = null;
        // Que al volver a prenderlo no busque una navegación que ya no está (se arma en Preparar)
        if (agente != null)
            agente.enabled = false;
        if (grafo.IsValid())
            grafo.Destroy();
        if (navegacion.valid)
            navegacion.Remove();
    }

    // ------------------------------------------------------------------------------------
    // Lo que llama la vuelta 5 (VueltasDelPasillo)
    // ------------------------------------------------------------------------------------

    /// <summary>
    /// La vuelta 5 empieza (Elías baja por la escalera): Tomás espera frente al elevador, de
    /// espaldas, quieto. Va después de abrir el elevador: la navegación se arma con él abierto.
    /// </summary>
    public void Preparar()
    {
        if (juego != null)
            StopCoroutine(juego);
        juego = null;
        SeFue = false;
        vistoPorUltimaVez = float.NegativeInfinity;
        gameObject.SetActive(true);
        boca.Stop();
        pies.Stop();
        Aspecto();
        Animaciones();
        Navegacion();
        agente.enabled = true;
        agente.Warp(AlMundo(dondeCuenta));
        agente.isStopped = true;
        agente.updateRotation = false;
        // De espaldas al pasillo: mirando al elevador (+X de Blender)
        transform.rotation = Quaternion.LookRotation(Direccion(Vector3.right), Vector3.up);
        Animar(Anim.Contar, inmediato: true);
        clips[(int)Anim.Contar].SetTime(0);
        clips[(int)Anim.Contar].SetSpeed(0);
    }

    /// <summary>Elías salió al pasillo largo: empiezan las escondidas.</summary>
    public void Contar()
    {
        if (!isActiveAndEnabled || SeFue || juego != null)
            return;
        juego = StartCoroutine(Escondidas());
    }

    // ------------------------------------------------------------------------------------
    // Las escondidas
    // ------------------------------------------------------------------------------------

    IEnumerator Escondidas()
    {
        bool atrapo = false;
        clips[(int)Anim.Contar].SetSpeed(1);
        boca.PlayOneShot(voz);
        for (float t = 0f; t < terminaDeContar; t += Time.deltaTime)
        {
            if (Cerca(distanciaAtrapa + 0.3f)) // se le acercó mientras contaba
            {
                yield return Atrapar();
                yield break;
            }
            yield return null;
        }
        // Mientras contaba, Elías pudo abrir puertas (la del 4C): la navegación se vuelve a armar
        Navegacion();
        yield return Girar(Quaternion.LookRotation(Direccion(Vector3.left), Vector3.up), 1.2f);

        foreach (var parada in recorrido)
        {
            yield return Ir(AlMundo(parada.lugar), r => atrapo = r);
            if (atrapo)
                yield break;
            if (parada.mira <= 0f)
                continue;
            agente.isStopped = true;
            Animar(Anim.Buscar);
            for (float t = 0f; t < parada.mira; t += Time.deltaTime)
            {
                if (Ve())
                {
                    yield return Perseguir(r => atrapo = r);
                    if (atrapo)
                        yield break;
                    break;
                }
                if (Cerca(distanciaAtrapa))
                {
                    yield return Atrapar();
                    yield break;
                }
                if (Oye())
                {
                    yield return LoOyo(r => atrapo = r);
                    if (atrapo)
                        yield break;
                    break;
                }
                yield return null;
            }
        }

        // Se va: entra a la cabina y, en cuanto Elías no lo mira, ya no está.
        yield return Ir(AlMundo(cabina), r => atrapo = r);
        if (atrapo)
            yield break;
        agente.isStopped = true;
        Animar(Anim.Buscar);
        for (float sinVerlo = 0f; sinVerlo < 0.2f;)
        {
            sinVerlo = elias.Ve(cabeza.position, 0f) || elias.Ve(transform.position + Vector3.up * 0.9f, 0f) ? 0f : sinVerlo + Time.deltaTime;
            yield return null;
        }
        SeFue = true;
        juego = null;
        if (pensamientos != null && !string.IsNullOrEmpty(seFue))
            elias.StartCoroutine(PensarQueSeFue());
        gameObject.SetActive(false);
    }

    /// <summary>Cuando Elías sale del escondite (o enseguida, si no estaba escondido).</summary>
    IEnumerator PensarQueSeFue()
    {
        while (Escondite.Usado != null || !elias.Libre)
            yield return null;
        yield return new WaitForSeconds(1.5f);
        pensamientos.Pensar(seFue);
    }

    /// <summary>Camina hasta <paramref name="destino"/>. Si en el camino ve a Elías, lo persigue.</summary>
    IEnumerator Ir(Vector3 destino, Action<bool> atrapo)
    {
        Caminar(velocidadBuscando, Anim.Caminar);
        agente.SetDestination(destino);
        float quieto = 0f;
        for (float t = 0f; t < 60f; t += Time.deltaTime)
        {
            if (Ve())
            {
                bool a = false;
                yield return Perseguir(r => a = r);
                if (a)
                {
                    atrapo(true);
                    yield break;
                }
                Caminar(velocidadBuscando, Anim.Caminar);
                agente.SetDestination(destino);
            }
            if (Cerca(distanciaAtrapa)) // se lo choca de espaldas
            {
                yield return Atrapar();
                atrapo(true);
                yield break;
            }
            if (Oye())
            {
                bool a = false;
                yield return LoOyo(r => a = r);
                if (a)
                {
                    atrapo(true);
                    yield break;
                }
                Caminar(velocidadBuscando, Anim.Caminar);
                agente.SetDestination(destino);
            }
            if (!agente.pathPending && agente.remainingDistance <= 0.3f)
                break;
            // Si no puede llegar (una puerta cerrada), se queda donde termina el camino
            quieto = agente.velocity.sqrMagnitude < 0.01f && !agente.pathPending ? quieto + Time.deltaTime : 0f;
            if (quieto > 1.5f)
                break;
            yield return null;
        }
        atrapo(false);
    }

    /// <summary>
    /// Lo persigue mientras lo vea (y un rato más). Si se esconde a la vista, va a sacarlo; si se
    /// esconde sin que lo vea, lo perdió. Avisa si lo atrapó.
    /// </summary>
    IEnumerator Perseguir(Action<bool> atrapo)
    {
        Caminar(velocidadPersiguiendo, Anim.Perseguir);
        float sinVerlo = 0f, nuevo = 0f;
        while (sinVerlo < olvida)
        {
            if (Escondite.AlguienEscondido)
            {
                if (Escondite.Usado != null && Time.time - vistoPorUltimaVez < loVioMeterse)
                {
                    yield return Sacarlo(Escondite.Usado, atrapo);
                    yield break;
                }
                break;
            }
            nuevo -= Time.deltaTime;
            if (nuevo <= 0f)
            {
                agente.SetDestination(elias.transform.position);
                nuevo = 0.2f;
            }
            if (Cerca(distanciaAtrapa))
            {
                yield return Atrapar();
                atrapo(true);
                yield break;
            }
            sinVerlo = Ve() ? 0f : sinVerlo + Time.deltaTime;
            yield return null;
        }
        atrapo(false);
    }

    /// <summary>
    /// Oyó a Elías respirar en el escondite: se detiene, gira hacia el escondite y va a sacarlo,
    /// rápido. Si Elías sale antes, lo vuelve a buscar.
    /// </summary>
    IEnumerator LoOyo(Action<bool> atrapo)
    {
        oido = 0f;
        var escondite = Escondite.Usado;
        if (escondite == null)
        {
            atrapo(false);
            yield break;
        }
        var hacia = Vector3.ProjectOnPlane(escondite.transform.position - transform.position, Vector3.up);
        if (hacia.sqrMagnitude > 0.01f)
            yield return Girar(Quaternion.LookRotation(hacia, Vector3.up), 0.5f);
        Caminar(velocidadPersiguiendo, Anim.Perseguir);
        yield return Sacarlo(escondite, atrapo);
    }

    /// <summary>Lo vio meterse: va derecho al escondite y lo atrapa ahí (o al salir).</summary>
    IEnumerator Sacarlo(Escondite escondite, Action<bool> atrapo)
    {
        agente.SetDestination(escondite.transform.position);
        for (float t = 0f; t < 20f; t += Time.deltaTime)
        {
            if (Escondite.Usado != escondite)
                break; // salió y se fue: lo vuelve a buscar
            float d = Vector3.ProjectOnPlane(elias.transform.position - transform.position, Vector3.up).magnitude;
            bool llego = !agente.pathPending && agente.remainingDistance <= 0.35f;
            if (d < distanciaAtrapa + 0.5f || (llego && d < 1.8f))
            {
                yield return Atrapar();
                atrapo(true);
                yield break;
            }
            yield return null;
        }
        atrapo(false);
    }

    /// <summary>
    /// Lo atrapó: el recuerdo de aquella noche, todo negro, y Elías vuelve al pie de la escalera A.
    /// Lo que estaba haciendo se corta (Elias.Interrumpir).
    /// </summary>
    IEnumerator Atrapar()
    {
        agente.isStopped = true;
        Animar(Anim.Buscar);
        juego = null;
        bool listo = false;
        elias.Interrumpir();
        elias.StartCoroutine(elias.Escena(Recuerdo(() => listo = true)));
        while (!listo)
            yield return null;
    }

    IEnumerator Recuerdo(Action listo)
    {
        boca.Stop();
        recuerdo.PlayOneShot(atrapado);
        Fundido.Poner(1f);
        Escondite.Nadie();
        elias.quieto = false;
        yield return new WaitForSeconds(Mathf.Max(2.5f, atrapado != null ? atrapado.length - 1f : 0f));
        var cuerpo = elias.GetComponent<CharacterController>();
        cuerpo.enabled = false;
        elias.transform.SetPositionAndRotation(AlMundo(volverA), Quaternion.LookRotation(Direccion(mirandoHacia), Vector3.up));
        cuerpo.enabled = true;
        elias.camara.localPosition = new Vector3(0f, elias.alturaOjos, 0f);
        elias.camara.localRotation = Quaternion.identity;
        Preparar();
        if (vueltas != null)
            vueltas.Reintentar();
        listo();
        yield return new WaitForSeconds(0.6f);
        yield return Fundido.A(0f, 1.8f);
    }

    IEnumerator Girar(Quaternion hacia, float duracion)
    {
        agente.isStopped = true;
        Animar(Anim.Buscar);
        var desde = transform.rotation;
        for (float t = 0f; t < duracion; t += Time.deltaTime)
        {
            transform.rotation = Quaternion.Slerp(desde, hacia, Mathf.SmoothStep(0f, 1f, t / duracion));
            yield return null;
        }
        transform.rotation = hacia;
    }

    void Caminar(float velocidad, Anim a)
    {
        agente.speed = velocidad;
        agente.angularSpeed = 240f;
        agente.acceleration = 4f;
        agente.updateRotation = true;
        agente.isStopped = false;
        Animar(a);
    }

    /// <summary>Si ve a Elías: dentro de su vista, cerca y sin nada en el medio. Escondido, no.</summary>
    bool Ve()
    {
        if (Escondite.AlguienEscondido)
            return false;
        var ojos = cabeza.position;
        var objetivo = elias.camara.position;
        var hacia = objetivo - ojos;
        if (hacia.magnitude > alcanceVista)
            return false;
        if (Vector3.Angle(transform.forward, Vector3.ProjectOnPlane(hacia, Vector3.up)) > anguloVista / 2f)
            return false;
        bool ve = !Physics.Linecast(ojos, objetivo, out var golpe, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                  || golpe.collider.transform.IsChildOf(elias.transform);
        if (ve)
            vistoPorUltimaVez = Time.time;
        return ve;
    }

    /// <summary>
    /// Si oye a Elías respirar en el escondite: más cerca de lo que se lo oye (Aliento.Ruido), un rato
    /// seguido (oyeDurante). Contenido el aire, no lo oye; si jadea, desde lejos. Va una vez por cuadro.
    /// </summary>
    bool Oye()
    {
        if (aliento == null || !Escondite.AlguienEscondido || Escondite.Usado == null)
        {
            oido = 0f;
            return false;
        }
        bool cerca = Vector3.Distance(cabeza.position, elias.camara.position) < aliento.Ruido;
        oido = cerca ? oido + Time.deltaTime : Mathf.Max(0f, oido - Time.deltaTime);
        return oido >= oyeDurante;
    }

    bool Cerca(float distancia) =>
        !Escondite.AlguienEscondido &&
        Vector3.ProjectOnPlane(elias.transform.position - transform.position, Vector3.up).magnitude < distancia &&
        Mathf.Abs(elias.transform.position.y - transform.position.y) < 1f;

    // ------------------------------------------------------------------------------------
    // Cómo se ve, cómo se mueve y por dónde camina
    // ------------------------------------------------------------------------------------

    void Update()
    {
        if (!grafo.IsValid())
            return;
        // Las animaciones se mezclan de a poco
        for (int i = 0; i < clips.Length; i++)
        {
            float w = Mathf.MoveTowards(mezcla.GetInputWeight(i), i == (int)anim ? 1f : 0f, Time.deltaTime / 0.3f);
            mezcla.SetInputWeight(i, w);
        }
        // Los pasos: dos por vuelta de la animación
        if (agente.enabled && !agente.isStopped && agente.velocity.magnitude > 0.1f && paso != null)
        {
            float ciclo = anim == Anim.Perseguir ? perseguir.length : caminar.length;
            paraElPaso -= Time.deltaTime;
            if (paraElPaso <= 0f)
            {
                pies.pitch = Random.Range(0.9f, 1.1f);
                pies.PlayOneShot(paso, anim == Anim.Perseguir ? 0.9f : 0.65f);
                paraElPaso = ciclo / 2f;
            }
        }
    }

    void Animar(Anim a, bool inmediato = false)
    {
        anim = a;
        if (!inmediato || !mezcla.IsValid())
            return;
        for (int i = 0; i < clips.Length; i++)
            mezcla.SetInputWeight(i, i == (int)a ? 1f : 0f);
    }

    void Animaciones()
    {
        if (grafo.IsValid())
            return;
        grafo = PlayableGraph.Create("Tomás en el pasillo");
        grafo.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        mezcla = AnimationMixerPlayable.Create(grafo, 4);
        var lista = new[] { contar, buscar, caminar, perseguir };
        for (int i = 0; i < lista.Length; i++)
        {
            clips[i] = AnimationClipPlayable.Create(grafo, lista[i]);
            grafo.Connect(clips[i], 0, mezcla, i);
        }
        AnimationPlayableOutput.Create(grafo, "Tomás", GetComponent<Animator>()).SetSourcePlayable(mezcla);
        grafo.Play();
    }

    /// <summary>
    /// La navegación del pasillo, el 4C, el cuarto de limpieza y la cabina, con las colisiones de
    /// ahora (las puertas como están). El agente es angosto (25 cm) para pasar por las puertas.
    /// </summary>
    void Navegacion()
    {
        if (ajustes == null)
        {
            var nuevos = NavMesh.CreateSettings(); // un tipo de agente nuevo: créalo una sola vez
            nuevos.agentRadius = 0.25f;
            nuevos.agentHeight = 1.75f;
            nuevos.agentClimb = 0.2f;
            nuevos.agentSlope = 30f;
            ajustes = nuevos;
        }
        // Del fondo del pasillo (detrás de la escalera A) a la cabina, y del muro del 4B a la escalera B
        Vector3 a = AlMundo(new Vector3(0.5f, -8.2f, -0.6f)), b = AlMundo(new Vector3(19.6f, -0.05f, 2.4f));
        var limites = new Bounds((a + b) / 2f, new Vector3(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y), Mathf.Abs(b.z - a.z)));
        var marcas = new List<NavMeshBuildMarkup>
        {
            new NavMeshBuildMarkup { root = elias.transform, ignoreFromBuild = true },
            new NavMeshBuildMarkup { root = transform, ignoreFromBuild = true },
        };
        var fuentes = new List<NavMeshBuildSource>();
        NavMeshBuilder.CollectSources(limites, Physics.DefaultRaycastLayers, NavMeshCollectGeometry.PhysicsColliders, 0, marcas, fuentes);
        var datosNav = NavMeshBuilder.BuildNavMeshData(ajustes.Value, fuentes, limites, Vector3.zero, Quaternion.identity);
        // La nueva antes de sacar la vieja, para que el agente no quede en el aire
        var vieja = navegacion;
        navegacion = NavMesh.AddNavMeshData(datosNav);
        if (vieja.valid)
            vieja.Remove();
        if (agente.enabled)
            agente.Warp(transform.position);
        agente.agentTypeID = ajustes.Value.agentTypeID;
        agente.radius = 0.25f;
        agente.height = 1.75f;
        agente.stoppingDistance = 0.2f;
        agente.autoBraking = true;
        agente.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
    }

    /// <summary>Recién muerto (estado 2); bajo el efecto, vivo y sonriente (estado 0).</summary>
    void Aspecto()
    {
        var estado = escena.BuscarEstado(mundo != null && mundo.Actual == "efecto" ? "estado0" : "estado2");
        if (estado == null)
            return;
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            // El nombre del material del FBX (el de la copia que se cambia termina en "(Instance)")
            if (!materiales.TryGetValue(r, out var nombre))
                materiales[r] = nombre = r.sharedMaterial.name;
            var m = Array.Find(estado.materiales, x => x.nombre == nombre);
            var tex = m == null ? null : Array.Find(texturas, t => t != null && t.name == m.textura);
            if (tex != null)
                r.material.SetTexture("_BaseMap", tex);
            if (r is SkinnedMeshRenderer piel && estado.formas != null)
                foreach (var f in estado.formas)
                {
                    int i = piel.sharedMesh.GetBlendShapeIndex(f.forma);
                    if (i >= 0)
                        piel.SetBlendShapeWeight(i, f.valor * 100f);
                }
            if (estado.objetos_ocultos != null)
                r.gameObject.SetActive(Array.IndexOf(estado.objetos_ocultos, r.name) < 0);
        }
    }
}
