using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// La sombra de Elías. En primera persona Elías es solo dos brazos, y su sombra eran dos
/// brazos flotando. Este componente lleva un cuerpo entero muy simple (Assets/Art/SombraElias,
/// hecho con blender/scripts/sombra_elias.py) que no se dibuja y solo proyecta sombra, y le
/// saca la sombra a los brazos de verdad: la sombra de Elías es la del cuerpo, con sus brazos
/// colgando.
///
/// El cuerpo va debajo de la cámara, no de Elías: al usar algo, la cámara se va con la cabeza
/// de Blender (se agacha frente al colchón, se inclina sobre el fregadero) y Elías se queda
/// donde estaba hasta que termina. Cuando la cámara baja, el cuerpo se achica con ella.
/// </summary>
public class SombraDeElias : MonoBehaviour
{
    [Tooltip("La cámara del juego (los ojos de Elías).")]
    public Transform camara;
    [Tooltip("El cuerpo que da la sombra: sombra_elias.fbx, hijo de Elías.")]
    public Transform cuerpo;
    [Tooltip("Los brazos de verdad: dejan de proyectar sombra.")]
    public Renderer[] sinSombra;
    [Tooltip("Altura de los ojos con Elías de pie: la del cuerpo de Blender.")]
    public float alturaOjos = 1.6f;
    [Tooltip("Cuánto más atrás que los ojos está el centro del cuerpo, en metros.")]
    public float atras = 0.08f;
    [Tooltip("Lo más bajo que se achica el cuerpo (de rodillas frente al colchón), como fracción de su altura.")]
    public float agachado = 0.35f;

    void Awake()
    {
        foreach (var r in sinSombra)
            if (r != null)
                r.shadowCastingMode = ShadowCastingMode.Off;
    }

    void LateUpdate()
    {
        if (camara == null || cuerpo == null)
            return;
        var ojos = camara.position;
        float pies = transform.position.y;
        var frente = Vector3.ProjectOnPlane(camara.forward, Vector3.up);
        if (frente.sqrMagnitude < 1e-4f) // mirando justo hacia arriba o hacia abajo
            frente = Vector3.ProjectOnPlane(camara.up * -Mathf.Sign(camara.forward.y), Vector3.up);
        var giro = frente.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(frente) : transform.rotation;
        cuerpo.SetPositionAndRotation(new Vector3(ojos.x, pies, ojos.z) - giro * Vector3.forward * atras, giro);
        cuerpo.localScale = new Vector3(1f, Mathf.Clamp((ojos.y - pies) / alturaOjos, agachado, 1.1f), 1f);
    }
}
