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


def part(o):
    par = o.parent.name
    if par == "Beacon":
        return None  # 상태에 따라 색과 크기가 변하는 안테나는 런타임에서 조립
    material = o.data.materials[0].name
    p = o.location
    group, pivot, index = "Frame", ORIGIN, 0
    if par == "Key":
        index = 2
    elif par == "Head":
        index = 1
        if material == "Tinted glass":
            group, pivot = "Visor", PIVOTS[1]
        if material == "Honey ABS" and p.y > .6:
            group, pivot = "Mark", PIVOTS[1]
        if material == "Signal" and abs(p.x) > .1:
            group, pivot = "Eyes", PIVOTS[1] + Vector((0, -.679, -.055))
    elif par.startswith("Arm"):
        index = (3 if p.z > -.19 else 7 if p.z > -.36 else 9) + int(par == "Arm")
    elif par.startswith("Boot"):
        index = (5 if p.z > -.126 else 11 if p.z > -.276 else 13) + int(par == "Boot")
        # 종아리는 무릎의 밴드, 상단 연결축은 허벅지에 붙인다.
        if abs(p.z + .164) < .001:
            index = 5 + int(par == "Boot")
    if material == "Tangerine":
        group = "Suit"
    return group, pivot, index, PALETTE.index(material)


def optimize(o, far):
    # 원본의 모서리 프로필과 색은 보존하고 작은 부품의 세그먼트를 줄인다.
    for mod in o.modifiers:
        if mod.type == 'BEVEL':
            mod.segments = (2 if mod.width > .2 else 1) if far else (4 if mod.width > .2 else 2)
    size = len(o.data.vertices)
    if size <= 8:
        return
    if size == 842 and o.name in ("Tangerine", "Honey ABS.002"):
        ratio = .19 if far else .42
    elif size == 842:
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
    # 가슴의 상태 표시창 위에 끼우는 교체용 배지. 기본형에서는 원본 LED가 보인다.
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
    objects = sorted((o for o in SOURCE.children_recursive if o.type=='MESH' and part(o)),key=lambda o:o.name)
    for far in [False,True]:
        for o in objects:
            optimize(o,far)
        graph = bpy.context.evaluated_depsgraph_get()
        for o in objects:
            name,pivot,bone,pigment = part(o)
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
