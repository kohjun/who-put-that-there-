"""WPTT 태엽 로봇. Blender 4.3에서 실행한다.

blender -b --factory-startup --python-exit-code 1 -P Tools/Art/BlenderWindup.py -- --create /tmp/WindupHero.blend
blender -b --disable-autoexec Tools/Art/Direction/WindupHero.blend --python-exit-code 1 -P Tools/Art/BlenderWindup.py -- --export /tmp/WindupHero.bytes

원본을 새로 만드는 작업과 미술가가 수정한 원본에서 게임 데이터를 뽑는 작업을 분리했다.
내보내기는 저장된 Armature와 가중치를 읽으며 모델링 함수를 호출하지 않는다.
"""
import argparse
import io
import math
from pathlib import Path
from tempfile import TemporaryDirectory
import struct
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

PROJECT = Path(__file__).resolve().parents[2] / 'Assets/_Project'
SOURCE = PROJECT / 'Models/Windup.bytes'
PARENT = (-1, 0, 0, 0, 0, 0, 0, 3, 4, 7, 8, 5, 6, 11, 12)
PARTS = ('Frame', 'Suit', 'FrameFar', 'SuitFar', 'Visor')
COLORS = ('17274D', 'FFB70A', 'FFEFCC', 'FFB13E', '0D1D36', 'BFFFF3',
          'FF5369', '667B97', '57FFEB', 'FF4D1A', '091935', '00CFBD')
LABELS = ('Cloth', 'Honey', 'Milk', 'Brass', 'Gasket', 'Display', 'Blush',
          'Steel', 'Beacon', 'Suit', 'Glass', 'Mint')
INK, GOLD, MILK, BRASS, RUBBER, LED, _, _, MINT, SUIT, GLASS, _ = range(12)
UP, FACE, SIDE = (0, 1, 0), (0, 0, 1), (1, 0, 0)


def blender(p):
    return Vector((p[0], -p[2], p[1]))


def game(p):
    return Vector((p[0], p[2], -p[1]))


def read_skeleton():
    with SOURCE.open('rb') as f:
        if struct.unpack('<4sII', f.read(12)) != (b'WPT1', 15, 15):
            raise ValueError('기준 모델을 확인하세요')
        layout = [struct.unpack('<16s3f', f.read(28)) for _ in PARENT]
    return [n.rstrip(b'\0').decode() for n, *_ in layout], [Vector(p) for _, *p in layout]


JOINTS, PIVOTS = read_skeleton()


def armature():
    rig = bpy.data.objects.new('Windup', bpy.data.armatures.new('Windup'))
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    rig.data.display_type = 'STICK'
    bpy.ops.object.mode_set(mode='EDIT')
    bones = []
    for i, name in enumerate(JOINTS):
        bone = rig.data.edit_bones.new(name)
        bone.head = blender(PIVOTS[i])
        if i:
            bone.parent = bones[PARENT[i]]
        if i >= 3 and i in PARENT:
            bone.tail = blender(PIVOTS[PARENT.index(i)])
        else:
            end = (0, .23, 0) if i < 2 else (0, 0, -.13) if i == 2 else (0, -.17, .034)
            bone.tail = blender(PIVOTS[i] + Vector(end))
        bone.use_connect = i >= 7
        bones.append(bone)
    bpy.ops.object.mode_set(mode='OBJECT')
    return rig


def palette():
    for i, (name, color) in enumerate(zip(LABELS, COLORS)):
        paint = bpy.data.materials.new(name)
        rgb = tuple((c / 255) ** 2.2 for c in bytes.fromhex(color)) + (1,)
        paint.diffuse_color = rgb
        paint.use_nodes = True
        shader = paint.node_tree.nodes.get('Principled BSDF')
        shader.inputs['Base Color'].default_value = rgb
        shader.inputs['Metallic'].default_value = {BRASS: .69, GLASS: .22}.get(i, .01)
        shader.inputs['Roughness'].default_value = {GLASS: .21, RUBBER: .66, BRASS: .29}.get(i, .34)
        if i in (MINT, LED):
            shader.inputs['Emission Color'].default_value = rgb
            shader.inputs['Emission Strength'].default_value = .8


def curve(value, exponent):
    return math.copysign(abs(value) ** exponent, value)


class Mould:
    """회전 단면 사이를 쿼드로 잇고, 피부를 따라 각 단면에 관절 가중치를 칠한다."""
    def __init__(self, rig, group):
        self.rig = rig
        self.collection = bpy.data.collections.new(group)
        bpy.context.scene.collection.children.link(self.collection)
        self.far = group.endswith('Far')
        self.collection.hide_render = self.far

    def section(self, name, slot, bone, origin, axis, count, rings, power=1, closed=False):
        # 단면 (축 높이, 가로 반경, 세로 반경, 세로 오프셋, 다음 관절의 무게, 좌우 오프셋)
        n = count[1 if self.far else 0]
        if self.far and slot != SUIT and not closed and isinstance(bone, int) and len(rings) >= 7:
            rings = [*rings[:2], *rings[3:-2:2], *rings[-2:]]
        w = Vector(axis).normalized()
        u = Vector(UP if abs(w.x) > .99 else SIDE)
        v = w.cross(u).normalized()
        u = v.cross(w)
        points, faces, weights = [], [], []
        for row, section in enumerate(rings):
            h, ru, rv, shift, mix, drift = (*section, 0, 0, 0, 0)[:6]
            center = Vector(origin) + w * h + v * shift + u * drift
            for i in range(n):
                a = math.tau * i / n
                p = center + u * (ru * curve(math.cos(a), power)) + v * ((rv or ru) * curve(math.sin(a), power))
                points.append(blender(p))
                if row or closed:
                    j, k = row * n + i, row * n + (i + 1) % n
                    faces.append(((j - n) % (n * len(rings)), (k - n) % (n * len(rings)), k, j))
            weights.append(mix)
        if not closed:
            faces.extend((tuple(reversed(range(n))), tuple(range(len(points) - n, len(points)))))

        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(points, [], faces)
        bm = bmesh.new()
        bm.from_mesh(mesh)
        if not all(e.is_manifold for e in bm.edges):
            raise ValueError(name + ' 표면 틈')
        bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
        bm.to_mesh(mesh)
        bm.free()
        mesh.materials.append(bpy.data.materials[LABELS[slot]])
        for polygon in mesh.polygons:
            polygon.use_smooth = True
        item = bpy.data.objects.new(name, mesh)
        self.collection.objects.link(item)
        item.parent = self.rig
        item.modifiers.new('Deform', 'ARMATURE').object = self.rig
        if isinstance(bone, int):
            item.vertex_groups.new(name=JOINTS[bone]).add(list(range(len(points))), 1, 'REPLACE')
        else:
            groups = [item.vertex_groups.new(name=JOINTS[j]) for j in bone]
            for row, mix in enumerate(weights):
                indices = list(range(n * row, n * (row + 1)))
                if mix < 1:
                    groups[0].add(indices, 1 - mix, 'REPLACE')
                if mix > 0:
                    groups[1].add(indices, mix, 'REPLACE')
        if self.far:
            item.hide_set(True)

    def cap(self, name, color, bone, origin, direction, radius, depth, count=(16, 8)):
        d = min(radius * .25, depth * .66)
        profile = [(-depth, radius - d), (-depth + d, radius),
                   (depth - d, radius), (depth, radius - d)]
        if not self.far:
            profile.insert(1, (-depth + d * .29, radius - d * .29))
            profile.insert(-1, (depth - d * .29, radius - d * .29))
        self.section(name, color, bone, origin, direction, count, profile)

    def suit(self):
        # 머리의 후두부는 둥글게 부풀리고 전면은 렌즈 밑으로 수렴시킨다.
        rows = []
        n = 10 if self.far else 22
        for j in range(n):
            a = math.pi * ((j + .5) / n - .5)
            r = math.cos(a) ** .79
            rows.append((.439 * curve(math.sin(a), .79), .569 * r, .433 * r, .032 * r))
        self.section('Helmet', SUIT, 1, (0, .34762, -.04154), UP, (40, 20), rows, .76)
        self.section('Jacket', SUIT, 0, (0, 0, 0), UP, (28, 14), [
            (-.533, .13, .127), (-.517, .232, .189), (-.476, .309, .233),
            (-.407, .347, .262), (-.354, .355, .272, -.01), (-.26, .348, .28, -.015),
            (-.19, .324, .272, -.018), (-.125, .289, .247, -.017),
            (-.073, .223, .207), (-.057, .156, .168)], .82)

    def frame(self):
        self.cap('Collar', RUBBER, 0, (0, -.047, 0), UP, .218, .07, (24, 12))
        self.cap('Socket', RUBBER, 0, (0, -.274, -.252), FACE, .141, .039)
        self.cap('Ratchet', BRASS, 0, (0, -.274, -.301), FACE, .105, .024)
        self.cap('Axle', GOLD, 0, (0, -.274, -.415), FACE, .071, .124)
        hub = (0, PIVOTS[2].y, -.535)
        self.cap('Hub', BRASS, 2, hub, FACE, .102, .062)
        self.cap('Pivot', INK, 2, (0, hub[1], -.604), FACE, .071, .018)
        if not self.far:
            self.cap('Pin', GOLD, 2, (0, hub[1], -.623), FACE, .033, .009, (12, 8))
        for i, sign in enumerate((-1, 1)):
            side = 'L' if i == 0 else 'R'
            # 타원 단면 고리의 앞뒤 면을 편평하게 눌러 회전시 넓은 하이라이트를 만든다.
            hoop = [(-.053, .134), (-.048, .116), (-.031, .109), (.031, .109),
                    (.048, .116), (.053, .134), (.053, .165), (.042, .185),
                    (.019, .193), (-.019, .193), (-.042, .185), (-.053, .165)]
            self.section('Key.' + side, GOLD, 2, (.184 * sign, hub[1], hub[2]), FACE, (28, 16),
                         hoop[::2] if self.far else hoop, closed=True)
            def ear(x):
                return x * sign, .3, .011
            self.cap('Seal.' + side, INK, 1, ear(.55), SIDE, .151, .049, (24, 12))
            self.cap('Ear.' + side, MILK, 1, ear(.59), SIDE, .132, .042, (24, 12))
            if not self.far:
                self.cap('Wheel.' + side, BRASS, 1, ear(.632), SIDE, .072, .011)
                self.cap('Button.' + side, GOLD, 1, ear(.642), SIDE, .046, .008)
            self.limb(i, side, sign)

    def limb(self, i, side, sign):
        # 같은 단면에서 안쪽과 바깥쪽의 가중치를 일치시켜 팔꿈치·무릎이 접힐 때 꼬임을 막는다.
        sleeve = [(-.121, .064, 1), (-.100, .098, 1), (-.061, .104, .8),
                  (-.025, .099, .62), (.012, .098, .44), (.062, .104, .19),
                  (.100, .115, 0), (.149, .118, 0), (.196, .095, 0), (.222, .042, 0)]
        leg = [(-.107, .061, 1), (-.088, .083, 1), (-.045, .079, .76), (0, .076, .5),
               (.045, .079, .24), (.088, .088, 0), (.127, .054, 0)]
        self.section('Sleeve.' + side, INK, (3+i, 7+i), PIVOTS[7+i], UP, (16, 8),
                     [(h, r, 0, 0, w, sign * (.047 - .19 * h)) for h, r, w in sleeve])
        self.section('Leg.' + side, INK, (5+i, 11+i), PIVOTS[11+i], UP, (12, 8),
                     [(h, r, 0, 0, w) for h, r, w in leg])
        hand = 9+i
        p = PIVOTS[hand] + Vector((sign * .071, 0, 0))
        self.cap('Cuff.' + side, RUBBER, hand, p + Vector((0, .008, 0)), UP, .133, .044)
        if not self.far:
            self.cap('Cuff trim.' + side, BRASS, hand, p + Vector((0, .024, 0)), UP, .136, .014)
        self.section('Glove.' + side, MILK, hand, p, UP, (20, 10), [
            (-.261, .04, .048, -.041), (-.251, .083, .093, -.039),
            (-.227, .118, .126, -.029), (-.183, .143, .146, -.017),
            (-.124, .154, .153, -.011), (-.074, .151, .146),
            (-.036, .139, .132), (-.018, .124, .121), (-.004, .093, .091)], .81)
        self.section('Thumb.' + side, MILK, hand, p + Vector((-.063 * sign, -.091, .127)),
                     (-.36 * sign, .69, .62), (14, 8), [
                         (-.096, .05), (-.059, .075), (-.021, .079), (.012, .076),
                         (.047, .063), (.069, .045), (.079, .02)])
        foot = 13+i
        p = PIVOTS[foot]
        self.section('Boot.' + side, MILK, foot, p, UP, (20, 10), [
            (-.219, .12, .187, -.077), (-.194, .136, .209, -.078),
            (-.162, .139, .218, -.078), (-.135, .138, .215, -.076),
            (-.113, .136, .201, -.066), (-.094, .132, .175, -.043),
            (-.068, .124, .139, -.022), (-.023, .114, .115, -.007),
            (.004, .107, .103), (.018, .068, .08)], .76)
        self.section('Sole.' + side, INK, foot, p, UP, (20, 10), [
            (-.261, .108, .173, -.064), (-.256, .126, .191, -.07),
            (-.24, .137, .207, -.073), (-.211, .14, .214, -.075),
            (-.196, .131, .207, -.075)], .76)
        if not self.far:
            self.section('Welt.' + side, GOLD, foot, p, UP, (20, 10), [
                (-.223, .132, .207, -.075), (-.217, .14, .215, -.075),
                (-.209, .141, .218, -.075), (-.196, .14, .217, -.075),
                (-.191, .131, .205, -.076)], .76)

    def face(self):
        # Unity의 표정 캐리어는 z=.44814에서 움직인다. 앞유리 정점은 모두 그 뒤에 둔다.
        center = (0, .3034, 0)
        self.section('Grommet', RUBBER, 1, center, FACE, (32, 32), [
            (.175, .439, .272), (.218, .491, .307), (.255, .493, .309), (.298, .473, .291)], .65)
        self.section('Rim', MILK, 1, center, FACE, (32, 32), [
            (.26, .48, .298), (.273, .493, .309), (.305, .49, .306),
            (.339, .475, .295), (.364, .447, .278), (.373, .418, .256)], .65)
        self.section('Glass', GLASS, 1, center, FACE, (32, 32), [
            (.277, .45, .281), (.313, .467, .293), (.341, .464, .289),
            (.374, .449, .28), (.401, .425, .267), (.42, .393, .243),
            (.431, .348, .211), (.438, .299, .167), (.442, .221, .116),
            (.443, .125, .057)], .65)

    def preview(self):
        # 런타임에서 표정·안테나는 별도 애니메이션을 받는다. 작업용 가이드는 중복 수출하지 않는다.
        for x in (-.162, .162):
            self.section('Eyes', MINT, 1, (x, .26, .45), FACE, (24, 24),
                         [(-.013, .048, .095), (.005, .053, .103), (.012, .045, .09)], .84)
        self.cap('Base', INK, 1, (.285, .71, -.147), UP, .08, .042)
        self.cap('Stem', RUBBER, 1, (.285, .845, -.147), UP, .023, .14)
        self.cap('Ring', GOLD, 1, (.285, .93, -.147), UP, .065, .032)
        self.section('Lamp', MINT, 1, (.285, 1.014, -.147), UP, (20, 20),
                     [(.0875 * math.sin(j*.28), .0875 * math.cos(j*.28)) for j in range(-5, 6)])



def studio(rig):
    # 본을 직접 움직여 보는 간단한 리깅 확인용 동작. 정점 수출은 항상 Rest Position이다.
    from mathutils import Matrix
    scene = bpy.context.scene
    scene.frame_start = 1
    scene.frame_end = 61
    scene.render.fps = 30

    def pose(name, frame, x=0, y=0, z=0):
        bone = rig.pose.bones[name]
        local = bone.bone.matrix_local.to_3x3()
        rotation = Matrix.Rotation(math.radians(z), 3, 'Z') @ Matrix.Rotation(math.radians(y), 3, 'Y')
        rotation = rotation @ Matrix.Rotation(math.radians(x), 3, 'X')
        bone.rotation_mode = 'XYZ'
        bone.rotation_euler = (local.inverted() @ rotation @ local).to_euler()
        bone.keyframe_insert(data_path='rotation_euler', frame=frame)

    for frame, wave, lean in ((1, 0, 0), (16, 1, -1), (24, 1, 1), (32, 1, -1), (40, 1, 1), (48, 1, -1), (61, 0, 0)):
        pose('Head', frame, x=-5 * wave, y=8 * wave, z=-4 * lean)
        pose('LeftArm', frame, x=12 * wave, y=24 + 8 * wave)
        pose('RightArm', frame, x=-8 * wave, y=-24 - 80 * wave, z=-11 * wave)
        pose('RightElbow', frame, x=-(12 * wave + 5 * lean))
        pose('RightHand', frame, y=21 * lean)
        pose('Key', frame, y=12 * wave + 13 * lean)
        pose('LeftKnee', frame, x=11 * wave)
    rig.animation_data.action.name = 'Fit check'
    scene.frame_set(1)

    collection = bpy.data.collections.new('Studio')
    scene.collection.children.link(collection)
    scene.world = bpy.data.worlds.new('Daylight')
    scene.world.color = (.55, .72, .9)
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 32
    scene.cycles.use_denoising = False
    scene.view_settings.look = 'AgX - Medium High Contrast'
    scene.render.resolution_x = scene.render.resolution_y = 1024

    def aim(data, pos, h):
        item = bpy.data.objects.new(data.name, data)
        collection.objects.link(item)
        item.location = pos
        item.rotation_euler = (Vector((0, 0, h)) - item.location).to_track_quat('-Z', 'Y').to_euler()
        item.hide_set(True)
        return item

    scene.camera = aim(bpy.data.cameras.new('Portrait'), (2.75, -4.25, 1.1), .125)
    scene.camera.data.lens = 75
    for name, pos, c, power, size in (
        ('Softbox', (-2, -2, 3), (1, .92, .81), 150, 1.5),
        ('Fill', (2, -2, 2), (.85, .92, 1), 90, 2),
        ('Edge', (1, 2, 3), (1, .89, .69), 250, 1.5),
    ):
        light = bpy.data.lights.new(name, 'AREA')
        light.energy, light.shape, light.color, light.size = power, 'DISK', c, size
        aim(light, pos, 0)


def create(path):
    if path.exists() or path.suffix != '.blend':
        raise ValueError('새 .blend 경로를 지정하세요')
    bpy.ops.wm.read_factory_settings(use_empty=True)
    palette()
    rig = armature()
    for part in PARTS:
        mould = Mould(rig, part)
        if part.startswith('Frame'):
            mould.frame()
        elif part.startswith('Suit'):
            mould.suit()
        else:
            mould.face()
    Mould(rig, 'Preview only').preview()
    studio(rig)
    bpy.context.scene.unit_settings.system = 'METRIC'
    for area in bpy.context.screen.areas:
        if area.type == 'VIEW_3D':
            space = area.spaces.active
            space.region_3d.view_distance = 3.65
            space.region_3d.view_rotation = Vector((-.31, 1, -.16)).to_track_quat('-Z', 'Y')
            space.shading.color_type = 'MATERIAL'
            space.shading.show_cavity = True
            space.overlay.show_floor = False
    bpy.ops.wm.save_as_mainfile(filepath=str(path), compress=True)


def geometry(rig, part, data):
    vertices, faces = [], []
    for obj in sorted(bpy.data.collections[part].objects, key=lambda x: x.name):
        if obj.type != 'MESH' or len(obj.modifiers) != 1 or obj.modifiers[0].type != 'ARMATURE' or obj.modifiers[0].object != rig:
            raise ValueError(obj.name + ' 리그 연결 및 미적용 모디파이어를 확인하세요')
        mesh = obj.data
        if obj.data.shape_keys is not None:
            raise ValueError(obj.name + ' 세부 형태를 기본 메시에 적용하세요')
        if len(obj.material_slots) != 1 or not obj.material_slots[0].material:
            raise ValueError(obj.name + ' 부품마다 단일 팔레트 색을 지정하세요')
        color = LABELS.index(obj.material_slots[0].material.name)
        if (color == SUIT) != part.startswith('Suit'):
            raise ValueError(obj.name + ' 플레이어 색 슬롯 불일치')
        transform = rig.matrix_world.inverted() @ obj.matrix_world
        if transform.determinant() <= 0:
            raise ValueError(obj.name + ' 음수 배율을 적용하고 법선을 확인하세요')
        normal_matrix = transform.to_3x3().inverted().transposed()
        offset = len(vertices)
        mesh.calc_loop_triangles()
        for vertex in mesh.vertices:
            p = game(transform @ vertex.co)
            normal = game(normal_matrix @ vertex.normal).normalized()
            if not all(abs(x) < 1.5 for x in p) or not .9999 < normal.length < 1.0001:
                raise ValueError(obj.name + ' 법선 또는 좌표 범위 오류')
            groups = sorted([(g.weight, JOINTS.index(obj.vertex_groups[g.group].name))
                             for g in vertex.groups if g.weight > 0], reverse=True)
            if len(groups) not in (1, 2) or abs(sum(w for w, _ in groups) - 1) > .00001:
                raise ValueError(obj.name + ' 본 가중치 합과 개수를 확인하세요')
            primary = groups[0][1]
            weight, secondary = groups[1] if len(groups) == 2 else (0, 0)
            if (part.startswith('Suit') and primary not in (0, 1)) or (part == 'Visor' and primary != 1):
                raise ValueError(obj.name + ' 머리 또는 몸통 바인딩을 확인하세요')
            if len(groups) == 2 and tuple(sorted((primary, secondary))) not in ((3, 7), (4, 8), (5, 11), (6, 12)):
                raise ValueError(obj.name + ' 팔꿈치·무릎만 두 본으로 연결하세요')
            vertices.append((p, normal, color, primary, secondary, round(weight * 256)))
        for triangle in mesh.loop_triangles:
            indices = tuple(offset + i for i in triangle.vertices)
            (a, na, *_), (b, nb, *_), (c, nc, *_) = (vertices[i] for i in indices)
            if (b - a).cross(c - a).dot(na + nb + nc) <= 0:
                raise ValueError(f'{obj.name} 뒤집힌 면 {triangle.index}')
            faces.append(indices)
    if not 0 < len(vertices) <= 16000 or not 0 < len(faces) <= 32000:
        raise ValueError(part + ' 메시 예산 초과')
    data[part] = vertices, faces


def bake(parts):
    # 팔과 몸이 스쳐 생긴 그림자가 손을 들 때 따라오지 않도록 움직임이 같은 부품끼리만 굽는다.
    from mathutils.bvhtree import BVHTree
    regions = (0, 1, 2, 3, 4, 5, 6, 3, 4, 3, 4, 5, 6, 5, 6)
    points, polygons = [], [[] for _ in range(7)]
    for vertices, faces in parts:
        offset = len(points)
        points.extend(row[0] for row in vertices)
        for face in faces:
            region = regions[vertices[face[0]][3]]
            polygons[region].append(tuple(offset + i for i in face))
    trees = [BVHTree.FromPolygons(points, faces, all_triangles=True) for faces in polygons]
    samples = 72
    directions = []
    for i in range(samples):
        z = 2 * (i + .5) / samples - 1
        r = math.sqrt(1 - z * z)
        a = i * math.pi * (3 - math.sqrt(5))
        directions.append(Vector((r * math.cos(a), r * math.sin(a), z)))
    for vertices, _ in parts:
        for i, row in enumerate(vertices):
            p, normal, _, primary, *_ = row
            origin = p + normal * .00035
            shadow, total = 0., 0.
            for direction in directions:
                cos = normal.dot(direction)
                if cos <= 0:
                    continue
                total += cos
                distance = trees[regions[primary]].ray_cast(origin, direction, .1)[3]
                if distance is not None:
                    shadow += cos * (1 - distance * 10)
            vertices[i] = (*row, round(255 * shadow / total))


def export(path):
    if path.suffix != '.bytes' or path == SOURCE or path.exists():
        raise ValueError('새 .bytes 경로를 지정하세요')
    rig = bpy.data.objects['Windup']
    data = {}
    buffer = io.BytesIO()
    buffer.write(struct.pack('<4sII', b'WPT2', len(JOINTS), len(PARTS)))
    if len(rig.data.bones) != len(JOINTS):
        raise ValueError('본 개수 불일치')
    for i, name in enumerate(JOINTS):
        bone = rig.data.bones[name]
        if ((game(bone.head_local) - PIVOTS[i]).length > .000001 or
                (bone.parent.name if bone.parent else '') != (JOINTS[PARENT[i]] if i else '')):
            raise ValueError(name + ' 기준 관절 또는 부모 불일치')
        buffer.write(struct.pack('<16s3f', name.encode(), *PIVOTS[i]))
    for part in PARTS:
        geometry(rig, part, data)
    bake([data['Frame'], data['Suit'], data['Visor']])
    bake([data['FrameFar'], data['SuitFar'], (data['Visor'][0].copy(), data['Visor'][1])])
    for name in PARTS:
        vertices, faces = data[name]
        print(name, len(vertices), 'vertices', len(faces), 'triangles')
        buffer.write(struct.pack('<16sII', name.encode(), len(vertices), len(faces) * 3))
        for p, n, *meta in vertices:
            if name == 'Visor':
                p = p - PIVOTS[1]
            buffer.write(struct.pack('<6f5B', *p, *n, *meta))
        for face in faces:
            buffer.write(struct.pack('<3H', *face))
    with path.open('xb') as output:
        output.write(buffer.getvalue())


def verify(path):
    # 원본을 저장하지 않는 배치 검수다. 현재 .blend를 다시 내보내고 실제 체크인한 WPT2와 대조한다.
    if not bpy.app.background:
        raise RuntimeError('블렌더를 -b 옵션으로 실행하세요.')
    with TemporaryDirectory() as directory:
        fresh = Path(directory) / path.name
        export(fresh)
        if fresh.read_bytes() != path.read_bytes():
            raise ValueError('현재 블렌더 원본과 배포용 메시가 일치하지 않습니다.')

    models = {}
    with path.open('rb') as f:
        f.seek(12 + 28 * len(JOINTS))
        for part in PARTS:
            _, count, length = struct.unpack('<16sII', f.read(24))
            models[part] = [struct.unpack('<6f5B', f.read(29)) for _ in range(count)]
            f.seek(2 * length, 1)
            for obj in bpy.data.collections[part].objects:
                obj.hide_set(False)
    armature = bpy.data.objects['Windup']

    def check(label):
        bpy.context.view_layer.update()
        graph = bpy.context.evaluated_depsgraph_get()
        pose = armature.evaluated_get(graph).pose
        transforms = [pose.bones[n].matrix @ armature.data.bones[n].matrix_local.inverted() for n in JOINTS]
        maximum = 0
        for part, data in models.items():
            index = 0
            for obj in sorted(bpy.data.collections[part].objects, key=lambda item: item.name):
                mesh = obj.evaluated_get(graph)
                for vertex in mesh.data.vertices:
                    row = data[index]
                    p = Vector(row[:3])
                    if part == 'Visor':
                        p += PIVOTS[1]
                    p = blender(p)
                    a, b, weight = row[7], row[8], row[9] / 256
                    expected = (transforms[a] @ p) * (1 - weight) + (transforms[b] @ p) * weight
                    maximum = max(maximum, (mesh.matrix_world @ vertex.co - expected).length)
                    index += 1
            if index != len(data):
                raise ValueError(f'{part} 정점 수가 다릅니다.')
        print(f'{label} 정점 {sum(map(len, models.values()))}개 최대 차이 {maximum * 1000:.6f} mm')
        if maximum >= .0005:
            raise ValueError(f'{label} 스키닝 오차가 0.5 mm 이상입니다.')

    for frame in (1, 10, 16, 24, 31, 35, 48, 55, 61):
        bpy.context.scene.frame_set(frame)
        check(f'손인사 {frame}프레임')
    # 별도 배치 프로세스에서만 애니메이션 연결을 풀고 양팔과 무릎을 동시에 접는다.
    armature.animation_data_clear()
    for angle in (0, 20, 41, 58, 71, 79, 82):
        for bone in armature.pose.bones:
            i = JOINTS.index(bone.name)
            sign = -1 if i in (7, 8) else 1 if i in (11, 12) else 0
            basis = bone.bone.matrix_local.to_3x3()
            bend = Matrix.Rotation(math.radians(angle * sign), 3, 'X')
            bone.rotation_euler = (basis.inverted() @ bend @ basis).to_euler()
        check(f'굽힘 {angle}도')


if __name__ == '__main__':
    args = argparse.ArgumentParser()
    mode = args.add_mutually_exclusive_group(required=True)
    mode.add_argument('--create', type=Path)
    mode.add_argument('--export', type=Path)
    mode.add_argument('--verify', type=Path)
    options = args.parse_args(sys.argv[sys.argv.index('--') + 1:])
    if options.create:
        create(options.create.resolve())
    elif options.verify:
        verify(options.verify.resolve())
    else:
        export(options.export.resolve())
