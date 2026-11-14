using UnityEngine;

/// <summary>
/// Lo que la partida va acumulando. Se guarda al escribir en el cuaderno (6.8, ver Guardado) y
/// cuenta para el final (sección 7).
/// </summary>
public static class Partida
{
    /// <summary>La noche que se está jugando: la Noche 1 en el 4B y la Noche 2 en el pasillo.</summary>
    public static int Noche { get; private set; } = 1;

    /// <summary>Días sin consumir. La Noche 1 es el primero.</summary>
    public static int DiasLimpio { get; private set; } = 1;

    /// <summary>Cuántas veces consumió.</summary>
    public static int Dosis { get; private set; }

    /// <summary>La Dependencia de la sección 7: sube con cada dosis.</summary>
    public static int Dependencia { get; private set; }

    /// <summary>Llamadas que contestó y que dejó sonar (6.5): cuenta para el final.</summary>
    public static int LlamadasContestadas { get; private set; }
    public static int LlamadasPerdidas { get; private set; }

    /// <summary>La Verdad de la sección 7: sube, por ejemplo, al comer lo que deja Doña Carmen (6.10).</summary>
    public static int Verdad { get; private set; }

    /// <summary>Cuántos platos de Doña Carmen comió (6.10).</summary>
    public static int PlatosComidos { get; private set; }

    /// <summary>La vuelta del pasillo en la Noche 2 (sección 5): de 0 a 5.</summary>
    public static int Vuelta { get; private set; }

    /// <summary>Si ya tiene la Polaroid de Tomás (Noche 2, vuelta 3; 6.4).</summary>
    public static bool TieneCamara { get; private set; }

    /// <summary>Cuántas fotos sacó (la película es poca: 6.4).</summary>
    public static int Fotos { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reiniciar()
    {
        Noche = 1;
        DiasLimpio = 1;
        Dosis = 0;
        Dependencia = 0;
        LlamadasContestadas = 0;
        LlamadasPerdidas = 0;
        Verdad = 0;
        PlatosComidos = 0;
        Vuelta = 0;
        TieneCamara = false;
        Fotos = 0;
    }

    /// <summary>Tomó la Polaroid de Tomás.</summary>
    public static void TomoLaCamara() => TieneCamara = true;

    /// <summary>Sacó una foto.</summary>
    public static void SacoUnaFoto() => Fotos++;

    /// <summary>Comió un plato de Doña Carmen (6.10): suma Verdad.</summary>
    public static void Comio()
    {
        PlatosComidos++;
        Verdad++;
    }

    /// <summary>Pasa a la vuelta <paramref name="vuelta"/> del pasillo (VueltasDelPasillo).</summary>
    public static void EmpezarVuelta(int vuelta) => Vuelta = vuelta;

    /// <summary>
    /// Pasa a la noche <paramref name="noche"/> (entre la Noche 1 y la 2, ver NocheDos). Es otro
    /// día: suma uno a los días limpio (si consumió la noche anterior, vuelven a empezar en 1).
    /// </summary>
    public static void EmpezarNoche(int noche)
    {
        if (noche > Noche)
            DiasLimpio++;
        Noche = noche;
    }

    public static void Llamada(bool contesto)
    {
        if (contesto)
            LlamadasContestadas++;
        else
            LlamadasPerdidas++;
    }

    /// <summary>Lo que cuesta una dosis (6.3): el contador de días limpio vuelve a cero y suma Dependencia.</summary>
    public static void Consumio()
    {
        DiasLimpio = 0;
        Dosis++;
        Dependencia++;
    }
}
