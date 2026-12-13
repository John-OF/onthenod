r"""
Sonidos del juego, generados con Python (numpy), como los assets de Blender: para cambiar un
sonido se cambia el script y se vuelve a correr. Todo a 22.050 Hz y en mono, como en la PS1.

Sonidos (se sintetizan):
  telefono_timbre      un ciclo del timbre de un telefono fijo viejo (dos campanas que un
                       martillo golpea 20 veces por segundo): suena 1,2 s y calla hasta los
                       5 s. En Unity va en bucle.
  telefono_descolgar   el auricular que se levanta: el golpe del plastico y el clic del gancho
  telefono_colgar      el auricular que vuelve a la base: el golpe y un "tin" de las campanas
  telefono_estatica    la linea sin nadie (6.5): ruido en la banda del telefono, chasquidos y
                       un zumbido de la red electrica. En bucle, sin saltos.
  golpes_puerta        tres golpes con los nudillos en la puerta de entrada, oidos desde adentro
  llave_manija         la manija de la llave del fregadero al girar: chirrido de metal
  agua_taza            el agua que cae en la taza (1,75 s, lo que corre en el clip tomar_agua):
                       el tono sube a medida que la taza se llena; al cerrar, dos gotas
  taza_loza            la taza de loza contra el fregadero de metal (al tomarla y al dejarla)
  beber                tres tragos y el aire que sale despues

El ambiente del 4B (los que dicen "bucle" van en bucle, sin saltos):
  ambiente_ciudad      la ciudad de noche, lejos: un rumor grave y dos autos que pasan. Bucle de 40 s
  zumbido_fluorescente el fluorescente de la cocina: el zumbido de 120 Hz del balasto y sus
                       chasquidos. Bucle de 4 s
  canerias             las canerias viejas del edificio: dos golpes de metal y el agua que corre
  vecino_golpe         algo pesado que cae en el departamento de arriba
  vecinos_murmullo     dos voces apagadas a traves de la pared (no se entiende nada)

Elias (la abstinencia, 6.2):
  respiracion          un ciclo de respiracion: inspira y espira. Bucle de 3,6 s; en Unity se
                       acelera y sube de volumen con la abstinencia
  latido               un latido (los dos golpes del corazon); en Unity suena a un ritmo que sube
                       con la abstinencia
  aguantar_aire        toma aire de golpe para contener la respiracion en un escondite (6.7)
  soltar_aire          suelta despacio el aire que aguantaba y vuelve a respirar
  jadeo                se le acabo el aire: lo suelta de golpe, traga aire, tose y respira rapido
                       (2,6 s). Tomas lo oye desde lejos

La Noche 2, el pasillo del 4o piso (seccion 5):
  goteo                  una gota que cae del techo en el charco frente al 4B (vuelta 2)
  telefono_publico_timbre  un ciclo del timbre del telefono publico (vuelta 3): dos repiques
                       de 1 s y silencio hasta los 6 s. En Unity va en bucle
  elevador_zumbido     la maquina del elevador, detras de las puertas. Bucle de 4 s
  elevador_pasa        el elevador que se mueve por el hueco y no llega (7 s)
  elevador_puertas     las puertas del elevador que se abren (vuelta 5)
  puerta_escalera_cierra  la puerta de la escalera que se cierra sola; el golpe a los 0,5 s
  golpes_carmen        Dona Carmen toca la puerta del 4B al empezar la Noche 2: dos golpes suaves
  polaroid_disparo     la Polaroid de Tomas: el obturador, el flash, el motor que saca la foto y el
                       flash que se vuelve a cargar (1 s)
  paso_arrastrado      un paso de Tomas muerto, que arrastra la zapatilla (vuelta 5)
  atrapado             Tomas atrapa a Elias: un golpe grave y el timbre del 4B torcido (2,5 s)
  boton_cabina         un boton de la botonera de la cabina del elevador (vuelta 5)
  elevador_baja        la cabina baja hacia Nod, oida desde adentro: pasa por los pisos, sigue
                       bajando sin pisos y se corta la luz (24 s; el final de la Noche 2)

Voces PROVISIONALES (sintesis de voz de Windows, bajada de tono para que suene masculina).
Hay que reemplazarlas por voces grabadas:
  voz_tomas_otra_vez_sin_dormir   Tomas en el sofa (Noche 1): "¿Otra vez sin dormir?"
  voz_eli_abreme                  una voz detras de la puerta (Noche 1): "Eli, abreme"
  voz_tomas_contando              Tomas muerto frente al elevador (Noche 2, vuelta 5): "Uno,
                                  dos... diez. ¡Listo o no, ahi voy!", un numero por segundo

Uso (desde la carpeta del proyecto):
  python audio\scripts\sonidos.py            todo
  python audio\scripts\sonidos.py --sin-voces   sin regenerar las voces provisionales

Salidas: unity/Assets/Audio/<nombre>.wav
"""
import os
import subprocess
import sys
import tempfile
import wave

import numpy as np

SR = 22050
RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
DESTINO = os.path.join(RAIZ, "unity", "Assets", "Audio")
rng = np.random.default_rng(4)


# ---------------------------------------------------------------------------
# Herramientas
# ---------------------------------------------------------------------------
def tiempo(segundos):
    return np.arange(int(round(segundos * SR))) / SR


def filtro(x, bajo=None, alto=None, orden=2):
    """Filtro por FFT con la forma de un Butterworth: deja pasar entre 'bajo' y 'alto' (Hz).
    Es circular: si la senal da la vuelta (un bucle), el resultado tambien."""
    f = np.fft.rfftfreq(len(x), 1 / SR)
    g = np.ones_like(f)
    if alto is not None:
        g /= np.sqrt(1 + (f / alto) ** (2 * orden))
    if bajo is not None:
        g /= np.sqrt(1 + (bajo / np.maximum(f, 1e-6)) ** (2 * orden))
    return np.fft.irfft(np.fft.rfft(x) * g, len(x))


def eco(x, cola=0.35, mezcla=0.18, brillo=4000):
    """Reverberacion de un cuarto chico: la senal convolucionada con ruido que se apaga."""
    t = tiempo(cola)
    ir = rng.standard_normal(len(t)) * np.exp(-t * 6.9 / cola)  # -60 dB al final de la cola
    ir = filtro(ir, alto=brillo)
    ir /= np.sqrt(np.sum(ir ** 2))
    n = len(x) + len(ir)
    humedo = np.fft.irfft(np.fft.rfft(x, n) * np.fft.rfft(ir, n), n)[:len(x)]
    return x + mezcla * humedo


def golpe(f, decae, largo, fase=0.0):
    """Un modo que suena y se apaga: seno amortiguado. Termina en cero de a poco (los
    ultimos 50 ms), para que cortarlo no haga un clic."""
    t = tiempo(largo)
    s = np.sin(2 * np.pi * f * t + fase) * np.exp(-t / decae)
    n = min(len(s), int(0.05 * SR))
    s[-n:] *= 0.5 + 0.5 * np.cos(np.linspace(0, np.pi, n))
    return s


def mezclar(destino, senal, en):
    i = int(round(en * SR))
    if i < 0:
        senal, i = senal[-i:], 0
    j = min(len(destino), i + len(senal))
    destino[i:j] += senal[:j - i]


def guardar(nombre, x, pico=0.89):
    """Normaliza al pico (-1 dB) y guarda en 16 bits."""
    os.makedirs(DESTINO, exist_ok=True)
    x = x / max(np.max(np.abs(x)), 1e-9) * pico
    datos = (np.clip(x, -1, 1) * 32767).astype(np.int16)
    ruta = os.path.join(DESTINO, nombre + ".wav")
    with wave.open(ruta, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(datos.tobytes())
    print(f"[sonido] {nombre}: {len(x) / SR:.2f} s")


# ---------------------------------------------------------------------------
# El telefono
# ---------------------------------------------------------------------------
# Dos campanas de bronce de distinto tono; cada una suena con varios parciales que se apagan.
CAMPANAS = [
    [(1120, 1.0, 0.70), (2470, 0.55, 0.35), (3460, 0.30, 0.22), (5480, 0.16, 0.12)],
    [(1255, 1.0, 0.65), (2760, 0.50, 0.32), (3900, 0.28, 0.20), (6150, 0.14, 0.10)],
]


def campanazo(cual, fuerza=1.0, largo=1.2):
    s = np.zeros(int(largo * SR))
    for f, a, d in CAMPANAS[cual]:
        s += a * golpe(f * rng.uniform(0.998, 1.002), d, largo, rng.uniform(0, 2 * np.pi))
    # el martillo contra el metal: un clic corto
    clic = filtro(rng.standard_normal(int(0.004 * SR)), bajo=2500) * np.linspace(1, 0, int(0.004 * SR))
    s[:len(clic)] += 0.6 * clic
    return s * fuerza


def telefono_timbre():
    ciclo, suena, hz = 5.0, 1.2, 20.0
    x = np.zeros(int(ciclo * SR))
    n = int(suena * hz)
    for k in range(n):
        # el martillo va y viene: golpea una campana y la otra; al final pierde fuerza
        fuerza = 0.75 + 0.25 * np.sin(np.pi * min(1, k / 4)) * (1 - 0.3 * (k / n) ** 4)
        mezclar(x, campanazo(k % 2, fuerza, largo=2.0), k / hz + rng.uniform(-0.002, 0.002))
    # la caja del telefono vibra con el martillo
    zumbido = filtro(rng.standard_normal(len(x)), bajo=150, alto=900) * 0.08
    zumbido[int(suena * SR):] = 0
    x += zumbido
    guardar("telefono_timbre", eco(x, cola=0.4, mezcla=0.22))


def golpe_plastico(grave=180, decae=0.05, largo=0.3, fuerza=1.0):
    t = tiempo(largo)
    cuerpo = filtro(rng.standard_normal(len(t)), bajo=grave, alto=grave * 5) * np.exp(-t / decae)
    clac = filtro(rng.standard_normal(len(t)), bajo=1800, alto=6000) * np.exp(-t / 0.006)
    return (cuerpo + 0.8 * clac) * fuerza


def telefono_descolgar():
    x = np.zeros(int(0.5 * SR))
    mezclar(x, golpe_plastico(220, 0.03, 0.3, 0.6), 0.0)           # el auricular se despega
    t = tiempo(0.05)
    gancho = np.sign(np.sin(2 * np.pi * 900 * t)) * np.exp(-t / 0.004)  # el clic del gancho
    mezclar(x, filtro(gancho, alto=5000) * 0.5, 0.06)
    mezclar(x, golpe_plastico(300, 0.02, 0.2, 0.25), 0.13)         # roce al levantarlo
    guardar("telefono_descolgar", eco(x, cola=0.25, mezcla=0.15))


def telefono_colgar():
    x = np.zeros(int(1.0 * SR))
    mezclar(x, golpe_plastico(140, 0.07, 0.4, 1.0), 0.0)           # el auricular cae en la base
    t = tiempo(0.05)
    gancho = np.sign(np.sin(2 * np.pi * 800 * t)) * np.exp(-t / 0.004)
    mezclar(x, filtro(gancho, alto=5000) * 0.4, 0.008)
    mezclar(x, campanazo(0, 0.12, largo=0.9), 0.01)                # el "tin" de la campana
    guardar("telefono_colgar", eco(x, cola=0.3, mezcla=0.18))


def telefono_estatica():
    largo = 8.0
    n = int(largo * SR)
    t = np.arange(n) / SR
    # ruido de la linea en la banda del telefono (300 a 3400 Hz), que respira despacio
    soplido = filtro(rng.standard_normal(n), bajo=300, alto=3400, orden=3)
    soplido *= 0.55 + 0.25 * np.sin(2 * np.pi * t / 4.0) + 0.15 * np.sin(2 * np.pi * t / largo * 3 + 1.0)
    # zumbido de la red electrica (60 Hz en Mexico y gran parte de Latinoamerica) y sus armonicos
    zumbido = sum(a * np.sin(2 * np.pi * 60 * k * t) for k, a in ((1, 0.25), (3, 0.12), (5, 0.06)))
    zumbido = filtro(zumbido, bajo=300, alto=3400)
    # chasquidos: impulsos al azar que la linea deja pasar
    chasq = np.zeros(n)
    for _ in range(70):
        i = rng.integers(0, n)
        chasq[i] = rng.uniform(-1, 1) * rng.uniform(3, 12)
    chasq = filtro(chasq, bajo=400, alto=3000)
    x = soplido + zumbido + chasq
    # cortes cortos de la senal, como si la linea se fuera un instante
    for c in (1.7, 5.3):
        i, j = int(c * SR), int((c + 0.18) * SR)
        x[i:j] *= np.linspace(1, 0.15, j - i) ** 0.5
    guardar("telefono_estatica", x, pico=0.7)


# ---------------------------------------------------------------------------
# La puerta de entrada
# ---------------------------------------------------------------------------
# Modos de una puerta de madera golpeada (frecuencia, amplitud, cuanto tarda en apagarse)
PUERTA = [(85, 1.0, 0.09), (128, 0.8, 0.07), (196, 0.6, 0.05), (310, 0.45, 0.035),
          (470, 0.3, 0.025), (720, 0.22, 0.018), (1150, 0.15, 0.010)]


def nudillo(fuerza=1.0):
    largo = 0.35
    s = np.zeros(int(largo * SR))
    for f, a, d in PUERTA:
        s += a * golpe(f * rng.uniform(0.97, 1.03), d, largo, rng.uniform(0, 2 * np.pi))
    t = tiempo(largo)
    contacto = filtro(rng.standard_normal(len(t)), bajo=600, alto=4000) * np.exp(-t / 0.004)
    return (s + 0.5 * contacto) * fuerza


def golpes_puerta():
    x = np.zeros(int(1.6 * SR))
    for en, fuerza in ((0.0, 1.0), (0.31, 0.85), (0.60, 1.0)):
        mezclar(x, nudillo(fuerza), en + rng.uniform(-0.01, 0.01))
    guardar("golpes_puerta", eco(x, cola=0.45, mezcla=0.25, brillo=2500))


# ---------------------------------------------------------------------------
# El agua del fregadero (el clip tomar_agua de brazos_animaciones.py)
# ---------------------------------------------------------------------------
AGUA_CORRE = 1.75  # cuanto corre el agua en el clip (AGUA en brazos_animaciones.py)


def filtro_que_cambia(x, centro, ancho=0.3):
    """Resonancia que se mueve en el tiempo: centro(t) es su frecuencia (Hz) a los t segundos.
    Se filtra por ventanas que se solapan; ancho es su ancho, en octavas naturales."""
    n, salto = 1024, 256
    ventana = np.hanning(n)
    f = np.maximum(np.fft.rfftfreq(n, 1 / SR), 1.0)
    largo = np.concatenate([x, np.zeros(n)])
    y, peso = np.zeros(len(largo)), np.zeros(len(largo))
    for i in range(0, len(x), salto):
        g = np.exp(-0.5 * (np.log(f / centro((i + n / 2) / SR)) / ancho) ** 2)
        y[i:i + n] += np.fft.irfft(np.fft.rfft(largo[i:i + n] * ventana) * g, n) * ventana
        peso[i:i + n] += ventana ** 2
    return y[:len(x)] / np.maximum(peso[:len(x)], 1e-3)


def suavizar_bordes(x, entra=0.005, sale=0.05):
    a, b = int(entra * SR), int(sale * SR)
    x[:a] *= np.linspace(0, 1, a)
    x[-b:] *= np.linspace(1, 0, b)
    return x


def llave_manija():
    # El metal se pega y se suelta muchas veces por segundo (stick-slip): un tren de pulsos
    # que acelera mientras gira, con las resonancias de la llave
    largo = 0.45
    t = tiempo(largo)
    f0 = 150 + 110 * t / largo + 20 * np.sin(2 * np.pi * 6 * t)
    pulsos = np.maximum(np.sin(2 * np.pi * np.cumsum(f0) / SR), 0) ** 14
    chirrido = filtro(pulsos, bajo=900, alto=3400, orden=3)
    roce = filtro(rng.standard_normal(len(t)), bajo=1500, alto=6000) * 0.12
    temblor = filtro(rng.standard_normal(len(t)), alto=25)
    temblor = 0.7 + 0.3 * temblor / np.max(np.abs(temblor))
    x = (chirrido / np.max(np.abs(chirrido)) + roce) * np.sin(np.pi * t / largo) ** 0.6 * temblor
    guardar("llave_manija", eco(suavizar_bordes(x), cola=0.3, mezcla=0.2))


def gota(f=2100):
    t = tiempo(0.12)
    barrido = f * (1 + 0.6 * np.exp(-t / 0.01))  # la gota "plink": el tono cae al principio
    return np.sin(2 * np.pi * np.cumsum(barrido) / SR) * np.exp(-t / 0.025)


def agua_taza():
    largo = AGUA_CORRE + 0.5
    n = int(largo * SR)
    t = np.arange(n) / SR
    corre = t < AGUA_CORRE
    # el chorro: ruido que borbotea al azar, sin los agudos (si no, suena a estatica)
    borboteo = filtro(rng.standard_normal(n), alto=35)
    borboteo /= np.max(np.abs(borboteo))
    chorro = filtro(rng.standard_normal(n), bajo=400, alto=2500, orden=3) * (0.7 + 0.3 * borboteo)
    # la taza se llena: su resonancia sube de 380 a 1500 Hz
    subida = lambda s: 380 * (1500 / 380) ** min(s / AGUA_CORRE, 1.0)  # noqa: E731
    llena = filtro_que_cambia(rng.standard_normal(n), subida)
    # burbujas: cada una es un "plip" corto cuyo tono sube, cerca de la resonancia de la taza
    burbujas = np.zeros(n)
    for _ in range(int(AGUA_CORRE * 45)):
        en = rng.uniform(0.0, AGUA_CORRE - 0.03)
        f = subida(en) * rng.uniform(1.2, 2.2)
        tb = tiempo(rng.uniform(0.012, 0.03))
        plip = np.sin(2 * np.pi * np.cumsum(f * (1 + 0.5 * tb / tb[-1])) / SR) * np.exp(-tb / (tb[-1] / 3))
        mezclar(burbujas, plip * rng.uniform(0.3, 1.0), en)
    # las canerias viejas del edificio
    canerias = filtro(rng.standard_normal(n), bajo=60, alto=180)
    x = (0.25 * chorro / np.max(np.abs(chorro)) + llena / np.max(np.abs(llena))
         + 0.6 * burbujas / np.max(np.abs(burbujas)) + 0.2 * canerias / np.max(np.abs(canerias)))
    x = filtro(x, alto=4500)
    entra = np.minimum(1.0, t / 0.03)
    sale = np.clip((AGUA_CORRE - t) / 0.12, 0.0, 1.0)  # la llave se cierra
    x *= entra * np.where(corre, 1.0, sale)
    mezclar(x, gota(2300) * 0.35, AGUA_CORRE + 0.12)
    mezclar(x, gota(1900) * 0.25, AGUA_CORRE + 0.31)
    guardar("agua_taza", eco(x, cola=0.35, mezcla=0.2), pico=0.75)


def taza_loza():
    # la loza: parciales agudos que se apagan rapido; el fregadero: un golpe de metal sordo
    largo = 0.45
    s = np.zeros(int(largo * SR))
    for f, a, d in ((2380, 1.0, 0.07), (3950, 0.6, 0.045), (5650, 0.35, 0.03), (430, 0.5, 0.03)):
        s += a * golpe(f * rng.uniform(0.99, 1.01), d, largo, rng.uniform(0, 2 * np.pi))
    t = tiempo(largo)
    s += filtro(rng.standard_normal(len(t)), bajo=1200, alto=7000) * np.exp(-t / 0.003) * 0.6
    guardar("taza_loza", eco(s, cola=0.3, mezcla=0.2))


def trago():
    t = tiempo(0.3)
    garganta = np.sin(2 * np.pi * np.cumsum(260 - 120 * np.minimum(t / 0.08, 1)) / SR) * np.exp(-t / 0.05)
    humedo = filtro(rng.standard_normal(len(t)), bajo=700, alto=3000) * np.exp(-t / 0.012) * 0.5
    return garganta + humedo


def beber():
    x = np.zeros(int(1.4 * SR))
    for en, fuerza in ((0.05, 1.0), (0.42, 0.9), (0.78, 0.8)):
        mezclar(x, trago() * fuerza, en + rng.uniform(-0.02, 0.02))
    # el aire que sale por la nariz despues de beber
    t = tiempo(0.45)
    aire = filtro(rng.standard_normal(len(t)), bajo=300, alto=2500) * np.sin(np.pi * t / 0.45) ** 2 * 0.35
    mezclar(x, aire, 0.95)
    guardar("beber", suavizar_bordes(x), pico=0.8)


# ---------------------------------------------------------------------------
# El ambiente del 4B (seccion 11)
# ---------------------------------------------------------------------------
def envolvente_ciclica(n, centro, ancho):
    """Una campana de ancho 'ancho' (s) centrada en 'centro' (s) que da la vuelta: para bucles."""
    t = np.arange(n) / SR
    largo = n / SR
    d = np.minimum(np.abs(t - centro), largo - np.abs(t - centro))
    return np.exp(-0.5 * (d / ancho) ** 2)


def ambiente_ciudad():
    largo = 40.0
    n = int(largo * SR)
    t = np.arange(n) / SR
    # el rumor de la ciudad, grave, que respira despacio (el filtro da la vuelta: bucle sin saltos)
    rumor = filtro(rng.standard_normal(n), bajo=30, alto=220, orden=3)
    rumor /= np.max(np.abs(rumor))
    rumor *= 0.75 + 0.25 * np.sin(2 * np.pi * t / largo * 2)
    # dos autos que pasan lejos: un soplido que crece y se va, mas brillante al pasar
    autos = np.zeros(n)
    for centro, ancho in ((9.0, 2.2), (27.0, 3.0)):
        env = envolvente_ciclica(n, centro, ancho)
        auto = filtro(rng.standard_normal(n), bajo=150, alto=1100, orden=2)
        autos += auto / np.max(np.abs(auto)) * env
    x = rumor + 0.5 * autos
    guardar("ambiente_ciudad", x, pico=0.5)


def zumbido_fluorescente():
    largo = 4.0  # 120 Hz da 480 vueltas enteras: el bucle no salta
    n = int(largo * SR)
    t = np.arange(n) / SR
    # el balasto: 120 Hz y sus armonicos, algo aspero
    zumbido = sum(a * np.sin(2 * np.pi * 120 * k * t + rng.uniform(0, 2 * np.pi))
                  for k, a in ((1, 1.0), (2, 0.55), (3, 0.35), (4, 0.2), (5, 0.12), (7, 0.06)))
    zumbido = np.tanh(1.5 * zumbido)
    # el tubo que parpadea: chasquidos cortos de vez en cuando
    chasq = np.zeros(n)
    for _ in range(5):
        i = rng.integers(0, n - 400)
        chasq[i:i + 300] += rng.standard_normal(300) * np.exp(-np.arange(300) / 40)
    x = zumbido + 1.5 * filtro(chasq, bajo=1500, alto=7000)
    guardar("zumbido_fluorescente", x, pico=0.6)


def canerias():
    largo = 3.2
    x = np.zeros(int(largo * SR))
    for en, fuerza in ((0.0, 1.0), (0.42, 0.7)):
        t = tiempo(0.8)
        golpe_metal = (np.sin(2 * np.pi * 70 * t) * np.exp(-t / 0.06)
                       + 0.5 * sum(np.sin(2 * np.pi * f * t) * np.exp(-t / d) for f, d in ((430, 0.25), (910, 0.15), (1520, 0.08))))
        mezclar(x, golpe_metal * fuerza, en)
    # el agua que corre por el cano: un borboteo apagado
    t = np.arange(len(x)) / SR
    agua = filtro(rng.standard_normal(len(x)), bajo=150, alto=900)
    borboteo = filtro(rng.standard_normal(len(x)), alto=12)
    agua *= (0.6 + 0.4 * borboteo / np.max(np.abs(borboteo))) * np.clip((t - 0.5) / 0.4, 0, 1) * np.clip((largo - t) / 1.2, 0, 1)
    x += 0.35 * agua / np.max(np.abs(agua))
    # se oye a traves de la pared: sin agudos
    guardar("canerias", eco(filtro(x, alto=2500), cola=0.5, mezcla=0.3, brillo=1500), pico=0.7)


def vecino_golpe():
    largo = 1.6
    x = np.zeros(int(largo * SR))
    t = tiempo(1.0)
    golpe_sordo = sum(a * np.sin(2 * np.pi * f * t) * np.exp(-t / d) for f, a, d in ((48, 1.0, 0.12), (75, 0.6, 0.09), (130, 0.3, 0.05)))
    golpe_sordo += filtro(rng.standard_normal(len(t)), bajo=60, alto=400) * np.exp(-t / 0.03) * 0.8
    mezclar(x, golpe_sordo, 0.0)
    mezclar(x, golpe_sordo * 0.25, 0.22)  # rebota
    # algo que tiembla en el techo
    t = tiempo(0.5)
    mezclar(x, filtro(rng.standard_normal(len(t)), bajo=800, alto=3000) * np.exp(-t / 0.08) * 0.08, 0.02)
    guardar("vecino_golpe", eco(filtro(x, alto=600), cola=0.4, mezcla=0.25, brillo=800), pico=0.8)


def vecinos_murmullo():
    largo = 6.0
    n = int(largo * SR)
    t = np.arange(n) / SR
    x = np.zeros(n)
    # dos voces que se turnan; cada una son silabas de ruido con dos formantes, que nadie entiende
    turnos = [(0.2, 1.9, 0), (2.1, 3.6, 1), (3.8, 5.6, 0)]
    for desde, hasta, quien in turnos:
        f1, f2 = ((350, 1100), (500, 1500))[quien]
        silabas = np.maximum(0, np.sin(2 * np.pi * rng.uniform(4.0, 5.5) * t + rng.uniform(0, 6))) ** 2
        frase = np.clip((t - desde) / 0.1, 0, 1) * np.clip((hasta - t) / 0.2, 0, 1)
        voz = (filtro(rng.standard_normal(n), bajo=f1 * 0.7, alto=f1 * 1.3, orden=3)
               + 0.5 * filtro(rng.standard_normal(n), bajo=f2 * 0.8, alto=f2 * 1.2, orden=3))
        # el tono de la voz: un zumbido grave debajo
        tono = np.sin(2 * np.pi * np.cumsum((120 if quien == 0 else 190) * (1 + 0.08 * np.sin(2 * np.pi * 0.7 * t))) / SR)
        x += (voz / np.max(np.abs(voz)) + 0.6 * tono) * silabas * frase
    # a traves de la pared: solo los graves
    guardar("vecinos_murmullo", eco(filtro(x, bajo=90, alto=550, orden=3), cola=0.4, mezcla=0.3, brillo=700), pico=0.6)


# ---------------------------------------------------------------------------
# Elias: la respiracion y los latidos (6.2)
# ---------------------------------------------------------------------------
def respiracion():
    largo = 3.6
    n = int(largo * SR)
    t = np.arange(n) / SR
    aire = rng.standard_normal(n)
    inspira = filtro(aire, bajo=500, alto=3200) * np.sin(np.pi * np.clip(t / 1.3, 0, 1)) ** 1.5
    espira = filtro(aire[::-1].copy(), bajo=250, alto=1800) * np.sin(np.pi * np.clip((t - 1.5) / 1.6, 0, 1)) ** 2 * 1.2
    # tiembla un poco: la abstinencia
    temblor = 1 + 0.15 * np.sin(2 * np.pi * 7 * t)
    x = (inspira + espira) * temblor
    guardar("respiracion", x, pico=0.7)


def latido():
    x = np.zeros(int(0.6 * SR))
    for en, fuerza in ((0.0, 1.0), (0.26, 0.65)):  # los dos golpes: "pum-pum"
        t = tiempo(0.3)
        golpe_corazon = sum(a * np.sin(2 * np.pi * f * t) * np.exp(-t / d) for f, a, d in ((48, 1.0, 0.07), (75, 0.7, 0.05), (130, 0.35, 0.03)))
        mezclar(x, golpe_corazon * fuerza, en)
    guardar("latido", suavizar_bordes(x), pico=0.85)


# ---------------------------------------------------------------------------
# La Noche 2: el pasillo del 4o piso (seccion 5)
# ---------------------------------------------------------------------------
def eco_pasillo(x, mezcla=0.3, cola=0.9):
    """El pasillo y las escaleras: baldosa, concreto y paredes duras. Mas cola que el 4B."""
    return eco(x, cola=cola, mezcla=mezcla, brillo=3000)


def goteo():
    """Una gota que cae del techo en el charco frente al 4B (vuelta 2): el golpe contra el agua y
    la burbuja, que suena y sube de tono mientras se cierra. En Unity cae cada uno o dos segundos,
    con el tono un poco distinto cada vez."""
    x = np.zeros(int(0.9 * SR))
    t = tiempo(0.008)
    mezclar(x, 0.35 * filtro(rng.standard_normal(len(t)), bajo=1500, alto=7000) * np.exp(-t / 0.002), 0.0)
    t = tiempo(0.09)
    f = 1350 * (1 + 0.5 * (1 - np.exp(-t / 0.03)))
    mezclar(x, np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / 0.022), 0.004)
    # el salpicon: dos gotitas que vuelven a caer
    for en in (0.07, 0.11):
        t = tiempo(0.03)
        mezclar(x, 0.12 * filtro(rng.standard_normal(len(t)), bajo=2500, alto=8000) * np.exp(-t / 0.004),
                en + rng.uniform(-0.01, 0.01))
    guardar("goteo", eco_pasillo(x, 0.35), pico=0.8)


# Una campana mas chica y dura que las del 4B: el telefono publico se reconoce como otro
CAMPANA_PUBLICO = [(1610, 1.0, 0.45), (3520, 0.6, 0.25), (4980, 0.35, 0.15), (7300, 0.2, 0.08)]


def telefono_publico_timbre():
    """Un ciclo del timbre del telefono publico del vestibulo (vuelta 3): dos repiques de 1 s,
    separados por 0,4 s, y silencio hasta los 6 s. Una sola campana, mas chica y aspera que las
    del 4B, y la caja de metal que vibra con el martillo. En Unity va en bucle."""
    ciclo, hz, repique = 6.0, 24.0, 1.0
    x = np.zeros(int(ciclo * SR))
    caja = np.zeros(len(x))
    for inicio in (0.0, repique + 0.4):
        for k in range(int(repique * hz)):
            s = np.zeros(int(1.5 * SR))
            for f, a, d in CAMPANA_PUBLICO:
                s += a * golpe(f * rng.uniform(0.997, 1.003), d, 1.5, rng.uniform(0, 2 * np.pi))
            t = tiempo(0.004)
            s[:len(t)] += 0.7 * filtro(rng.standard_normal(len(t)), bajo=3000) * np.linspace(1, 0, len(t))
            mezclar(x, s * rng.uniform(0.8, 1.0), inicio + k / hz)
        i, j = int(inicio * SR), int((inicio + repique) * SR)
        caja[i:j] = 1.0
    x += 0.25 * filtro(rng.standard_normal(len(x)), bajo=300, alto=1600) * caja
    guardar("telefono_publico_timbre", eco_pasillo(x, 0.35))


def elevador_zumbido():
    """La maquina del elevador, detras de las puertas cerradas: el zumbido del motor quieto y el
    aire que sube por el hueco. Bucle de 4 s (60 Hz da 240 vueltas enteras: no salta)."""
    largo = 4.0
    n = int(largo * SR)
    t = np.arange(n) / SR
    zumbido = sum(a * np.sin(2 * np.pi * 60 * k * t + rng.uniform(0, 2 * np.pi))
                  for k, a in ((1, 1.0), (2, 0.5), (3, 0.3), (5, 0.12)))
    aire = filtro(rng.standard_normal(n), bajo=40, alto=300)
    x = 0.6 * zumbido + 1.2 * aire / np.max(np.abs(aire))
    guardar("elevador_zumbido", filtro(x, alto=500), pico=0.5)


def elevador_pasa():
    """El elevador se mueve por el hueco y no llega (seccion 5: no viene). El motor arranca, los
    cables traquetean, la cabina pasa detras de las puertas con un golpe sordo de las guias y el
    freno la para. Se oye a traves de las puertas: sin agudos. 7 s."""
    largo = 7.0
    n = int(largo * SR)
    t = np.arange(n) / SR
    marcha = np.clip(t / 1.2, 0, 1) * np.clip((6.2 - t) / 1.0, 0, 1)
    f = 95 + 45 * marcha
    motor = np.tanh(2 * (np.sin(2 * np.pi * np.cumsum(f) / SR) + 0.4 * np.sin(2 * np.pi * np.cumsum(2 * f) / SR))) * marcha
    golpeteo = (0.5 + 0.5 * np.sin(2 * np.pi * np.cumsum(6 + 4 * marcha) / SR)) ** 4
    cables = filtro(rng.standard_normal(n), bajo=300, alto=1800) * golpeteo * marcha
    x = 0.7 * motor + 0.5 * cables / np.max(np.abs(cables))
    for en, fuerza in ((3.1, 1.0), (3.35, 0.5)):
        tt = tiempo(0.8)
        g = sum(a * np.sin(2 * np.pi * fr * tt) * np.exp(-tt / d) for fr, a, d in ((55, 1.0, 0.15), (90, 0.6, 0.1), (160, 0.3, 0.06)))
        mezclar(x, 1.5 * fuerza * g, en)
    tt = tiempo(0.3)
    mezclar(x, filtro(rng.standard_normal(len(tt)), bajo=200, alto=1500) * np.exp(-tt / 0.02), 6.3)
    guardar("elevador_pasa", eco(filtro(x, alto=900), cola=0.8, mezcla=0.3, brillo=900), pico=0.8)


def elevador_puertas():
    """Las puertas del elevador que se abren (vuelta 5): el clac del seguro, el motor de las
    puertas y las dos hojas que corren por su riel hasta el tope. 2,5 s."""
    largo = 2.5
    n = int(largo * SR)
    t = np.arange(n) / SR
    corre = np.clip((t - 0.25) / 0.3, 0, 1) * np.clip((1.9 - t) / 0.3, 0, 1)
    motor = 0.4 * np.sin(2 * np.pi * np.cumsum(180 + 60 * corre) / SR) * corre
    riel = filtro(rng.standard_normal(n), bajo=150, alto=1200) * corre
    sacudida = filtro(rng.standard_normal(n), alto=20)
    riel *= 1 + 0.5 * sacudida / np.max(np.abs(sacudida))
    x = motor + 0.6 * riel / np.max(np.abs(riel))
    for en, fuerza, grave in ((0.05, 0.5, 400), (1.95, 1.0, 120)):  # el seguro y el tope
        tt = tiempo(0.4)
        mezclar(x, fuerza * filtro(rng.standard_normal(len(tt)), bajo=grave, alto=grave * 8) * np.exp(-tt / 0.03), en)
    guardar("elevador_puertas", eco_pasillo(x, 0.3), pico=0.85)


def boton_cabina():
    """Un boton de la cabina del elevador: el clic del plastico al hundirse y el del contacto,
    con un golpecito de la placa de acero. 0,25 s."""
    x = np.zeros(int(0.25 * SR))
    for en, fuerza, bajo in ((0.0, 1.0, 1500), (0.035, 0.6, 2500)):
        tt = tiempo(0.03)
        mezclar(x, fuerza * filtro(rng.standard_normal(len(tt)), bajo=bajo, alto=7000) * np.exp(-tt / 0.004), en)
    mezclar(x, 0.25 * sum(a * golpe(f, d, 0.2) for f, a, d in ((820, 1.0, 0.03), (1730, 0.5, 0.02))), 0.0)
    guardar("boton_cabina", eco(x, cola=0.25, mezcla=0.12), pico=0.7)


# Cuando pasa la cabina por cada piso al bajar (elevador_baja, y BajadaDelElevador en Unity):
# el 3, el 2, el 1 y la PB. Despues ya no hay pisos.
BAJADA_PISOS = (3.0, 5.5, 8.0, 10.5)
BAJADA_SIN_PISO, BAJADA_SE_CORTA, BAJADA_LARGO = 12.5, 20.0, 24.0


def elevador_baja():
    """La cabina baja, oida desde adentro (el final de la Noche 2: el boton N). Se suelta el
    freno, arranca el motor y pasa por los pisos con un golpe sordo de las guias en cada uno.
    Despues de la PB ya no hay pisos: un tiron, el motor se arrastra cada vez mas grave, los cables
    traquetean y el aire sube por el hueco, como si cayera. Un chasquido electrico corta la luz
    y queda solo la caida, que se apaga. 24 s; los tiempos son los de BAJADA_*."""
    n = int(BAJADA_LARGO * SR)
    t = np.arange(n) / SR
    arranque = np.clip((t - 0.3) / 1.2, 0, 1)
    abajo = np.clip((t - BAJADA_SIN_PISO) / (BAJADA_SE_CORTA - BAJADA_SIN_PISO), 0, 1)   # 0 -> 1 sin pisos
    motor_vivo = arranque * np.clip((BAJADA_SE_CORTA + 0.15 - t) / 0.15, 0, 1)
    f = 90 + 25 * arranque - 55 * abajo ** 1.5
    motor = np.tanh(2 * (np.sin(2 * np.pi * np.cumsum(f) / SR) + 0.35 * np.sin(2 * np.pi * np.cumsum(2.02 * f) / SR)))
    golpeteo = (0.5 + 0.5 * np.sin(2 * np.pi * np.cumsum(5 + 6 * arranque + 8 * abajo) / SR)) ** 4
    cables = filtro(rng.standard_normal(n), bajo=250, alto=1600) * golpeteo * arranque * (0.5 + 1.5 * abajo)
    aire = filtro(rng.standard_normal(n), bajo=30, alto=400)
    aire *= arranque * (0.25 + 1.2 * abajo) * np.clip((BAJADA_LARGO - t) / 3.5, 0, 1)
    x = 0.55 * motor * motor_vivo + 0.35 * cables / np.max(np.abs(cables)) + 0.9 * aire / np.max(np.abs(aire))

    def sordo(en, fuerza):
        tt = tiempo(0.9)
        g = sum(a * np.sin(2 * np.pi * fr * tt) * np.exp(-tt / d) for fr, a, d in ((48, 1.0, 0.18), (85, 0.6, 0.12), (150, 0.3, 0.07)))
        mezclar(x, fuerza * g, en)
    tt = tiempo(0.3)
    mezclar(x, 0.6 * filtro(rng.standard_normal(len(tt)), bajo=300, alto=2500) * np.exp(-tt / 0.02), 0.2)  # el freno
    for en in BAJADA_PISOS:
        sordo(en, 0.9)
    sordo(BAJADA_SIN_PISO, 2.2)                                                    # el tiron: no hay piso
    sordo(BAJADA_SIN_PISO + 0.18, 1.0)
    tt = tiempo(0.15)                                                              # se corta la luz
    mezclar(x, 0.8 * filtro(rng.standard_normal(len(tt)), bajo=1200, alto=6000) * np.exp(-tt / 0.01), BAJADA_SE_CORTA)
    guardar("elevador_baja", eco(filtro(x, alto=2500), cola=0.4, mezcla=0.2, brillo=1500), pico=0.85)


# ---------------------------------------------------------------------------
# Contener la respiracion en los escondites (6.7): suenan en la cabeza de Elias
# ---------------------------------------------------------------------------
def aire_por(largo, bajo, alto, forma, temblor=7.0):
    """Aire que pasa por la nariz o la boca: ruido filtrado con la forma dada (0..1 en el tiempo)
    y el temblor de la abstinencia."""
    n = int(largo * SR)
    t = np.arange(n) / SR
    x = filtro(rng.standard_normal(n), bajo=bajo, alto=alto) * forma(t / largo)
    return x * (1 + 0.18 * np.sin(2 * np.pi * temblor * t + rng.uniform(0, 6)))


def aguantar_aire():
    """Elias toma aire de golpe para aguantarlo: una inspiracion corta y alta por la nariz, que se
    corta en seco (la garganta que se cierra). 0,6 s."""
    x = np.zeros(int(0.6 * SR))
    mezclar(x, aire_por(0.42, 900, 4200, lambda u: np.sin(np.pi * np.clip(u * 0.62, 0, 0.5)) ** 1.2
                        * np.clip((1 - u) / 0.04, 0, 1)), 0.0)
    tt = tiempo(0.03)                                                      # la glotis que se cierra
    mezclar(x, 0.25 * filtro(rng.standard_normal(len(tt)), bajo=300, alto=1500) * np.exp(-tt / 0.006), 0.41)
    guardar("aguantar_aire", x, pico=0.6)


def soltar_aire():
    """Suelta el aire que aguantaba, despacio para no hacer ruido: una espiracion larga y temblorosa
    por la boca y, enseguida, una inspiracion honda. 2,4 s."""
    x = np.zeros(int(2.4 * SR))
    mezclar(x, aire_por(1.3, 250, 1700, lambda u: np.sin(np.pi * u) ** 1.5, temblor=9.0), 0.0)
    mezclar(x, 1.2 * aire_por(0.9, 500, 3200, lambda u: np.sin(np.pi * u) ** 1.3), 1.3)
    guardar("soltar_aire", x, pico=0.55)


def jadeo():
    """Se le acaba el aire: lo suelta de golpe, traga aire con la garganta cerrada (un silbido
    ronco), tose dos veces y respira rapido. 2,6 s. Es lo que oye Tomas desde lejos."""
    x = np.zeros(int(2.6 * SR))
    mezclar(x, 1.4 * aire_por(0.25, 200, 1500, lambda u: np.exp(-u * 3)), 0.0)          # suelta de golpe
    n = int(0.55 * SR)
    t = np.arange(n) / SR
    silbido = np.sin(2 * np.pi * np.cumsum(520 + 180 * t / 0.55) / SR) * 0.25
    trago = (filtro(rng.standard_normal(n), bajo=700, alto=4500) + silbido) * np.sin(np.pi * t / 0.55) ** 0.8
    mezclar(x, 1.6 * trago, 0.22)
    for en, fuerza in ((0.85, 1.0), (1.15, 0.7)):                                      # tos
        tt = tiempo(0.18)
        tos = filtro(rng.standard_normal(len(tt)), bajo=180, alto=2200) * np.exp(-tt / 0.05)
        tos += 0.5 * np.sin(2 * np.pi * 140 * tt) * np.exp(-tt / 0.04)
        mezclar(x, fuerza * 1.5 * tos, en)
    for i, en in enumerate(np.arange(1.45, 2.4, 0.36)):                                # respira rapido
        mezclar(x, (0.9 - 0.12 * i) * aire_por(0.3, 400, 2800, lambda u: np.sin(np.pi * u) ** 1.5), en)
    guardar("jadeo", suavizar_bordes(x), pico=0.85)


# Modos de una puerta de metal hueca (frecuencia, amplitud, cuanto tarda en apagarse)
PUERTA_METAL = [(62, 1.0, 0.18), (97, 0.8, 0.14), (151, 0.6, 0.10), (240, 0.45, 0.08), (410, 0.3, 0.05),
                (780, 0.25, 0.03), (1450, 0.2, 0.02)]


def puerta_escalera_cierra():
    """La puerta de una escalera, que se cierra sola (tiene brazo cierrapuertas): el soplido del
    brazo, la hoja de metal contra el marco y el clic del pestillo. El golpe cae a los 0,5 s.
    Suena en la escalera: concreto, mucho eco."""
    x = np.zeros(int(2.0 * SR))
    tt = tiempo(0.5)
    mezclar(x, 0.15 * filtro(rng.standard_normal(len(tt)), bajo=500, alto=2500) * np.sin(np.pi * tt / 0.5) ** 2, 0.0)
    tt = tiempo(1.2)
    hoja = sum(a * golpe(f * rng.uniform(0.98, 1.02), d, 1.2, rng.uniform(0, 2 * np.pi)) for f, a, d in PUERTA_METAL)
    contacto = filtro(rng.standard_normal(len(tt)), bajo=400, alto=4000) * np.exp(-tt / 0.006)
    mezclar(x, hoja + 0.6 * contacto, 0.5)
    tt = tiempo(0.04)
    mezclar(x, 0.5 * filtro(rng.standard_normal(len(tt)), bajo=2500, alto=8000) * np.exp(-tt / 0.003), 0.53)
    guardar("puerta_escalera_cierra", eco_pasillo(x, 0.35, cola=1.2))


def golpes_carmen():
    """Dona Carmen toca la puerta del 4B al empezar la Noche 2: dos golpes suaves y espaciados,
    con los nudillos de una mano vieja, oidos desde adentro. Distintos de los de la Noche 1."""
    x = np.zeros(int(1.6 * SR))
    for en, fuerza in ((0.0, 0.55), (0.5, 0.45)):
        mezclar(x, nudillo(fuerza), en + rng.uniform(-0.02, 0.02))
    guardar("golpes_carmen", eco(filtro(x, alto=1800), cola=0.45, mezcla=0.25, brillo=2000), pico=0.6)


def polaroid_disparo():
    """La Polaroid de Tomas al disparar (6.4): el clic del obturador, el chasquido del flash y
    enseguida el motor que saca la foto por adelante (0,45 s, lo que tarda en salir en el clip
    sacar_foto). Al final, el flash que se vuelve a cargar: un silbido agudo que sube. 1 s."""
    x = np.zeros(int(1.0 * SR))
    t = tiempo(0.03)
    mezclar(x, 0.9 * filtro(rng.standard_normal(len(t)), bajo=2000, alto=9000) * np.exp(-t / 0.003), 0.0)
    mezclar(x, 0.6 * filtro(rng.standard_normal(len(t)), bajo=800, alto=5000) * np.exp(-t / 0.006), 0.012)
    t = tiempo(0.45)
    f = 340 + 120 * np.sin(np.pi * t / 0.45)
    motor = 0.25 * np.sign(np.sin(2 * np.pi * np.cumsum(f) / SR)) + 0.3 * filtro(rng.standard_normal(len(t)), bajo=1500, alto=6000)
    mezclar(x, 0.7 * filtro(motor, alto=4000) * np.sin(np.pi * t / 0.45) ** 0.6, 0.05)
    t = tiempo(0.4)
    silbido = np.sin(2 * np.pi * np.cumsum(2500 + 3000 * t / 0.4) / SR) * np.exp(-((t - 0.2) / 0.2) ** 2)
    mezclar(x, 0.06 * silbido, 0.55)
    guardar("polaroid_disparo", eco_pasillo(x, 0.25, cola=0.6), pico=0.8)


def paso_arrastrado():
    """Un paso de Tomas muerto en las baldosas del pasillo (vuelta 5): la zapatilla que se apoya y
    se arrastra un poco antes de levantarse. En Unity suena con cada paso, un poco distinto."""
    x = np.zeros(int(0.7 * SR))
    t = tiempo(0.08)
    mezclar(x, filtro(rng.standard_normal(len(t)), bajo=120, alto=1200) * np.exp(-t / 0.015), 0.0)    # el apoyo
    t = tiempo(0.4)
    roce = filtro(rng.standard_normal(len(t)), bajo=900, alto=5000) * np.sin(np.pi * t / 0.4) ** 1.5
    roce *= 1 + 0.4 * np.sin(2 * np.pi * 23 * t)                                                       # la goma que vibra
    mezclar(x, 0.35 * roce, 0.05)
    guardar("paso_arrastrado", eco_pasillo(x, 0.3), pico=0.7)


def atrapado():
    """Tomas atrapa a Elias (vuelta 5; 6.7): un golpe grave, el timbre del telefono del 4B torcido y
    un ruido que se corta. Es el destello del recuerdo de aquella noche. 2,5 s."""
    x = np.zeros(int(2.5 * SR))
    t = tiempo(1.5)
    mezclar(x, sum(a * np.sin(2 * np.pi * f * t) * np.exp(-t / d) for f, a, d in ((38, 1.0, 0.5), (57, 0.6, 0.35), (90, 0.3, 0.2))), 0.0)
    for k in range(30):  # el timbre, como el del 4B pero bajado y a destiempo
        mezclar(x, 0.5 * campanazo(k % 2, 0.6, largo=1.0), 0.05 + k / 23.0 + rng.uniform(-0.01, 0.01))
    t = tiempo(1.2)
    ruido = filtro(rng.standard_normal(len(t)), bajo=200, alto=6000) * np.exp(-t / 0.5)
    mezclar(x, 0.6 * ruido, 0.0)
    x = np.tanh(2.5 * x)                                                                                 # saturado
    t = np.arange(len(x)) / SR
    x *= np.clip((2.4 - t) / 0.3, 0, 1)
    guardar("atrapado", x, pico=0.95)


def recortar_silencio(x, umbral=0.02):
    """Saca el silencio de antes y de despues de una voz."""
    i = np.nonzero(np.abs(x) > umbral * np.max(np.abs(x)))[0]
    return x[max(0, i[0] - 200):i[-1] + 800] if len(i) else x


def voz_tomas_contando():
    """Tomas muerto cuenta frente al elevador, como en las escondidas de ninos (vuelta 5, 6.7):
    «Uno, dos... diez. ¡Listo o no, ahi voy!». Un numero por segundo: Elias tiene diez segundos
    para esconderse. La frase final empieza a los 10,4 s. PROVISIONAL."""
    x = np.zeros(int(14.0 * SR))
    numeros = ["Uno", "Dos", "Tres", "Cuatro", "Cinco", "Seis", "Siete", "Ocho", "Nueve", "Diez"]
    for i, numero in enumerate(numeros):
        mezclar(x, recortar_silencio(sintetizar(numero + ".", tono=0.76)), 0.2 + i)
    mezclar(x, recortar_silencio(sintetizar("¡Listo o no, ahí voy!", tono=0.76)), 10.4)
    guardar("voz_tomas_contando", eco_pasillo(x, 0.3))


# ---------------------------------------------------------------------------
# Voces provisionales
# ---------------------------------------------------------------------------
def voz(nombre, texto, tono=0.8, detras_de_puerta=False):
    """Sintesis de voz de Windows (Sabina, es-MX), bajada de tono con ffmpeg. PROVISIONAL."""
    x = sintetizar(texto, tono, detras_de_puerta)
    guardar(nombre, eco(x, cola=0.3, mezcla=0.2 if detras_de_puerta else 0.12))


def sintetizar(texto, tono=0.8, detras_de_puerta=False):
    """La voz sintetica, sin eco."""
    with tempfile.TemporaryDirectory() as tmp:
        crudo = os.path.join(tmp, "crudo.wav")
        ps = ("Add-Type -AssemblyName System.Speech; "
              "$s = New-Object System.Speech.Synthesis.SpeechSynthesizer; "
              "$s.SelectVoice('Microsoft Sabina Desktop'); $s.Rate = -2; "
              f"$s.SetOutputToWaveFile('{crudo}'); $s.Speak('{texto}'); $s.Dispose()")
        subprocess.run(["powershell", "-NoProfile", "-Command", ps], check=True)
        filtros = [f"asetrate=22050*{tono}", "aresample=22050", f"atempo={1 / tono:.4f}"]
        if detras_de_puerta:
            filtros += ["lowpass=f=900", "highpass=f=120", "volume=0.8"]
        else:
            filtros += ["highpass=f=90"]
        salida = os.path.join(tmp, "listo.wav")
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", crudo, "-af", ",".join(filtros),
                        "-ar", str(SR), "-ac", "1", salida], check=True)
        with wave.open(salida, "rb") as w:
            return np.frombuffer(w.readframes(w.getnframes()), dtype=np.int16).astype(np.float64) / 32768


# ---------------------------------------------------------------------------
def main():
    telefono_timbre()
    telefono_descolgar()
    telefono_colgar()
    telefono_estatica()
    golpes_puerta()
    llave_manija()
    agua_taza()
    taza_loza()
    beber()
    ambiente_ciudad()
    zumbido_fluorescente()
    canerias()
    vecino_golpe()
    vecinos_murmullo()
    respiracion()
    latido()
    voces = "--sin-voces" not in sys.argv
    if voces:
        voz("voz_tomas_otra_vez_sin_dormir", "¿Otra vez sin dormir?")
        voz("voz_eli_abreme", "Eli... ábreme.", detras_de_puerta=True)

    # La Noche 2, con su propio azar: agregar sonidos aqui no cambia los de arriba
    global rng
    rng = np.random.default_rng(2)
    goteo()
    telefono_publico_timbre()
    elevador_zumbido()
    elevador_pasa()
    elevador_puertas()
    puerta_escalera_cierra()
    golpes_carmen()
    polaroid_disparo()
    paso_arrastrado()
    atrapado()
    if voces:
        voz_tomas_contando()

    # El elevador que baja a Nod (el final de la Noche 2), con su propio azar
    rng = np.random.default_rng(7)
    boton_cabina()
    elevador_baja()

    # Contener la respiracion en los escondites, con su propio azar
    rng = np.random.default_rng(11)
    aguantar_aire()
    soltar_aire()
    jadeo()


main()
