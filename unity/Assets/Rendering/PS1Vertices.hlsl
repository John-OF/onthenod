#ifndef ON_THE_NOD_PS1_VERTICES_INCLUDED
#define ON_THE_NOD_PS1_VERTICES_INCLUDED

// Temblor de vértices de la PS1 (vertex snapping).
// La consola guardaba la posición de cada vértice en pantalla como un número entero de
// píxeles, así que al moverse la cámara los vértices saltan de un píxel al siguiente en
// vez de deslizarse. Aquí se redondea la posición a la cuadrícula de píxeles de la imagen
// que se está dibujando (_ScreenParams): en el juego es la imagen de 480×270; en la vista
// de escena del editor es la ventana entera, y el temblor casi no se nota.
float4 PS1SnapVertex(float4 positionCS)
{
    // Los vértices detrás de la cámara no se tocan (w <= 0 daría divisiones inválidas).
    if (positionCS.w <= 0.0)
        return positionCS;

    float2 grid = _ScreenParams.xy * 0.5; // la pantalla va de -1 a 1: dos mitades
    float2 ndc = positionCS.xy / positionCS.w;
    ndc = round(ndc * grid) / grid;
    positionCS.xy = ndc * positionCS.w;
    return positionCS;
}

// La profundidad verdadera del píxel, sin el temblor.
// El temblor corre cada triángulo hasta medio píxel, y cada objeto hacia un lado distinto. Para
// dos superficies casi pegadas (la pintura sobre la pared, una mancha sobre el piso, diarios
// encimados), medio píxel a unos metros es más profundidad que lo que las separa: se pelean por
// cuál se ve y parpadean al mover la cámara. La PS1 no tenía este problema porque no usaba
// profundidad: ordenaba los triángulos.
// Aquí el triángulo se dibuja donde lo deja el temblor, pero la profundidad que se compara es la
// de su plano verdadero en el rayo de este píxel. positionWS (interpolada sobre el triángulo
// corrido) sigue en el plano verdadero, porque es una mezcla de sus tres vértices sin correr; sus
// derivadas dan la orientación del plano. Si el plano no se puede calcular (triángulo de canto o
// cámara ortográfica), queda la profundidad de siempre.
float PS1ProfundidadVerdadera(float3 positionWS, float4 positionCS)
{
    float3 normal = cross(ddx(positionWS), ddy(positionWS));
    float largo = length(normal);
    if (largo < 1e-10 || unity_OrthoParams.w > 0.5)
        return positionCS.z;
    normal /= largo;

    // El rayo de la cámara que pasa por el centro de este píxel
    float2 uv = GetNormalizedScreenSpaceUV(positionCS);
    float3 lejos = ComputeWorldSpacePosition(uv, 0.5, UNITY_MATRIX_I_VP);
    float3 origen = GetCameraPositionWS();
    float3 rayo = lejos - origen;

    float denominador = dot(rayo, normal);
    if (abs(denominador) < 1e-6 * length(rayo))
        return positionCS.z;
    float t = dot(positionWS - origen, normal) / denominador;
    if (t <= 0.0)
        return positionCS.z;

    float4 clip = TransformWorldToHClip(origen + rayo * t);
    float profundidad = clip.z / clip.w;
    if (UNITY_NEAR_CLIP_VALUE < 0.0) // OpenGL: de -1..1 a 0..1
        profundidad = profundidad * 0.5 + 0.5;
    return profundidad;
}

#endif
