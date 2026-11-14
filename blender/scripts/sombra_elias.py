r"""
El cuerpo de Elias para la sombra.

En primera persona Elias es solo dos brazos, y su sombra en el piso y en las paredes eran
dos brazos flotando. Este es un cuerpo entero muy simple (cabeza, cuello, torso, cadera,
brazos colgando y piernas, 16 cajas) que en Unity no se dibuja: solo proyecta sombra
(propiedad solo_sombra, ver ImportadorArte.cs). Lo mueve SombraDeElias.cs: va debajo de la
camara y se achica cuando Elias se agacha.

Mide 1,73 m, con los ojos a 1,6 m, y mira hacia +Y (en Unity, hacia adelante, +Z): no es
un personaje animado, asi que no pasa por el giro de los humanoides.

Uso (PowerShell, desde la carpeta del proyecto):
  & "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --factory-startup `
      -P blender\scripts\sombra_elias.py -- blender

Salidas (dentro de la carpeta blender/):
  scenes/sombra_elias.blend
  renders/sombra_elias.png     el cuerpo de frente y de tres cuartos (1920x1080)

Y en el proyecto de Unity (ver exportar_unity.py):
  unity/Assets/Art/SombraElias/sombra_elias.fbx
  unity/Assets/Art/SombraElias/sombra_elias_escena.json
"""
import math
import os
import sys

import bmesh
import bpy

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import exportar_unity  # noqa: E402

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ROOT = os.path.abspath(ARGS[0]) if ARGS else os.getcwd()
SCENE_DIR = os.path.join(ROOT, "scenes")
RENDER_DIR = os.path.join(ROOT, "renders")

# Cada pieza va de un rectangulo de abajo a uno de arriba: (x, y, z, ancho, fondo).
# x es el costado (los dos lados se hacen solos), y el frente, z la altura.
CENTRO = [
    ((0.0, 0.0, 0.86, 0.30, 0.17), (0.0, 0.0, 1.02, 0.30, 0.18)),      # cadera
    ((0.0, 0.0, 1.02, 0.30, 0.18), (0.0, 0.0, 1.42, 0.38, 0.20)),      # torso, hasta los hombros
    ((0.0, 0.0, 1.42, 0.10, 0.10), (0.0, 0.01, 1.50, 0.10, 0.10)),     # cuello
    ((0.0, 0.01, 1.50, 0.14, 0.17), (0.0, 0.01, 1.73, 0.16, 0.20)),    # cabeza
]
LADO = [
    ((0.09, 0.05, 0.00, 0.10, 0.26), (0.09, 0.05, 0.07, 0.09, 0.24)),      # pie
    ((0.09, 0.00, 0.07, 0.09, 0.10), (0.095, 0.00, 0.48, 0.11, 0.12)),     # pantorrilla
    ((0.095, 0.00, 0.48, 0.11, 0.12), (0.10, 0.00, 0.88, 0.14, 0.15)),     # muslo
    ((0.245, 0.00, 1.10, 0.075, 0.085), (0.225, 0.00, 1.41, 0.085, 0.10)), # brazo
    ((0.255, 0.03, 0.85, 0.060, 0.065), (0.245, 0.00, 1.10, 0.075, 0.085)),  # antebrazo
    ((0.255, 0.04, 0.74, 0.035, 0.075), (0.255, 0.03, 0.85, 0.050, 0.070)),  # mano
]


def pieza(bm, abajo, arriba, lado=1):
    anillos = []
    for x, y, z, ancho, fondo in (abajo, arriba):
        x *= lado
        anillos.append([bm.verts.new((x + sx * ancho / 2, y + sy * fondo / 2, z))
                        for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
    a, b = anillos
    bm.faces.new(a[::-1])
    bm.faces.new(b)
    for i in range(4):
        j = (i + 1) % 4
        bm.faces.new((a[i], a[j], b[j], b[i]))


def cuerpo():
    bm = bmesh.new()
    for abajo, arriba in CENTRO:
        pieza(bm, abajo, arriba)
    for abajo, arriba in LADO:
        for lado in (1, -1):
            pieza(bm, abajo, arriba, lado)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new("Sombra_Elias")
    bm.to_mesh(me)
    tris = sum(len(f.verts) - 2 for f in bm.faces)
    bm.free()
    return me, tris


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene

    me, tris = cuerpo()
    mat = bpy.data.materials.new("SombraElias")
    mat.diffuse_color = (0.05, 0.05, 0.06, 1.0)
    me.materials.append(mat)
    ob = bpy.data.objects.new("Sombra_Elias", me)
    ob["solo_sombra"] = 1   # Unity: no se dibuja ni se choca, solo proyecta sombra
    col = bpy.data.collections.new("Sombra")
    scene.collection.children.link(col)
    col.objects.link(ob)
    print(f"[info] sombra de Elias: {tris} triangulos, {max(v.co.z for v in me.vertices):.2f} m de alto")

    # Solo para el render: el mismo cuerpo de tres cuartos, al lado, y la camara
    solo = bpy.data.collections.new("SoloRender")
    scene.collection.children.link(solo)
    copia = bpy.data.objects.new("Sombra_Elias_tres_cuartos", me)
    copia.location = (-1.0, 0.0, 0.0)
    copia.rotation_euler = (0.0, 0.0, math.radians(50))
    solo.objects.link(copia)
    cd = bpy.data.cameras.new("Cam_sombra")
    cd.type = "ORTHO"
    cd.ortho_scale = 3.6
    cam = bpy.data.objects.new("Cam_sombra", cd)
    cam.location = (-0.5, 6.0, 0.9)
    cam.rotation_euler = (math.radians(90), 0.0, math.radians(180))
    solo.objects.link(cam)
    scene.camera = cam

    scene.world = bpy.data.worlds.new("Fondo")
    scene.world.color = (0.55, 0.57, 0.55)
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "MATERIAL"
    scene.display.shading.show_object_outline = True
    scene.render.resolution_x, scene.render.resolution_y = 1920, 1080
    scene.render.image_settings.file_format = "PNG"
    scene.render.filepath = os.path.join(RENDER_DIR, "sombra_elias.png")

    os.makedirs(SCENE_DIR, exist_ok=True)
    os.makedirs(RENDER_DIR, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(SCENE_DIR, "sombra_elias.blend"))
    bpy.ops.render.render(write_still=True)
    print("[render] sombra_elias.png")

    exportar_unity.exportar(ROOT, "SombraElias", "sombra_elias", objetos=[ob])


main()
