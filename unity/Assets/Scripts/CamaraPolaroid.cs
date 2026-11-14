using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// La Polaroid de Tomás en las manos de Elías (6.4). Con el botón de sacar una foto
/// (Elias.QuiereSacarFoto), Elías levanta la cámara con las dos manos y dispara, con flash; la
/// foto sale por adelante, la saca con la derecha y la mira mientras se revela (el clip
/// sacar_foto, llevado a donde está Elías y hacia donde mira). La película es poca: cuando se
/// acaba, Elías lo piensa y no pasa nada más.
///
/// La foto muestra lo que es real: se dibuja con el pasillo en su vuelta 0, sin lo que cambia en
/// cada vuelta (VueltasDelPasillo.Verdad). Si en el cuadro está la diferencia que una foto revela
/// (en la vuelta 4, donde estaba la puerta de la escalera B), cuando la foto termina de
/// revelarse el pasillo cambia: la puerta está ahí (VueltasDelPasillo.Revelar).
///
/// La cámara en la mano es la de la repisa (PolaroidInteractiva la guarda aquí). La foto se arma
/// aquí, igual que en Blender (crear_foto en brazos_animaciones.py: 8,8 x 10,7 cm, con la imagen
/// hacia el +Y de Blender), y su imagen es lo que dibujó el lente. Va en Elías.
/// </summary>
public class CamaraPolaroid : MonoBehaviour
{
    public Elias elias;
    [Tooltip("La raíz del escenario de Blender (el pasillo: está en las mismas coordenadas que el 4B).")]
    public Transform espacio;
    public VueltasDelPasillo vueltas;
    public Pensamientos pensamientos;

    [Header("La película")]
    [Tooltip("Cuántas fotos quedan en el cartucho de Tomás.")]
    public int pelicula = 3;
    public string sinPelicula = "No queda película.";

    [Header("La foto")]
    [Tooltip("Píxeles de la imagen (cuadrada): a la distancia a la que Elías la mira, como los de la imagen del juego.")]
    public int resolucion = 96;
    [Tooltip("Campo de visión del lente, en grados.")]
    public float campo = 42f;
    [Tooltip("Cómo se ve la imagen al salir, antes de revelarse.")]
    public Color sinRevelar = new Color(0.09f, 0.10f, 0.11f);
    [Tooltip("polaroid_disparo: el obturador, el flash y el motor que saca la foto.")]
    public AudioClip disparo;

    [Header("El flash")]
    public float duracionFlash = 0.12f;
    public float potenciaFlash = 4f;
    public float alcanceFlash = 7f;

    /// <summary>Si ya tiene la cámara.</summary>
    public bool Tiene => camara != null;

    // El clip y sus tiempos (FOTO_TIEMPOS en brazos_animaciones.py)
    const string Clip = "sacar_foto";
    const string PistaCamara = "Polaroid", PistaFoto = "foto_polaroid";
    const float Dispara = 1.0f, Agarra = 1.9f, MiraDesde = 2.7f, MiraHasta = 8.2f;
    // La foto (FOTO_ANCHO, FOTO_ALTO y FOTO_IMAGEN en brazos_animaciones.py)
    const float Ancho = 0.088f, Alto = 0.107f;
    static readonly Vector4 Imagen = new Vector4(-0.0395f, 0.0395f, -0.0295f, 0.0475f); // x0, x1, z0, z1

    Transform camara;                 // la Polaroid de la repisa
    Matrix4x4 enLaRepisa;             // dónde estaba en Unity
    Matrix4x4 enLaRepisaBlender;      // y en el JSON: el reposo de su pista
    Transform foto;
    Material imagen;
    RenderTexture revelado;
    Camera lente;
    Light flash;
    AudioSource parlante;
    Renderer brazos;                  // para copiar su capa: la luz de los brazos ilumina la cámara y la foto

    void Awake()
    {
        brazos = elias.brazos.GetComponentInChildren<SkinnedMeshRenderer>();

        var lenteObjeto = new GameObject("Lente de la Polaroid");
        lenteObjeto.transform.SetParent(transform, false);
        lente = lenteObjeto.AddComponent<Camera>();
        lente.enabled = false;
        lente.fieldOfView = campo;
        lente.aspect = 1f;
        lente.nearClipPlane = 0.05f;
        lente.farClipPlane = 40f;
        lente.allowHDR = false;
        lente.allowMSAA = false;
        lente.cullingMask = elias.camara.GetComponent<Camera>().cullingMask;
        revelado = new RenderTexture(resolucion, resolucion, 16, RenderTextureFormat.ARGB32)
        {
            name = "Foto Polaroid",
            filterMode = FilterMode.Point,
        };

        var flashObjeto = new GameObject("Flash de la Polaroid");
        flashObjeto.transform.SetParent(transform, false);
        flash = flashObjeto.AddComponent<Light>();
        flash.type = LightType.Point;
        flash.color = new Color(0.95f, 0.97f, 1f);
        flash.intensity = potenciaFlash;
        flash.range = alcanceFlash;
        flash.shadows = LightShadows.None;
        flash.enabled = false;

        parlante = gameObject.AddComponent<AudioSource>();
        parlante.spatialBlend = 0f;
        parlante.playOnAwake = false;
    }

    void OnEnable() => elias.Interrumpido += Guardarla;

    void OnDisable() => elias.Interrumpido -= Guardarla;

    /// <summary>Tomás lo atrapó a mitad de una foto: la cámara y la foto se guardan.</summary>
    void Guardarla()
    {
        if (camara != null)
            camara.gameObject.SetActive(false);
        if (foto != null)
            foto.gameObject.SetActive(false);
        if (flash != null)
            flash.enabled = false;
    }

    void OnDestroy()
    {
        if (revelado != null)
            revelado.Release();
    }

    void Update()
    {
        if (!Tiene || !elias.QuiereSacarFoto)
            return;
        // Si se le acaba antes de revelar la puerta de la vuelta 4, queda una más: si no, la noche no
        // podría seguir.
        if (pelicula <= 0 && !(vueltas != null && vueltas.FaltaRevelar))
        {
            if (pensamientos != null)
                pensamientos.Pensar(sinPelicula);
            return;
        }
        pelicula = Mathf.Max(0, pelicula - 1);
        elias.StartCoroutine(elias.Escena(Sacar()));
    }

    /// <summary>La Polaroid ya es de Elías: sale de la repisa (y del pasillo, que la esconde en otras vueltas).</summary>
    public void Guardar(Transform polaroid, Matrix4x4 dondeEstaba)
    {
        camara = polaroid;
        enLaRepisa = dondeEstaba;
        enLaRepisaBlender = elias.ReposoDePista(Clip, PistaCamara);
        camara.SetParent(transform, true);
        foreach (var r in camara.GetComponentsInChildren<Renderer>(true))
            EnLaCapaDeLosBrazos(r);
        foreach (var c in camara.GetComponentsInChildren<Collider>(true))
            c.enabled = false;
        camara.gameObject.SetActive(false);
    }

    void EnLaCapaDeLosBrazos(Renderer r)
    {
        r.gameObject.layer = brazos.gameObject.layer;
        r.renderingLayerMask = brazos.renderingLayerMask;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.lightProbeUsage = LightProbeUsage.Off;
    }

    IEnumerator Sacar()
    {
        Partida.SacoUnaFoto();
        if (foto == null)
            ArmarFoto();

        // El clip, llevado a donde está Elías: su primer cuadro es la cámara de ahora
        var ojos = elias.camara;
        var ahora = espacio.worldToLocalMatrix * Matrix4x4.TRS(ojos.position, ojos.rotation, Vector3.one);
        var reubicar = ahora * elias.CabezaAlEmpezar(Clip).inverse;
        var e = espacio.localToWorldMatrix * reubicar;
        // La cámara: su pista cuenta el cambio desde la repisa (en Blender), aplicado a donde estaba en Unity
        Matrix4x4 Camara(float t) => e * elias.PistaEnTiempo(Clip, PistaCamara, t) * enLaRepisaBlender.inverse
                                     * espacio.worldToLocalMatrix * enLaRepisa;
        Matrix4x4 Foto(float t) => e * elias.PistaEnTiempo(Clip, PistaFoto, t);

        var manoIzq = elias.brazos.Hueso("hand.L");
        var manoDer = elias.brazos.Hueso("hand.R");
        Matrix4x4? enIzq = null, enDer = null;
        bool disparo = false, revelo = false, revela = false;
        camara.gameObject.SetActive(true);
        foto.gameObject.SetActive(false);
        imagen.SetColor("_BaseColor", sinRevelar);

        yield return elias.Reproducir(Clip, espacio, true, new Elias.OpcionesClip
        {
            reubicar = reubicar,
            cadaCuadro = t =>
            {
                // Las dos van pegadas a la mano, para que tiemblen con ella
                elias.brazos.Evaluar();
                enIzq ??= manoIzq.worldToLocalMatrix * Camara(t);
                Poner(camara, manoIzq.localToWorldMatrix * enIzq.Value);
                if (t < Agarra)
                    Poner(foto, Foto(t));
                else
                {
                    enDer ??= manoDer.worldToLocalMatrix * Foto(t);
                    Poner(foto, manoDer.localToWorldMatrix * enDer.Value);
                }
                if (!disparo && t >= Dispara)
                {
                    disparo = true;
                    revela = Disparar();
                    foto.gameObject.SetActive(true);
                }
                if (t >= MiraDesde)
                    imagen.SetColor("_BaseColor", Color.Lerp(sinRevelar, Color.white, Mathf.SmoothStep(0f, 1f, (t - MiraDesde) / (MiraHasta - MiraDesde))));
                if (!revelo && t >= MiraHasta)
                {
                    revelo = true;
                    if (revela && vueltas != null)
                        vueltas.Revelar(); // la foto terminó de revelarse: la puerta está ahí
                }
            },
        });
        camara.gameObject.SetActive(false);
        foto.gameObject.SetActive(false);
    }

    /// <summary>
    /// El disparo: el flash, el sonido y la foto, dibujada desde los ojos de Elías con lo que es
    /// real. Devuelve si en el cuadro quedó la diferencia que una foto revela.
    /// </summary>
    bool Disparar()
    {
        var ojos = elias.camara;
        parlante.PlayOneShot(disparo);
        flash.transform.SetPositionAndRotation(ojos.position + ojos.forward * 0.3f - ojos.up * 0.1f, ojos.rotation);
        flash.enabled = true;
        StartCoroutine(ApagarFlash());

        lente.transform.SetPositionAndRotation(ojos.position - ojos.up * 0.1f, ojos.rotation);
        bool revela = false;
        if (vueltas != null)
            vueltas.Verdad(true);
        // Los brazos, la cámara y la foto están en la capa de siempre: el lente no los tiene que ver
        var tapan = new[] { brazos, camara.GetComponentInChildren<Renderer>(), foto.GetComponent<Renderer>() };
        foreach (var r in tapan)
            if (r != null)
                r.enabled = false;
        try
        {
            revela = vueltas != null && vueltas.FotoRevela(lente);
            var pedido = new RenderPipeline.StandardRequest { destination = revelado };
            if (RenderPipeline.SupportsRenderRequest(lente, pedido))
                RenderPipeline.SubmitRenderRequest(lente, pedido);
            else
            {
                lente.targetTexture = revelado;
                lente.Render();
                lente.targetTexture = null;
            }
        }
        finally
        {
            foreach (var r in tapan)
                if (r != null)
                    r.enabled = true;
            if (vueltas != null)
                vueltas.Verdad(false);
        }
        return revela;
    }

    IEnumerator ApagarFlash()
    {
        yield return new WaitForSeconds(duracionFlash);
        flash.enabled = false;
    }

    /// <summary>
    /// La foto, como en Blender: el marco, la imagen y el dorso. Los vértices son los de Blender con
    /// Y y Z cambiados (como EscenaBlender.MatrizDeBlender): así su pista la pone en su lugar.
    /// </summary>
    void ArmarFoto()
    {
        float w = Ancho / 2f, h = Alto / 2f;
        var malla = new Mesh { name = "Foto Polaroid" };
        malla.vertices = new[]
        {
            new Vector3(-w, -h, 0.0008f), new Vector3(w, -h, 0.0008f), new Vector3(w, h, 0.0008f), new Vector3(-w, h, 0.0008f),
            new Vector3(Imagen.x, Imagen.z, 0.0012f), new Vector3(Imagen.y, Imagen.z, 0.0012f),
            new Vector3(Imagen.y, Imagen.w, 0.0012f), new Vector3(Imagen.x, Imagen.w, 0.0012f),
            new Vector3(-w, -h, -0.0008f), new Vector3(w, -h, -0.0008f), new Vector3(w, h, -0.0008f), new Vector3(-w, h, -0.0008f),
        };
        malla.uv = new[]
        {
            Vector2.zero, Vector2.right, Vector2.one, Vector2.up,
            Vector2.zero, Vector2.right, Vector2.one, Vector2.up,
            Vector2.zero, Vector2.right, Vector2.one, Vector2.up,
        };
        malla.subMeshCount = 2;
        // El marco y el dorso; la imagen va aparte. Las caras miran hacia +Z (la imagen) y -Z (el dorso).
        malla.SetTriangles(new[] { 0, 1, 2, 0, 2, 3, 8, 10, 9, 8, 11, 10 }, 0);
        malla.SetTriangles(new[] { 4, 5, 6, 4, 6, 7 }, 1);
        malla.RecalculateNormals();
        malla.RecalculateBounds();

        var objeto = new GameObject("Foto Polaroid");
        objeto.transform.SetParent(transform, false);
        objeto.AddComponent<MeshFilter>().sharedMesh = malla;
        var r = objeto.AddComponent<MeshRenderer>();
        var shader = Shader.Find("OnTheNod/PS1");
        var marco = new Material(shader) { name = "Foto Polaroid, marco" };
        marco.SetColor("_BaseColor", new Color(0.86f, 0.84f, 0.78f));
        imagen = new Material(shader) { name = "Foto Polaroid, imagen" };
        imagen.SetTexture("_BaseMap", revelado);
        r.sharedMaterials = new[] { marco, imagen };
        EnLaCapaDeLosBrazos(r);
        foto = objeto.transform;
        foto.gameObject.SetActive(false);
    }

    static void Poner(Transform t, Matrix4x4 m) => t.SetPositionAndRotation(m.GetPosition(), m.rotation);
}
