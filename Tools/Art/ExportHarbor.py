"""Blender 4.3에서 비눗방울 만 원본을 내보낸다. 기본 동작은 .blend 읽기 전용이다.
blender -b -t 4 --factory-startup --python-exit-code 1 -P Tools/Art/ExportHarbor.py
-- 뒤에 --regenerate를 명시해야 원본을 다시 생성한다. --preview 파일명으로 정물도 렌더한다.
-- --check는 .blend에서 계산한 BAY2와 기존 .bytes를 비교만 한다.

비눗방울 만 전용 구조 키트. 원본은 수정 가능한 부품, 게임용은 부품군마다
하나의 메시로 굽는다. x, y, z = 오른쪽, 코스 전방, 위쪽 (선수는 -Y).
"""
from math import pi, cos, sin, sqrt, radians
from pathlib import Path
from struct import pack
import argparse
import sys
import bpy
from mathutils import Vector, Euler
from mathutils.bvhtree import BVHTree

art = Path(__file__).resolve().parent
binary = art.parents[1] / "Assets/_Project/Art/Resources/Factory/BubbleHarbor.bytes"
model = art / "Direction/BubbleHarbor.blend"
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--regenerate", action="store_true", help="생성 코드의 원형으로 .blend 파일 덮어쓰기")
parser.add_argument("--output", type=Path, default=binary, help="게임용 .bytes 경로")
parser.add_argument("--preview", type=Path, help="정물 이미지 저장 경로")
parser.add_argument("--check", action="store_true", help="파일을 쓰지 않고 게임 데이터가 원본과 같은지 검사")
args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
if args.check and (args.regenerate or args.preview):
    parser.error("--check와 --regenerate 또는 --preview를 함께 쓸 수 없습니다.")
if not bpy.app.background:
    raise RuntimeError("편집 중인 파일을 보호하려면 Blender -b로 실행하세요.")
if args.output.suffix != ".bytes" or (args.preview and args.preview.suffix != ".png"):
    raise ValueError("모델은 .bytes, 미리보기는 .png 경로를 지정하세요.")
if args.regenerate:
    bpy.ops.wm.read_factory_settings(use_empty=True)
else:
    bpy.ops.wm.open_mainfile(filepath=str(model), load_ui=False, use_scripts=False)
bpy.context.preferences.filepaths.save_version = 0
scene = bpy.context.scene
palette = {
    "Ink": "172454", "Sea": "126698", "Pool": "0ABFB8", "Mint": "85F4D5",
    "Frost": "F9FFFD", "Belly": "FFF0C3", "Taxi": "FFB828", "Honey": "FF7D21",
    "Mango": "FF5E3F", "Rose": "EC3257", "Blush": "FF7666", "Lens": "11416B",
    "Surf": "4ADCFA", "Copper": "D9512F", "Shell": "FFDB59", "Wake": "B4F9FF",
}
paints = {}
for name, colour in palette.items():
    # 사용하지 않는 도료는 Blender에서 파일에 남기지 않는다. 빈 슬롯도 순서를 보존한다.
    if not args.regenerate and name in bpy.data.materials:
        paints[name] = bpy.data.materials[name]
        continue
    m = bpy.data.materials.new(name)
    rgb = [c / 3294.6 if c < 11 else ((c / 255 + .055) / 1.055) ** 2.4
           for c in bytes.fromhex(colour)]
    m.use_fake_user = True
    m.diffuse_color = (*rgb, 1)
    m.roughness = .23 if name in ("Lens", "Ink", "Surf") else .34
    paints[name] = m

parts = {}


def group(name, location):
    global parent
    parent = bpy.data.objects.new(name, None)
    parent.location = location
    parent.empty_display_size = .19
    scene.collection.objects.link(parent)
    parts[name] = parent


def finish(name, colour, rotation=(0, 0, 0), bevel=0):
    o = bpy.context.object
    o.name = name
    o.parent = parent
    o.data.materials.append(paints[colour])
    o.rotation_euler = Euler(tuple(map(radians, rotation)))
    if o.type == 'MESH':
        for face in o.data.polygons:
            face.use_smooth = True
    if bevel:
        edge = o.modifiers.new("Soft mould", 'BEVEL')
        edge.width = bevel
        edge.segments = 3
        edge.angle_limit = .64
        o.modifiers.new("Face weights", 'WEIGHTED_NORMAL').keep_sharp = True
    return o


def orb(name, c, p, scale, rotation=(0, 0, 0), n=16):
    # Blender의 UV 구 생성기는 스레드에 따라 정점 순서가 달라진다.
    # 같은 버전에서 다시 내보내도 정점·인덱스 순서가 같도록 위도순으로 만든다.
    vertices = [(0, 0, -1)]
    faces = []
    for latitude in range(1, n // 2):
        angle = latitude * 2 * pi / n
        for j in range(n):
            a = j * 2 * pi / n
            vertices.append((sin(angle) * cos(a), sin(angle) * sin(a), -cos(angle)))
            k = 1 + (latitude - 1) * n + j
            after = k + 1 if j + 1 < n else k + 1 - n
            faces.append((0, after, k) if latitude == 1 else (k - n, after - n, after, k))
            if latitude == n // 2 - 1:
                faces.append((k, after, 1 + (n // 2 - 1) * n))
    vertices.append((0, 0, 1))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    scene.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    obj.location = p
    o = finish(name, c, rotation)
    o.scale = scale
    return o


def can(name, c, p, r, h, rotation=(0, 0, 0), n=24):
    bpy.ops.mesh.primitive_cylinder_add(location=p, radius=r, depth=h, vertices=n)
    finish(name, c, rotation, min(.053, h * .31, r * .18))


def ring(name, c, p, r, tube, rotation=(0, 0, 0), stripe=None, n=32):
    bpy.ops.mesh.primitive_torus_add(location=p, major_radius=r, minor_radius=tube,
                                    major_segments=n, minor_segments=10)
    o = finish(name, c, rotation)
    if stripe:
        o.data.materials.append(paints[stripe])
        for f in o.data.polygons:
            x, y, _ = f.center
            f.material_index = int(min(abs(x), abs(y)) < .435 * max(abs(x), abs(y)))
    return o


def pipe(name, c, points, r):
    curve = bpy.data.curves.new(name, 'CURVE')
    curve.dimensions = '3D'
    curve.bevel_depth = r
    curve.bevel_resolution = 1
    curve.resolution_u = 4
    curve.use_fill_caps = True
    path = curve.splines.new('BEZIER')
    path.bezier_points.add(len(points) - 1)
    for knot, p in zip(path.bezier_points, points):
        knot.co, knot.handle_left_type, knot.handle_right_type = p, 'AUTO', 'AUTO'
    o = bpy.data.objects.new(name, curve)
    scene.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o
    finish(name, c)


# 구조 잠수정. 하부 도색은 별도 겹친 구체 대신 하나의 선체 위도로 나눈다.
if not args.regenerate:
    # 파일 안의 오브젝트 정렬이나 선택 순서에 영향을 받지 않는 공용 슬롯이다.
    parts = {key: scene.objects[key] for key in ("Skipper", "Bell", "Pump", "Impeller")}
else:
    group("Skipper", (0, .7, .6))
    hull = orb("Pear hull", "Taxi", (0, 0, 0), (1.46, 2.02, 1.34), n=40)
    for v in hull.data.vertices:
        v.co.x *= 1 - .21 * v.co.y
        v.co.z *= 1 - .16 * v.co.y
    hull.data.update()
    for c in ("Belly", "Honey"):
        hull.data.materials.append(paints[c])
    for f in hull.data.polygons:
        f.material_index = 1 if f.center.z < -.28 else 2 if f.center.z < -.16 else 0
    for s in (-1, 1):
        orb("Enamel eye", "Ink", (s * .66, -1.842, .17), (.177, .119, .243), (5, 0, s * 24), 20)
        orb("Catchlight", "Frost", (s * .66 - .042, -1.95, .252), (.053, .046, .058), n=12)
        orb("Cheek", "Blush", (s * .94, -1.69, -.105), (.19, .058, .105), (0, 0, s * 37))
        orb("Flipper", "Mango", (s * 1.54, .34, -.58), (.66, .47, .176), (0, s * 18, s * 20), 20)
        orb("Tail", "Mango", (s * .51, 2.36, .47), (.83, .354, .205), (0, -s * 17, s * 16), 20)
        # 2차 색띠, 고무 개스킷, 유리, 반사점의 동심원 구조.
        for c, x, r, h in (("Honey", 1.383, .547, .21), ("Frost", 1.461, .47, .2), ("Ink", 1.557, .382, .125)):
            can("Porthole", c, (s * x, -.318, .226), r, h, (0, 90, 0))
        orb("Porthole glass", "Sea", (s * 1.612, -.318, .226), (.11, .295, .295), n=20)
        orb("Reflected sky", "Wake", (s * 1.705, -.39, .355), (.029, .068, .107), (33, 0, 0), 12)
        for i in range(3):
            orb("Gill", "Copper", (s * (1.285 - i * .096), .547 + .186 * i, .04),
                (.087, .064, .226 - i * .033), (-13, 0, s * 26), 12)
    pipe("Smile", "Ink", [(-.24, -1.994, -.058), (0, -2.014, -.158), (.24, -1.994, -.058)], .032)
    orb("Tail stem", "Honey", (0, 1.918, .21), (.43, .52, .33))
    # 갑판 기계실, 쌍색 띠와 회전식 잠망경
    can("Hatch", "Honey", (0, .104, 1.263), .846, .193)
    can("Pilot house", "Belly", (0, .104, 1.48), .766, .42)
    can("Pilot glass", "Lens", (0, .104, 1.576), .782, .27)
    for i in range(7):
        a = i * 2 * pi / 7
        can("Stanchion", "Frost", (.766 * sin(a), .104 + .766 * cos(a), 1.56), .05, .3, n=10)
    can("Cap brim", "Mango", (0, .104, 1.743), .89, .147)
    orb("Cap", "Mango", (0, .104, 1.792), (.784, .784, .227), n=24)
    pipe("Periscope", "Pool", [(0, .104, 1.954), (0, .104, 2.304), (0, -.077, 2.49), (0, -.32, 2.49)], .13)
    can("Housing", "Frost", (0, -.414, 2.49), .244, .28, (90, 0, 0))
    can("Lens rim", "Ink", (0, -.545, 2.49), .21, .121, (90, 0, 0))
    orb("Lens", "Surf", (0, -.6, 2.49), (.177, .09, .177))
    orb("Lens glint", "Frost", (-.055, -.68, 2.558), (.041, .027, .041), n=12)
    ring("Float collar", "Pool", (0, -.07, -1.041), 1.079, .219, stripe="Mint").scale.y = 1.329
    orb("Ballast", "Sea", (0, -.07, -1.126), (1.034, 1.38, .35), n=24)

    # 등부표. 산호 가지가 부표의 물결 방향과 이어진다.
    group("Bell", (-3.65, -.73, -.73))
    orb("Keel", "Sea", (0, 0, -.12), (.91, .91, .62), n=20)
    ring("Life preserver", "Mango", (0, 0, 0), .811, .24, stripe="Frost")
    can("Foot", "Ink", (0, 0, .143), .678, .211)
    can("Body", "Frost", (0, 0, .653), .455, .918)
    can("Stripe", "Mango", (0, 0, .687), .469, .344)
    can("Turret", "Ink", (0, 0, 1.191), .571, .191)
    can("Lantern", "Shell", (0, 0, 1.519), .382, .515)
    for i in range(4):
        a = (i + .5) * pi / 2
        can("Guard", "Honey", (.39 * sin(a), .39 * cos(a), 1.527), .046, .546, n=10)
    orb("Bonnet", "Mango", (0, 0, 1.82), (.537, .537, .204), n=20)
    ring("Shackle", "Ink", (0, 0, 2.059), .154, .065, (90, 0, 0), n=16)
    for i, (x, y, a) in enumerate(((-.81, .4, -29), (.92, .29, 21), (1.01, .22, 58))):
        orb("Sea lettuce", ("Pool", "Mint", "Pool")[i], (x, y, .522), (.141, .103, .528), (0, a, 0), 12)

    # 섬 하부의 공기 펌프. 축 -Y 기준, 프레임과 날개로 분리한다.
    group("Pump", (4.39, 0, .19))
    can("Blower", "Pool", (0, .287, 0), 1.11, .81, (90, 0, 0), 32)
    can("Fan well", "Ink", (0, -.084, 0), .953, .222, (90, 0, 0), 32)
    ring("Rubber", "Mango", (0, -.214, 0), .99, .158, (90, 0, 0), "Frost")
    ring("Metal", "Sea", (0, -.018, 0), 1.053, .085, (90, 0, 0))
    for s in (-1, 1):
        pipe("Feed", "Taxi", [(s * .93, .34, 0), (s * 1.442, .34, .105), (s * 1.558, .34, .98)], .129)
        can("Seal", "Sea", (s * 1.558, .34, .91), .207, .227, n=16)

    group("Impeller", (4.39, 0, .19))
    for i in range(5):
        a = i * 2 * pi / 5
        orb("Fan blade", "Mint", (.458 * sin(a), -.271, .458 * cos(a)), (.173, .063, .339),
            (0, a * 180 / pi + 23, 0), 12)
    orb("Rotor hub", "Taxi", (0, -.34, 0), (.28, .165, .28))

bpy.context.view_layer.update()


def bake(root):
    # Blender의 면별 법선을 보존한다. UV의 U는 도료, V는 금형 이음새와
    # 볼트 접합부의 차폐 정도다. 게임 쪽은 라이팅을 따로 계산한다.
    graph = bpy.context.evaluated_depsgraph_get()
    vertices, faces, table = [], [], {}
    for child in sorted(root.children, key=lambda item: item.name):
        if child.children or child.type not in {"MESH", "CURVE"}:
            raise ValueError(f"{child.name}을 부품 그룹 바로 아래의 메시 또는 곡선으로 배치하세요.")
        obj = child.evaluated_get(graph)
        mesh = obj.to_mesh()
        mesh.calc_loop_triangles()
        transform = obj.matrix_local.copy()
        normal_matrix = transform.to_3x3().inverted().transposed()
        reflected = transform.to_3x3().determinant() < 0
        # 같은 메시라도 오브젝트에 직접 연결한 도료가 있으면 그 설정을 우선한다.
        slots = list(mesh.materials)
        for i, override in enumerate(obj.material_slots):
            if override.link == 'OBJECT' and i < len(slots):
                slots[i] = override.material
        for tri in mesh.loop_triangles:
            slot = tri.material_index
            material = slots[slot] if slot < len(slots) else None
            if not material or material.name not in paints:
                raise ValueError(f"{child.name}의 재질 슬롯 {slot}에 지정된 16색 도료를 할당하세요.")
            colour = list(paints).index(material.name)
            ids = []
            for loop, index in zip(tri.loops, tri.vertices):
                p = transform @ mesh.vertices[index].co
                n = (normal_matrix @ mesh.corner_normals[loop].vector).normalized()
                if not .999 < n.length < 1.001:
                    raise ValueError(f"{child.name}의 면 법선을 확인하세요.")
                key = (*p, *(round(f * 32767) for f in n), colour)
                if key not in table:
                    table[key] = len(vertices)
                    vertices.append((p, n, colour))
                ids.append(table[key])
            if reflected:
                ids.reverse()
            faces.append(ids)
        obj.to_mesh_clear()
    if not faces or not vertices or any(not p.length < 4.0 for p, _, _ in vertices):
        raise ValueError(f"{root.name}에 메시가 없거나 허용 반경 4m를 벗어났습니다.")
    if max(len(vertices), len(faces)) > 65535:
        raise ValueError(f"{root.name}의 정점 또는 삼각형 수가 16비트 범위를 벗어났습니다.")
    tree = BVHTree.FromPolygons([v[0] for v in vertices], faces, all_triangles=True)
    directions = []
    for i in range(20):
        t = (i + .5) / 20
        a = i * 2.39996323
        directions.append(Vector((cos(a) * sqrt(t), sin(a) * sqrt(t), sqrt(1 - t))))
    buf = bytearray(pack('<HH', len(vertices), len(faces)))
    for p, n, colour in vertices:
        frame = n.to_track_quat('Z', 'Y')
        visibility = 0
        for ray in directions:
            distance = tree.ray_cast(p + .005 * n, frame @ ray, .42)[3]
            visibility += 1 if distance is None else distance / .42
        ao = round(255 * visibility / len(directions))
        buf += pack('<fffhhhBB', p.x, p.z, p.y, *(round(f * 32767) for f in (n.x, n.z, n.y)), colour, ao)
    for a, b, c in faces:
        buf += pack('<HHH', a, c, b)  # Blender +Z 위쪽 => Unity +Y 위쪽
    print(root.name, len(vertices), 'vertices', len(faces), 'triangles')
    return buf


def srgb(v):
    channel = 12.92 * v if v <= .0031308 else 1.055 * v ** (1 / 2.4) - .055
    return max(0, min(255, round(255 * channel)))


# BAY1의 RGB와 메시 블록 사이에 선형 마감 표만 추가한다. 렌더러에서
# 반사 폭을 조정할 수 있도록 뷰포트의 거칠기·금속도를 그대로 보존한다.
payload = bytearray(b'BAY2')
for material in paints.values():
    payload += bytes(srgb(v) for v in material.diffuse_color[:3])
for material in paints.values():
    payload += bytes(round(255 * v) for v in (material.roughness, material.metallic))
for part in parts.values():
    payload += bake(part)
if args.check:
    if not args.output.is_file() or payload != args.output.read_bytes():
        raise ValueError(f"Blender 원본과 게임 데이터가 다르거나 출력 파일이 없습니다. 다시 내보내세요. {args.output}")
    print("BAY2 OK", len(payload), "bytes")
else:
    # 이전 메시가 중간에 잘린 상태로 Unity에 임포트되지 않도록 같은 폴더에서 교체한다.
    temporary = args.output.with_name("." + args.output.name + ".tmp")
    try:
        temporary.write_bytes(payload)
        temporary.replace(args.output)
    finally:
        temporary.unlink(missing_ok=True)


def aim(obj, pt):
    obj.rotation_euler = (Vector(pt) - obj.location).to_track_quat('-Z', 'Y').to_euler()


if args.regenerate:
    bpy.ops.object.camera_add(location=(5.95, -15.8, 6.64))
    scene.camera = bpy.context.object
    scene.camera.data.type = 'ORTHO'
    scene.camera.data.ortho_scale = 13.68
    aim(scene.camera, (.26, 0, .6))
    for loc, tint, energy, width in [
        ((-4, -4, 7), (1, .9, .76), 1080, 4),
        ((7, -5, 1), (.7, .91, 1), 620, 5),
        ((-2, 5, 6), (.71, .96, 1), 1290, 3.5)
    ]:
        bpy.ops.object.light_add(type='AREA', location=loc)
        lamp = bpy.context.object
        lamp.data.color, lamp.data.energy, lamp.data.size = tint, energy, width
        aim(lamp, (0, 0, 0))
    scene.world = bpy.data.worlds.new("Tidal pool")
    scene.world.color = (.059, .278, .311)
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 80
    scene.cycles.use_denoising = False
    scene.render.resolution_x, scene.render.resolution_y = 1440, 792
    scene.render.resolution_percentage = 100
    scene.view_settings.view_transform = 'AgX'
    scene.view_settings.look = 'AgX - Medium High Contrast'
    for area in bpy.context.screen.areas:
        if area.type == 'VIEW_3D':
            area.spaces.active.region_3d.view_perspective = 'CAMERA'
            area.spaces.active.shading.color_type = 'MATERIAL'
            area.spaces.active.overlay.show_overlays = False
    bpy.ops.object.select_all(action='DESELECT')
    bpy.ops.wm.save_as_mainfile(filepath=str(model), compress=True)
if args.preview:
    scene.render.filepath = str(args.preview.resolve())
    bpy.ops.render.render(write_still=True)
