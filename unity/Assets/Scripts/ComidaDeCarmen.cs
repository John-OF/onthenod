using System.Collections;
using UnityEngine;

/// <summary>
/// El plato tapado que Doña Carmen deja cada noche frente a la puerta del 4B (6.10). Elías se
/// arrodilla y lo levanta (el clip recoger_piso, como un rastro del consumo, con la mano en el
/// borde del plato); corte a negro, y a oscuras come: la abstinencia baja un poco y suma Verdad
/// (sección 7). Es el alivio chico y sano frente al grande y destructivo de la dosis.
///
/// Doña Carmen es lo único real del juego: el plato está igual en la abstinencia y bajo el
/// efecto, y se puede comer en los dos. Va en el plato (el objeto con el origen en su base).
/// </summary>
public class ComidaDeCarmen : RastroInteractivo
{
    [Tooltip("Cuánto baja la abstinencia al comer (de 0 a 100).")]
    public float alivio = 10f;
    [Tooltip("Segundos a oscuras: lo que tarda en comer.")]
    public float comiendo = 2.5f;
    [Tooltip("A cuántos metros del centro del plato agarra la mano: el borde que da a Elías.")]
    public float radio = 0.1f;

    void Reset()
    {
        alcance = 2f; // está en el piso
        clip = "recoger_piso";
        pista = "jeringa_piso";
    }

    protected override Vector3 PuntoDeAgarre(Elias elias)
    {
        var haciaElias = Vector3.ProjectOnPlane(elias.camara.position - transform.position, Vector3.up);
        return transform.position + (haciaElias.sqrMagnitude > 1e-6f ? haciaElias.normalized * radio : Vector3.zero);
    }

    public override bool PuedeUsar(Elias elias) =>
        !Recogido && elias.LlegaAlInicio(clip, espacio, transform, Reubicar(elias));

    public override IEnumerator Usar(Elias elias)
    {
        var antes = elias.camara;
        var volver = Matrix4x4.TRS(antes.position, antes.rotation, Vector3.one);
        yield return elias.Reproducir(clip, espacio, true, new Elias.OpcionesClip { reubicar = Reubicar(elias) }, (pista, transform));
        yield return Fundido.A(1f, 0.6f);

        // A oscuras: come, y queda parado donde estaba antes de agacharse.
        Recogido = true;
        gameObject.SetActive(false);
        abstinencia.nivel = Mathf.Max(0f, abstinencia.nivel - alivio);
        Partida.Comio();
        elias.camara.SetPositionAndRotation(volver.GetPosition(), volver.rotation);
        elias.Pararse();
        yield return new WaitForSeconds(comiendo);
        yield return Fundido.A(0f, 1.5f);
    }
}
