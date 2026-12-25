"""Converte avatares e animacoes da Microsoft Rocketbox (MIT) para o formato binario do jogo.
Uso: python personagens.py <pasta_rocketbox> <Assets/Resources/Personagens>   (requer: pip install bpy pillow numpy)
Eixos: Blender (x,y,z) -> Unity (-x,z,-y); o avatar passa a olhar para +Z."""
import bpy, sys, struct, os, numpy as np
from mathutils import Matrix
from PIL import Image
RB, OUT = sys.argv[1], sys.argv[2]
ELENCO = ['Male_Adult_04','Male_Adult_06','Male_Adult_07','Male_Adult_12','Female_Adult_01','Female_Adult_08']
AN = 'Assets/Animations/all_animations_max_motextr_'
CLIPES = {'parado':'static/%s_idle_neutral_01','procura':'static/%s_idle_look_around_01','agachado':'static/%s_crouch_idle',
          'andar':'xy/%s_walk_neutral_01','correr':'xy/%s_run_neutral_01','vitoria':'static/%s_cheer_01','triste':'static/%s_gestic_listen_sad_01'}
S = Matrix(((-1,0,0,0),(0,0,1,0),(0,-1,0,0),(0,0,0,1))); SI = S.inverted()
conv = lambda m: S @ m @ SI

def limpa(): bpy.ops.wm.read_factory_settings(use_empty=True)
def rigido(m):                       # remove a escala 0.01 do FBX
    l, r, _ = m.decompose(); return Matrix.Translation(l) @ r.to_matrix().to_4x4()
def txt(f, s): b = s.encode(); f.write(struct.pack('<i', len(b)) + b)
def arr(f, a, t): f.write(np.asarray(a, dtype=t).tobytes())
def trs(m): l, r, _ = m.decompose(); return [l.x, l.y, l.z, r.x, r.y, r.z, r.w]

def ossos(ar): 
    out = []
    def rec(b, p):
        i = len(out); out.append((b.name, p)); [rec(c, i) for c in b.children]
    [rec(b, -1) for b in ar.data.bones if b.parent is None]
    return out

def avatar(nome):
    limpa(); base = f'{RB}/Assets/Avatars/Adults/{nome}'
    bpy.ops.import_scene.fbx(filepath=f'{base}/Export/{nome}.fbx')
    ar = bpy.data.objects['Bip01']; ob = [o for o in bpy.data.objects if o.type == 'MESH'][0]
    hier = ossos(ar); idx = {n: i for i, (n, _) in enumerate(hier)}
    rest = [rigido(conv(ar.matrix_world @ ar.data.bones[n].matrix_local)) for n, _ in hier]
    me = ob.data; me.calc_loop_triangles(); mw = S @ ob.matrix_world; nm = mw.to_3x3().inverted().transposed()
    uv = me.uv_layers[0].data; cn = me.corner_normals
    vmap, vs, subs = {}, [], [[] for _ in me.materials]
    gname = {g.index: g.name for g in ob.vertex_groups}
    for t in me.loop_triangles:
        tri = []
        for li in t.loops:
            vi = me.loops[li].vertex_index; u = uv[li].uv; n = (nm @ cn[li].vector).normalized()
            k = (vi, round(u.x, 5), round(u.y, 5), round(n.x, 2), round(n.y, 2), round(n.z, 2))
            if k not in vmap:
                vmap[k] = len(vs); v = me.vertices[vi]
                w = sorted(((g.weight, idx[gname[g.group]]) for g in v.groups if gname[g.group] in idx), reverse=True)[:4]
                tot = sum(x[0] for x in w) or 1; w = [(a / tot, b) for a, b in w] + [(0, 0)] * (4 - len(w))
                vs.append((*(mw @ v.co), *n, u.x, u.y, w))
            tri.append(vmap[k])
        subs[t.material_index] += [tri[0], tri[2], tri[1]]   # inverte a face por causa da reflexao
    with open(f'{OUT}/{nome}.bytes', 'wb') as f:
        f.write(struct.pack('<i', len(hier)))
        for (n, p), r in zip(hier, rest):
            txt(f, n); f.write(struct.pack('<i', p)); arr(f, trs(rest[p].inverted() @ r if p >= 0 else r), '<f4')
        f.write(struct.pack('<i', len(vs)))
        arr(f, [v[:8] for v in vs], '<f4'); arr(f, [[a for a, _ in v[8]] for v in vs], '<f4'); arr(f, [[b for _, b in v[8]] for v in vs], '<i4')
        f.write(struct.pack('<i', len(subs)))
        for m, s in zip(me.materials, subs): txt(f, m.name.split('_', 1)[1]); f.write(struct.pack('<i', len(s))); arr(f, s, '<i4')
    pre = me.materials[0].name.split('_')[0]
    for parte in ('body', 'head', 'opacity'):
        for tipo, suf in (('color', ''), ('normal', '_n')):
            p = f'{base}/Textures/{pre}_{parte}_{tipo}.tga'
            if not os.path.exists(p): continue
            im = Image.open(p)
            im = im.resize((1024, 1024), Image.LANCZOS)
            if parte == 'opacity': im.convert('RGBA').save(f'{OUT}/{nome}_{parte}{suf}.png')
            else: im.convert('RGB').save(f'{OUT}/{nome}_{parte}{suf}.jpg', quality=90)
    print(nome, 'vertices', len(vs), 'ossos', len(hier))
    return [n for n, _ in hier]

def clipes(g, nomes):
    with open(f'{OUT}/anim_{g}.bytes', 'wb') as f:
        f.write(struct.pack('<i', len(nomes))); [txt(f, n) for n in nomes]
        f.write(struct.pack('<i', len(CLIPES)))
        for c, p in CLIPES.items():
            limpa(); bpy.ops.import_scene.fbx(filepath=f'{RB}/{AN}{p % g}.max.fbx')
            ar = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
            a, b = map(int, ar.animation_data.action.frame_range); mov = c in ('andar', 'correr')
            passo = 1 if mov else 2; b = min(b, a + 240); fr = list(range(a, b + 1, passo)); q, pos = [], []
            for t in fr:
                bpy.context.scene.frame_set(t); w = {n: rigido(conv(ar.matrix_world @ ar.pose.bones[n].matrix)) for n in nomes}
                for n in nomes:
                    pb = ar.pose.bones[n].parent
                    while pb and pb.name not in w: pb = pb.parent
                    r = (w[pb.name].inverted() @ w[n] if pb else w[n]).to_quaternion(); q.append((r.x, r.y, r.z, r.w))
                pos.append(list(w[nomes[0]].translation))
            dist = pos[-1][2] - pos[0][2]
            for p_ in pos: p_[0] = 0; p_[2] = 0            # animacao no lugar: quem move e a simulacao
            dur = (b - a) / 30.0
            txt(f, c); f.write(struct.pack('<ifff', len(fr), dur, dist / dur if mov else 0, 0)); arr(f, pos, '<f4'); arr(f, np.round(np.array(q) * 32767), '<i2')
            print(g, c, len(fr), 'quadros', round(dur, 2), 's vel', round(dist / dur, 2))

os.makedirs(OUT, exist_ok=True); n = None
for e in ELENCO:
    k = avatar(e); assert n is None or k == n, 'esqueletos diferentes'; n = k
clipes('m', n); clipes('f', n)
