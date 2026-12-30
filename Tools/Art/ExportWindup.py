"""WindupStudy.blend → Unity용 관절별 메시. Blender 4.3.2, 저장소 루트에서 실행.
blender -b --disable-autoexec Tools/Art/Direction/WindupStudy.blend --python-exit-code 1 -P Tools/Art/ExportWindup.py
"""
import math
import struct
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

DEST = Path(__file__).resolve().parents[2] / "Assets/_Project/Models/Windup.bytes"
SOURCE = bpy.data.objects["Clementine"]
HEAD = bpy.data.objects["Head"]
# 피벗은 Unity의 기존 몸통 원점을 유지한다. 로봇의 바닥, 머리, 태엽 높이는 원본 기준.
SCALE = .66
PALETTE = ("Slate rubber", "Honey ABS", "Milk", "Brass", "Gasket", "Indication",
           "Blush", "Screw", "Signal", "Tangerine", "Tinted glass", "Peppermint")
BONES = ["Body", "Head", "Key", "LeftArm", "RightArm", "LeftLeg", "RightLeg",
         "LeftElbow", "RightElbow", "LeftHand", "RightHand", "LeftKnee", "RightKnee",
         "LeftBoot", "RightBoot"]
ORIGIN = Vector((0, 0, (.84 - .028) / SCALE))
PIVOTS = [ORIGIN, HEAD.location.copy(), bpy.data.objects["Key"].location.copy()]
for joint, z in (("Arm", 0), ("Boot", 0), ("Arm", -.202), ("Arm", -.36),
                 ("Boot", -.126), ("Boot", -.245)):
    for suffix in (".001", ""):
        PIVOTS.append(bpy.data.objects[joint + suffix].location + Vector((0, 0, z)))


def axes(v):
    return -v.x, v.z, -v.y


def shell():
    # 한 덩어리로 읽히는 외장만 내보낸다. 원본 Blender 파일과 관절 원점은 그대로 둔다.
    # 조각마다 용도와 스킨을 한 번만 정해 가까운 모델과 먼 모델이 같은 색을 쓴다.
    parts = []
    source_objects = set(SOURCE.children_recursive)

    def mount(name, joint, material, group="Frame", scale=(1, 1, 1), shift=(0, 0, 0)):
        obj = bpy.data.objects[name]
        if obj not in source_objects:
            raise ValueError(f"기본 로봇에서 찾을 수 없는 부품 {name}")
        obj.scale = Vector(a * b for a, b in zip(obj.scale, scale))
        obj.location += Vector(shift)
        pivot = PIVOTS[1] if group in ("Visor", "Mark", "Eyes") else ORIGIN
        if group == "Eyes":
            pivot = pivot + Vector((0, -.679, -.055))
        parts.append((obj, group, pivot, joint, PALETTE.index(material)))

    # 모자 장식과 신호등은 원래 높이에 닿아야 한다. 머리와 몸통을 모두 플레이어 색으로 칠한다.
    mount("Milk", 1, "Tangerine", "Suit", (1.095, 1.075, 1.176), (0, .063, .087))
    mount("Slate rubber", 1, "Slate rubber", scale=(1.025, .99, 1.05), shift=(0, .01, .114))
    mount("Tinted glass", 1, "Tinted glass", "Visor", (1.075, 1, 1.15), (0, 0, .083))
    # 눈의 중심과 깊이는 교체 가능한 표정과 맞추고 세로로 긴 두 눈만 남긴다.
    for eye in ("Signal", "Signal.001"):
        mount(eye, 1, "Signal", "Eyes", (1.37, 1, 1.27))
    for ear, side in (("Honey ABS", -1), ("Honey ABS.001", 1)):
        mount(ear, 1, "Milk", "Mark", (.91, .91, 1.28), (.018 * side, 0, .063))

    # 가슴은 비워 둔다. 사용자가 선택한 배지만 몸통에 닿도록 앞면을 약간 늘린다.
    mount("Tangerine.003", 0, "Tangerine", "Suit", (1.02, 1.055, 1.04), (0, -.034, 0))
    mount("Gasket", 0, "Slate rubber")
    mount("Brass.007", 0, "Honey ABS")
    for loop in ("Honey ABS.014", "Honey ABS.015", "Honey ABS.016"):
        mount(loop, 2, "Honey ABS")

    # 연결축과 팔꿈치·무릎은 같은 고무색으로 묶고 장갑과 신발을 각각 하나의 둥근 조각으로 만든다.
    # 원본의 좌우 순서로 어깨, 팔꿈치, 손, 허벅지, 무릎, 발을 묶는다.
    limbs = (
        ("Slate rubber.016", "Slate rubber.017", "Milk.006", "Slate rubber.019", "Honey ABS.013", "Slate rubber.020"),
        ("Slate rubber.010", "Slate rubber.011", "Milk.002", "Slate rubber.013", "Honey ABS.010", "Slate rubber.014"),
    )
    for side, (arm, elbow, hand, leg, knee, boot) in enumerate(limbs):
        mount(arm, 3 + side, "Slate rubber")
        mount(elbow, 7 + side, "Slate rubber", scale=(1.22, 1.22, 1.20))
        mount(hand, 9 + side, "Milk", scale=(1.08, 1.12, 1.20), shift=(0, 0, .035))
        mount(leg, 5 + side, "Slate rubber")
        mount(knee, 11 + side, "Slate rubber", scale=(.81, .81, 1.38))
        mount(boot, 13 + side, "Milk", scale=(.97, 1.13, 1.14), shift=(0, -.05, -.05))
    return parts


def optimize(o, far):
    # 원본의 모서리 프로필과 색은 보존하고 작은 부품의 세그먼트를 줄인다.
    for mod in o.modifiers:
        if mod.type == 'BEVEL':
            # 머리와 바이저가 만나는 곡선은 더 촘촘하게, 신호와 작은 축은 간결하게 유지한다.
            near = 6 if mod.width > .2 else 4 if mod.width > .1 else 2
            mod.segments = near // 2 if far else near
    size = len(o.data.vertices)
    if size <= 8:
        return
    if size == 842:
        ratio = .036 if far else .086
    elif size == 576:
        ratio = .16 if far else .36
    else:
        ratio = .073 if far else .149
    dec = o.modifiers.get("Game resolution") or o.modifiers.new("Game resolution", 'DECIMATE')
    dec.ratio = ratio


class Section:
    def __init__(self):
        self.data = {}
        self.tris = []

    def vertex(self, coord, normal, pigment, bone):
        key = (*[round(v, 6) for v in coord], *[round(v, 5) for v in normal], pigment, bone)
        self.tris.append(self.data.setdefault(key, len(self.data)))

    def add(self, obj, graph, pivot, bone, pigment, scale=SCALE):
        evaluated = obj.evaluated_get(graph)
        data = evaluated.data
        matrix = Matrix.Translation(-pivot) @ evaluated.matrix_world
        normal_mat = matrix.to_3x3().inverted().transposed()
        data.calc_loop_triangles()
        normals = data.corner_normals
        for tri in data.loop_triangles:
            # 좌우 손과 법선이 전환 뒤에도 일치하도록 삼각형 순서를 뒤집는다.
            for i in reversed(tri.loops):
                pos = (matrix @ data.vertices[data.loops[i].vertex_index].co) * scale
                self.vertex(axes(pos), axes((normal_mat @ normals[i].vector).normalized()), pigment, bone)

    def prism(self, poly, z, depth, pigment):
        # 앞면은 +Z. 겹치지 않는 볼록 다각형으로 장식 조각을 구성한다.
        pts = [Vector((x, y, z)) for x, y in poly]
        if (pts[1]-pts[0]).cross(pts[2]-pts[0]).z < 0:
            pts.reverse()
        lower = [v - Vector((0, 0, depth)) for v in pts]
        for ring, sign in ((pts, 1), (lower[::-1], -1)):
            for i in range(1, len(pts)-1):
                for v in (ring[0], ring[i], ring[i+1]):
                    self.vertex(v, (0, 0, sign), pigment, 0)
        for i, a in enumerate(pts):
            j = (i+1) % len(pts)
            n = (lower[i]-a).cross(pts[j]-a).normalized()
            for v in (a, lower[i], pts[j], pts[j], lower[i], lower[j]):
                self.vertex(v, n, pigment, 0)

    def line(self, a, b, w, z, depth, pigment):
        a, b = Vector(a), Vector(b)
        offset = Vector((b.y-a.y, a.x-b.x)).normalized()*w/2
        self.prism([a+offset,b+offset,b-offset,a-offset], z, depth, pigment)

    def write(self, f, name):
        assert len(self.data) < 65536 and self.tris and len(self.tris) % 3 == 0
        f.write(struct.pack('<16sii', name.encode('ascii'), len(self.data), len(self.tris)))
        for key in self.data:
            f.write(struct.pack('<6fBB', *key))
        f.write(struct.pack('<%dH' % len(self.tris), *self.tris))
        print(name, len(self.data), len(self.tris)//3)


def accessories(sections):
    # 기본 작업복에 선택해서 끼우는 교체용 배지.
    for name in ('Stripes', 'Bolt'):
        sections[name].prism([(-.125,-.35),(.125,-.35),(.125,-.19),(-.125,-.19)],.306,.036,4)
    for side in (-1,1):
        x = .158*side
        for half in (-1,1):
            sections['Happy'].line((x+half*.054,-.017),(x,.034),.031,.018,.032,8)
        sections['Focus'].line((x-side*.049,-.022),(x+side*.05,.034),.039,.018,.032,8)
        for i in range(3):
            sections['Wings'].line((side*.46,.106-i*.055),
                                   (side*(.775-.048*i),.303-i*.101),.071,.039,.115,1 if i==0 else 2)
        for size,z,color in ((1,.116,0),(.76,.131,1),(.46,.139,6)):
            ear = [(side*.34+u*size,.44+v*size) for u,v in
                   [(-.15,-.14),(.15,-.14),(.036*side,.174)]]
            sections['Ears'].prism(ear,z,z+.012 if size == 1 else .025,color)
        sections['Stripes'].line((side*.096,-.323),(side*.029,-.218),.04,.314,.023,1)
    for j in range(5):
        angle = 2*math.pi*j/5
        def point(k, radius):
            return (radius*math.sin(k),.604+radius*math.cos(k))
        sections['Star'].prism([(0,.604),point(angle-.628,.09),point(angle,.189),
                                 point(angle+.628,.09)],.228,.306,1)
    sections['Bolt'].prism([(-.09,-.284),(-.015,-.202),(.075,-.202),(-.015,-.284)],.314,.022,1)
    sections['Bolt'].prism([(-.026,-.338),(.086,-.256),(-.012,-.256)],.315,.024,1)
    # 별·안테나·렌즈가 공유하는 지름 1의 저폴리 구
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=.5)
    sphere=bpy.context.object
    for face in sphere.data.polygons:
        face.use_smooth=True
    # 안테나와 기절 표식의 크기는 Unity에서 지정하므로 원본 캐릭터 배율을 두 번 적용하지 않는다.
    sections['Signal'].add(sphere,bpy.context.evaluated_depsgraph_get(),Vector((0,0,0)),0,0,scale=1)


def export():
    from collections import defaultdict
    sections = defaultdict(Section)
    SOURCE.location=(0,0,0)
    for obj in SOURCE.children_recursive + [SOURCE]:
        if obj.type=='EMPTY':
            obj.rotation_euler=(0,0,0)
    parts = shell()
    for far in [False,True]:
        for o, *_ in parts:
            optimize(o,far)
        graph = bpy.context.evaluated_depsgraph_get()
        for o, name, pivot, bone, pigment in parts:
            if far and name not in ('Frame','Suit'):
                continue
            sections[name+('Far' if far else '')].add(o,graph,pivot,bone,pigment)
    accessories(sections)
    with DEST.open('wb') as f:
        f.write(struct.pack('<4sII',b'WPT1',len(BONES),len(sections)))
        for name, point in zip(BONES,PIVOTS):
            f.write(struct.pack('<16s3f',name.encode('ascii'),*axes((point-ORIGIN)*SCALE)))
        for name,section in sorted(sections.items()):
            section.write(f,name)


export()
