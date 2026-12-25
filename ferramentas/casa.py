"""Monta a casa, calcula a iluminacao global (Cycles) e exporta tudo para Assets/Resources/Casa.
Uso: python casa.py <cache> <Assets/Resources/Casa> [amostras]     (rode baixar.py antes; requer bpy, numpy, pillow)
Eixos: Blender (x,y,z) -> Unity (x,z,y)."""
import bpy, bmesh, sys, os, math, struct, glob, time, numpy as np
from mathutils import Vector, Matrix
from PIL import Image
CACHE, OUT, SPP = sys.argv[1], sys.argv[2], int(sys.argv[3]) if len(sys.argv) > 3 else 128
W, D, ALT, ESP = 20.0, 14.0, 2.8, 0.16; TAM_LUZ = 2048; t0 = time.time(); os.makedirs(OUT, exist_ok=True)
def log(*a): print(f'[{time.time()-t0:5.0f}s]', *a, flush=True)

# ------------------------------------------------------------ planta
COMODOS = {'a sala': (0,8,8,14), 'o hall': (8,8,12.5,14), 'a cozinha': (12.5,8,20,14), 'o corredor': (0,5.8,20,8), 'o quarto': (0,0,6.5,5.8), 'a biblioteca': (6.5,0,13.5,5.8), 'o depósito': (13.5,0,20,5.8)}
PAREDE = {'a sala':'beige_wall_001','o hall':'white_plaster_02','a cozinha':'white_plaster_02','o corredor':'white_plaster_02','o quarto':'blue_plaster_wall','a biblioteca':'yellow_plaster_02','o depósito':'grey_plaster_03'}
PISO = {'a sala':'herringbone_parquet','o hall':'herringbone_parquet','a cozinha':'marble_tiles','o corredor':'herringbone_parquet','o quarto':'oak_wood_planks','a biblioteca':'herringbone_parquet','o depósito':'concrete_floor_worn_001'}
# parede: eixo ('x' = corre em x, no y dado), posicao, inicio, fim, aberturas (centro, largura, base, topo)
P = lambda c, l=1.15: (c, l, 0.0, 2.1); J = lambda c, l=1.6: (c, l, 0.85, 2.3)
PAREDES = [('x',0,0,W,[J(5.4,1.4),J(8.6),J(11.6),J(17.0,1.0)]),('x',D,0,W,[J(1.4),J(6.7),J(14.6),J(18.0)]),('y',0,0,D,[J(2.8),J(11.2,2.0)]),('y',W,0,D,[J(6.9,1.2),J(11.0)]),
           ('x',5.8,0,W,[P(3.8),P(10.0),P(17.8)]),('x',8,0,8,[P(2.2)]),('x',8,12.5,W,[P(17.4)]),('y',8,8,D,[P(10.6)]),('y',12.5,8,D,[P(10.6,1.6)]),('y',6.5,0,5.8,[P(4.6)]),('y',13.5,0,5.8,[P(1.4)])]
# moveis: modelo, x, y, giro (graus; 0 = frente para -y), z
S_, N_, L_, O_ = 0, 180, 90, 270     # frente para sul (-y), norte, leste, oeste
MOVEIS = [('sofa_03',3.9,10.2,N_,0),('modern_coffee_table_01',3.9,11.75,0,0.012),('modern_wooden_cabinet',4.0,13.6,S_,0),('Television_01',4.0,13.6,S_,.68),('sofa_02',1.45,11.6,L_,0),('mid_century_lounge_chair',6.5,11.7,O_,0),('wooden_bookshelf_worn',5.7,8.42,N_,0),('potted_plant_02',7.4,13.35,0,0),('ceramic_vase_01',5.0,13.6,0,.68),
 ('vintage_grandfather_clock_01',8.55,12.4,L_,0),('painted_wooden_bench',12.05,12.9,O_,0),('chinese_screen_panels',8.95,9.0,20,0),('ArmChair_01',11.8,8.75,O_,0),('side_table_01',12.05,9.6,O_,0),('potted_plant_04',12.05,9.6,0,.55),
 ('dining_table',18.1,10.9,90,0),('painted_wooden_chair_01',17.1,10.4,L_,0),('painted_wooden_chair_01',17.1,11.4,L_,0),('painted_wooden_chair_01',19.1,10.4,O_,0),('painted_wooden_chair_01',19.1,11.4,O_,0),('ceramic_vase_01',18.1,10.9,0,.88),('electric_stove',16.3,13.62,S_,0),('painted_wooden_cabinet_02',13.2,8.5,N_,0),('painted_wooden_cabinet',15.2,8.42,N_,0),('potted_plant_04',14.9,11.4,0,.93),
 ('GothicBed_01',3.2,1.35,N_,0),('ClassicNightstand_01',2.0,.4,N_,0),('ClassicNightstand_01',4.35,.4,N_,0),('desk_lamp_arm_01',2.0,.4,N_,.7),('painted_wooden_cabinet_02',.55,5.0,L_,0),('GothicCommode_01',6.05,2.6,O_,0),('chinese_screen_panels',.95,1.35,75,0),('Ottoman_01',3.2,3.0,0,0),
 ('wooden_bookshelf_worn',7.9,3.8,S_,0),('wooden_bookshelf_worn',9.28,3.8,S_,0),('wooden_bookshelf_worn',7.9,2.1,S_,0),('wooden_bookshelf_worn',9.28,2.1,S_,0),('WoodenTable_03',12.2,5.0,S_,0),('GreenChair_01',12.2,4.25,N_,0),('desk_lamp_arm_01',12.6,5.05,S_,.83),('wooden_display_shelves_01',12.9,.42,N_,0),('ArmChair_01',11.6,2.4,O_,0),('side_table_01',11.6,1.5,O_,0),('book_encyclopedia_set_01',11.9,5.05,S_,.83),
 ('steel_frame_shelves_03',15.6,3.0,S_,0),('steel_frame_shelves_03',18.1,3.0,S_,0),('worn_metal_rack',14.05,4.5,L_,0),('wooden_crate_02',16.0,5.2,95,0),('wooden_crate_01',16.0,5.2,-8,.46),('wooden_crate_02',15.9,.55,90,0),('wooden_crate_02',15.9,.55,93,.46),('Barrel_01',19.35,.65,0,0),('Barrel_01',18.6,.6,40,0),('Barrel_01',19.4,1.4,80,0),('cardboard_box_01',16.0,3.0,15,.95),('cardboard_box_01',18.4,1.5,30,0),('cardboard_box_01',18.4,1.5,10,.34),('cardboard_box_01',19.5,5.2,70,0),('cardboard_box_01',19.5,5.2,95,.34),
 ('side_table_01',6.2,6.2,N_,0),('ceramic_vase_01',6.2,6.2,0,.55),('potted_plant_02',.65,7.35,0,0),('Ottoman_01',14.6,7.55,0,0),
 ('wall_clock',14.2,7.9,S_,1.75),
 ('fancy_picture_frame_01',5.0,7.905,S_,1.5),('fancy_picture_frame_01',7.6,5.895,N_,1.5),('fancy_picture_frame_01',12.6,5.895,N_,1.5),('fancy_picture_frame_01',3.9,8.095,N_,1.6),('fancy_picture_frame_01',12.405,12.55,O_,1.55),('fancy_picture_frame_01',6.405,1.0,O_,1.5),('ornate_mirror_01',8.095,9.8,L_,1.35)]
LUSTRES = [(3.9,11.4,1),(10.25,10.6,1),(15.0,10.4,.9),(18.1,10.9,.8),(3.2,3.2,.55),(10.6,4.8,.8),(3.0,6.9,.45),(16.6,6.9,.45),(16.8,4.3,.6)]
CONTAGEM = (10.25, 13.25, 0.0)

# ------------------------------------------------------------ cena
bpy.ops.wm.read_factory_settings(use_empty=True); cena = bpy.context.scene; COL = cena.collection
QUADS = []                                   # (4 cantos, normal, material, escala uv, uv manual)
def quad(a, b, c, d, mat, tam=1.5):          # anti-horario visto de fora
    QUADS.append(([Vector(p) for p in (a,b,c,d)], mat, tam))
def caixa(x0,y0,z0,x1,y1,z1,mat,tam=1.0,pular=''):
    f = {'e':((x0,y1,z0),(x0,y0,z0),(x0,y0,z1),(x0,y1,z1)),'d':((x1,y0,z0),(x1,y1,z0),(x1,y1,z1),(x1,y0,z1)),'f':((x0,y0,z0),(x1,y0,z0),(x1,y0,z1),(x0,y0,z1)),'t':((x1,y1,z0),(x0,y1,z0),(x0,y1,z1),(x1,y1,z1)),'c':((x0,y0,z1),(x1,y0,z1),(x1,y1,z1),(x0,y1,z1)),'b':((x0,y1,z0),(x1,y1,z0),(x1,y0,z0),(x0,y0,z0))}
    for k, v in f.items():
        if k not in pular: quad(*v, mat, tam)
def comodo(x, y):
    for n, (a,b,c,d) in COMODOS.items():
        if a < x < c and b < y < d: return n
h = ESP / 2
for n, (a,b,c,d) in COMODOS.items():
    quad((a,b,0),(c,b,0),(c,d,0),(a,d,0), PISO[n], 1.6 if 'herring' in PISO[n] else 2.0); quad((a,d,ALT),(c,d,ALT),(c,b,ALT),(a,b,ALT), 'white_plaster_02', 2.5)
MAD = 'white_planks_clean'
for eixo, pos, ini, fim, ab in PAREDES:
    M = (lambda s, t, z: (s, pos + t, z)) if eixo == 'x' else (lambda s, t, z: (pos + t, s, z))
    cortes = sorted({ini, fim, *[v for r in COMODOS.values() for v in ((r[0], r[2]) if eixo == 'x' else (r[1], r[3])) if ini < v < fim], *[v for c,l,_,_ in ab for v in (c-l/2, c+l/2)]})
    for s0, s1 in zip(cortes, cortes[1:]):
        m = (s0 + s1) / 2; o = next((a for a in ab if abs(a[0]-m) < a[1]/2), None)
        faixas = [(0, ALT)] if not o else [f for f in ((0, o[2]), (o[3], ALT)) if f[1] - f[0] > .01]
        for lado in (-1, 1):
            n = comodo(*M(m, lado * .3, 0)[:2])
            if not n: continue
            inv = (lado == 1) == (eixo == 'x')
            for z0, z1 in faixas:
                a_, b_ = (s1, s0) if inv else (s0, s1); quad(M(a_, lado*h, z0), M(b_, lado*h, z0), M(b_, lado*h, z1), M(a_, lado*h, z1), PAREDE[n], 2.2)
                if z0 == 0:                      # rodape
                    r = lado * (h + .015); x = sorted((M(s0, lado*h, 0)[0], M(s1, r, 0)[0])); y = sorted((M(s0, lado*h, 0)[1], M(s1, r, 0)[1])); caixa(x[0],y[0],0,x[1],y[1],.11,MAD,1.0,'b')
    for c, l, z0, z1 in ab:                      # batentes e janelas
        e, j = h + .02, .05; porta = z0 == 0
        def bloco(s0, s1, ta, tb, za, zb, mat=MAD): p, q = M(s0, ta, za), M(s1, tb, zb); caixa(min(p[0],q[0]),min(p[1],q[1]),za,max(p[0],q[0]),max(p[1],q[1]),zb,mat,1.0)
        bloco(c-l/2-j, c-l/2+.03, -e, e, z0, z1+j); bloco(c+l/2-.03, c+l/2+j, -e, e, z0, z1+j); bloco(c-l/2, c+l/2, -e, e, z1-.03, z1+j)
        if not porta:
            bloco(c-l/2-j, c+l/2+j, -e-.05, e+.05, z0-j, z0+.02); bloco(c-.025, c+.025, -.03, .03, z0, z1); bloco(c-l/2, c+l/2, -.03, .03, (z0+z1)/2+.25, (z0+z1)/2+.3)
# porta de entrada, bancada, ilha e tapetes
caixa(9.65,D-h-.05,0,10.85,D-h,2.15,'dark_wooden_planks',1.4,'bt'); [caixa(x,D-h-.08,0,x+.1,D-h,2.25,MAD,1,'bt') for x in (9.55,10.85)]; caixa(9.55,D-h-.08,2.15,10.95,D-h,2.25,MAD,1,'t')
for x0, x1 in ((12.6,16.02),(16.58,19.9)): caixa(x0,13.32,0,x1,D-h,.88,MAD,1.0,'tbc'); caixa(x0,13.29,.88,x1,D-h,.92,'marble_tiles',3.0,'tb')
caixa(13.9,10.95,0,16.1,11.85,.88,'oak_wood_planks',1.2,'bc'); caixa(13.85,10.88,.88,16.15,11.92,.93,'marble_tiles',3.0,'')
for x, y, a, b, t in ((3.9,11.7,3.4,2.5,'poly_wool_herringbone'),(3.2,2.9,3.0,2.2,'wool_boucle'),(11.6,2.5,1.8,2.4,'poly_wool_herringbone')): caixa(x-a/2,y-b/2,0,x+a/2,y+b/2,.012,t,1.0,'b')

# atlas de luz: cada face recebe seu retangulo
def empacotar(dens):
    m = 2; itens = []
    for i, (p, _, _) in enumerate(QUADS): itens.append((i, max(2, round((p[1]-p[0]).length*dens)), max(2, round((p[3]-p[0]).length*dens))))
    itens.sort(key=lambda t: -min(t[1], t[2])); x = y = lin = 0; R = {}
    for i, a, b in itens:
        g = b > a; a_, b_ = (b, a) if g else (a, b)
        if a_ + 2*m > TAM_LUZ: return None
        if x + a_ + 2*m > TAM_LUZ: x = 0; y += lin; lin = 0
        if y + b_ + 2*m > TAM_LUZ: return None
        R[i] = (x+m, y+m, a_, b_, g); x += a_ + 2*m; lin = max(lin, b_ + 2*m)
    return R
dens = 90
while not (REC := empacotar(dens)): dens -= 1
log('faces', len(QUADS), 'densidade da luz', dens, 'px/m')
vs, uv1, uv2, mats = [], [], [], []
for i, (p, mat, tam) in enumerate(QUADS):
    n = (p[1]-p[0]).cross(p[3]-p[0]).normalized(); x, y, a, b, g = REC[i]
    for k, q in enumerate(p):
        vs.append(q); uv1.append((q.x/tam, q.y/tam) if abs(n.z) > .5 else (((q.y if abs(n.x) > .5 else q.x))/tam, q.z/tam))
        s, t = (0,1,1,0)[k], (0,0,1,1)[k]; s, t = (t, s) if g else (s, t); uv2.append(((x + .5 + s*(a-1))/TAM_LUZ, (y + .5 + t*(b-1))/TAM_LUZ))
    mats.append(mat)
nomes = sorted(set(mats)); me = bpy.data.meshes.new('arq'); me.from_pydata(vs, [], [tuple(range(i*4, i*4+4)) for i in range(len(QUADS))])
for nm, d in (('UV', uv1), ('Luz', uv2)): me.uv_layers.new(name=nm).data.foreach_set('uv', np.array(d, 'f').ravel())
me.uv_layers.active = me.uv_layers['Luz']           # o bake grava no canal UV ativo
IMGLUZ = bpy.data.images.new('luz', TAM_LUZ, TAM_LUZ, float_buffer=True)
def material(nome, arq, normal=None, rug=None, alfa=False, bake=None):
    m = bpy.data.materials.new(nome); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = .7
    t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(arq, check_existing=True); nt.links.new(t.outputs[0], b.inputs['Base Color'])
    if alfa: nt.links.new(t.outputs[1], b.inputs['Alpha'])
    u = nt.nodes.new('ShaderNodeUVMap'); u.uv_map = 'UV'; nt.links.new(u.outputs[0], t.inputs[0])
    if bake: k = nt.nodes.new('ShaderNodeTexImage'); k.image = bake; u = nt.nodes.new('ShaderNodeUVMap'); u.uv_map = 'Luz'; nt.links.new(u.outputs[0], k.inputs[0]); nt.nodes.active = k
    return m
def salvar_tex(src, dst, tam=1024, q=88): Image.open(src).convert('RGB').resize((tam, tam), Image.LANCZOS).save(dst, quality=q)
for n in nomes:
    me.materials.append(material('arq_' + n, f'{CACHE}/tex/{n}.jpg', bake=IMGLUZ))
    for s in ('', '_n', '_r'): salvar_tex(f'{CACHE}/tex/{n}{s}.jpg', f'{OUT}/arq_{n}{s}.jpg', 1024 if s != '_r' else 512)
me.polygons.foreach_set('material_index', [nomes.index(m) for m in mats]); ARQ = bpy.data.objects.new('arq', me); COL.objects.link(ARQ)

# ------------------------------------------------------------ moveis
MODELO = {}; LIMITE = {'sofa_03':8000,'potted_plant_02':14000,'GothicBed_01':14000,'modern_wooden_cabinet':12000,'wooden_bookshelf_worn':7000,'vintage_grandfather_clock_01':9000,'cardboard_box_01':3000,'wooden_crate_02':4000,'book_encyclopedia_set_01':5000,'desk_lamp_arm_01':6000,'GothicCommode_01':9000,'ornate_mirror_01':5000}
def carregar(i):
    if i in MODELO: return MODELO[i]
    antes = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f'{CACHE}/{i}/{i}.gltf'); novos = [o for o in bpy.data.objects if o not in antes]; bpy.context.view_layer.update()
    bm = bmesh.new(); mm = []
    for o in novos:
        if o.type != 'MESH': continue
        d = o.data.copy(); d.transform(o.matrix_world); idx = []
        for mt in d.materials:
            if mt not in mm: mm.append(mt)
            idx.append(mm.index(mt))
        while len(d.uv_layers) > 1: d.uv_layers.remove(d.uv_layers[-1])
        d.uv_layers[0].name = 'UV'; d.polygons.foreach_set('material_index', [idx[p.material_index] for p in d.polygons]); bm.from_mesh(d)
    for o in novos: bpy.data.objects.remove(o)
    lo = Vector([min(v.co[k] for v in bm.verts) for k in range(3)]); hi = Vector([max(v.co[k] for v in bm.verts) for k in range(3)]); c = (lo + hi) / 2
    for v in bm.verts: v.co -= Vector((c.x, c.y, lo.z))
    r = bpy.data.meshes.new(i); bmesh.ops.triangulate(bm, faces=bm.faces); bm.to_mesh(r); bm.free(); r.shade_smooth()
    def img(mt, nome):
        b = next((x for x in mt.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'), None); s = b.inputs[nome]; fila = [l.from_node for l in s.links]
        while fila:
            x = fila.pop(0)
            if x.type == 'TEX_IMAGE': return bpy.path.abspath(x.image.filepath)
            fila += [l.from_node for e in x.inputs for l in e.links]
    vidro = []
    for k, mt in enumerate(mm):
        nm = f'{i}_{k}'; cor = img(mt, 'Base Color'); alfa = img(mt, 'Alpha'); bs = next(x for x in mt.node_tree.nodes if x.type == 'BSDF_PRINCIPLED')
        if not cor and (bs.inputs['Alpha'].default_value < .9 or bs.inputs['Transmission Weight'].default_value > .1): vidro.append(k)   # vidro: some da malha
        im = Image.open(cor) if cor else Image.new('RGB', (8, 8), tuple(int(255 * max(0, x) ** (1/2.2)) for x in bs.inputs['Base Color'].default_value[:3])); tr = bool(alfa) and im.mode == 'RGBA' and np.asarray(im)[..., 3].min() < 200
        dst = f'{OUT}/{nm}.' + ('png' if tr else 'jpg'); 
        if tr: im.resize((1024,1024)).save(dst)
        else: im.convert('RGB').save(dst, quality=88)
        for soq, s in (('Normal', '_n'), ('Roughness', '_r')):
            a = img(mt, soq)
            if a: salvar_tex(a, f'{OUT}/{nm}{s}.jpg', 1024 if s == '_n' else 512)
        r.materials.append(material(nm, os.path.abspath(dst), alfa=tr)); r.materials[-1]['recorte'] = int(tr)
    if vidro: bm = bmesh.new(); bm.from_mesh(r); bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index in vidro], context='FACES'); bm.to_mesh(r); bm.free()
    teto = LIMITE.get(i, 6000)
    if len(r.polygons) > teto * 1.1:
        o = bpy.data.objects.new('t', r); COL.objects.link(o); md = o.modifiers.new('d', 'DECIMATE'); md.ratio = teto / len(r.polygons); r2 = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o); r = r2
    bm = bmesh.new(); bm.from_mesh(r)                      # malha minima para guardar luz por vertice
    for _ in range(5):
        e = [x for x in bm.edges if x.calc_length() > .17]
        if not e or len(bm.faces) > 9000: break
        bmesh.ops.subdivide_edges(bm, edges=e, cuts=1); bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
    bm.to_mesh(r); bm.free(); MODELO[i] = r; log(i, 'tri', len(r.polygons), 'dim', [round(x, 2) for x in hi - lo], 'mat', len(mm)); return r
objs, tetos = [], []
def por(i, x, y, g, z): o = bpy.data.objects.new(i, carregar(i)); o.location = (x, y, z); o.rotation_euler[2] = math.radians(g); COL.objects.link(o); return o
for m in MOVEIS: objs.append(por(*m))
for x, y, f in LUSTRES:
    o = por('modern_ceiling_lamp_01', x, y, 0, 0); o.location.z = ALT - o.dimensions.z; tetos.append(o)
    l = bpy.data.lights.new('l', 'POINT'); l.energy = 120 * f; l.color = (1, .72, .44); l.shadow_soft_size = .12; q = bpy.data.objects.new('l', l); q.location = (x, y, ALT - o.dimensions.z - .32); COL.objects.link(q)
bpy.context.view_layer.update()

# ------------------------------------------------------------ mapa de alturas para a simulacao (antes de juntar)
CEL = .1; L, Pz = round(W/CEL), round(D/CEL); dg = bpy.context.evaluated_depsgraph_get(); solto = {'wall_clock','fancy_picture_frame_01','ornate_mirror_01'}
altura = np.zeros((Pz, L), 'f')
for o in tetos: o.hide_viewport = True
for o in objs: 
    if o.name.split('.')[0] in solto: o.hide_viewport = True
bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
for z in range(Pz):
    for x in range(L):
        t = 0
        for a in (.15, .5, .85):
            for b in (.15, .5, .85):
                ok, p, *_ = cena.ray_cast(dg, Vector(((x+a)*CEL, (z+b)*CEL, 2.62)), Vector((0,0,-1)))
                if ok: t = max(t, p.z)
        altura[z, x] = t
for eixo, pos, ini, fim, ab in PAREDES:       # paredes cheias; portas livres
    for k in range(round(ini/CEL), round(fim/CEL)):
        c = (k + .5) * CEL; o = next((a for a in ab if abs(a[0]-c) < a[1]/2), None)
        for t in range(int(math.floor((pos-h)/CEL + .01)), int(math.ceil((pos+h)/CEL - .01))):
            if 0 <= t < (Pz if eixo == 'x' else L):
                v = 0 if o and o[2] == 0 else 2.8
                if eixo == 'x': altura[t, k] = v
                else: altura[k, t] = v
for o in objs + tetos: o.hide_viewport = False

# ------------------------------------------------------------ luz
for o in bpy.context.selected_objects: o.select_set(False)
todos = objs + tetos
for o in todos: o.data = o.data.copy(); o.select_set(True)
bpy.context.view_layer.objects.active = todos[0]; bpy.ops.object.join(); MOV = bpy.context.view_layer.objects.active; bpy.ops.object.transform_apply(location=True, rotation=True, scale=True); log('moveis', len(MOV.data.polygons), 'triangulos')
sol = bpy.data.lights.new('sol', 'SUN'); sol.energy = 20; sol.color = (1, .70, .42); sol.angle = .012; o = bpy.data.objects.new('sol', sol); o.rotation_euler = Vector((.80,.42,-.44)).to_track_quat('-Z','Y').to_euler(); COL.objects.link(o)
w = bpy.data.worlds.new('w'); cena.world = w; w.use_nodes = True; bg = w.node_tree.nodes['Background']; bg.inputs[0].default_value = (.55, .70, 1, 1); bg.inputs[1].default_value = 7
for eixo, pos, ini, fim, ab in PAREDES[:4]:   # portais: guiam a luz do ceu pelas janelas
    for c, l, z0, z1 in ab:
        a = bpy.data.lights.new('p', 'AREA'); a.shape = 'RECTANGLE'; a.size = l; a.size_y = z1 - z0; a.cycles.is_portal = True; d = Vector((0, 1 if pos == 0 else -1, 0)) if eixo == 'x' else Vector((1 if pos == 0 else -1, 0, 0))
        q = bpy.data.objects.new('p', a); f = pos - (d.y if eixo == 'x' else d.x) * .1; q.location = (c, f, (z0+z1)/2) if eixo == 'x' else (f, c, (z0+z1)/2); q.rotation_euler = d.to_track_quat('-Z', 'Z').to_euler(); COL.objects.link(q)
cena.render.engine = 'CYCLES'; cy = cena.cycles; cy.samples = SPP; cy.max_bounces = 6; cy.diffuse_bounces = 5; cy.sample_clamp_indirect = 4; cy.use_adaptive_sampling = False; cena.render.bake.margin = 2
def assar(ob, alvo):
    for q in bpy.context.selected_objects: q.select_set(False)
    ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT','INDIRECT'}, target=alvo, margin=2)
ca = MOV.data.color_attributes.new('luz', 'FLOAT_COLOR', 'POINT'); MOV.data.color_attributes.active_color = ca; MOV.data.color_attributes.render_color_index = 0
assar(MOV, 'VERTEX_COLORS'); log('luz dos moveis pronta'); assar(ARQ, 'IMAGE_TEXTURES'); log('luz da casa pronta')
luz = np.array(IMGLUZ.pixels[:], 'f').reshape(TAM_LUZ, TAM_LUZ, 4)[..., :3]
# tira o ruido com o OIDN: renderiza o proprio atlas como um plano emissor e deixa o Cycles limpar
def bordas(m):
    for x, y, a, b, g in REC.values(): m[y-2:y, x:x+a] = m[y:y+1, x:x+a]; m[y+b:y+b+2, x:x+a] = m[y+b-1:y+b, x:x+a]; m[y-2:y+b+2, x-2:x] = m[y-2:y+b+2, x:x+1]; m[y-2:y+b+2, x+a:x+a+2] = m[y-2:y+b+2, x+a-1:x+a]
def limpar(m):
    n = m.shape[0]; c2 = bpy.data.scenes.new('limpa'); im = bpy.data.images.new('m', n, n, float_buffer=True); im.pixels.foreach_set(np.dstack([m, np.ones((n, n), 'f')]).astype('f').ravel()); im.update()
    d = bpy.data.meshes.new('p'); d.from_pydata([(-.5,-.5,0),(.5,-.5,0),(.5,.5,0),(-.5,.5,0)], [], [(0,1,2,3)]); d.uv_layers.new().data.foreach_set('uv', [0,0,1,0,1,1,0,1]); mt = bpy.data.materials.new('p'); mt.use_nodes = True; nt = mt.node_tree; nt.nodes.clear()
    t = nt.nodes.new('ShaderNodeTexImage'); t.image = im; t.interpolation = 'Closest'; e = nt.nodes.new('ShaderNodeEmission'); o = nt.nodes.new('ShaderNodeOutputMaterial'); nt.links.new(t.outputs[0], e.inputs[0]); nt.links.new(e.outputs[0], o.inputs[0]); d.materials.append(mt); c2.collection.objects.link(bpy.data.objects.new('p', d))
    cm = bpy.data.cameras.new('o'); cm.type = 'ORTHO'; cm.ortho_scale = 1; co = bpy.data.objects.new('o', cm); co.location.z = 1; c2.collection.objects.link(co); c2.camera = co; r = c2.render; r.engine = 'CYCLES'; r.resolution_x = r.resolution_y = n; r.filter_size = .01; c2.cycles.filter_width = .01; c2.cycles.samples = 1; c2.cycles.use_denoising = True; c2.cycles.denoiser = 'OPENIMAGEDENOISE'
    r.filepath = f'{CACHE}/limpa.exr'; r.image_settings.file_format = 'OPEN_EXR'; r.image_settings.color_depth = '32'; bpy.ops.render.render(write_still=True, scene=c2.name); q = bpy.data.images.load(r.filepath); return np.array(q.pixels[:], 'f').reshape(n, n, 4)[..., :3]
def acabamento(m):                           # tira luz vazada de dentro das paredes e granulado das pecas finas
    for i, (x, y, a, b, g) in REC.items():
        p, _, _ = QUADS[i]; r = m[y:y+b, x:x+a].copy(); r = r.transpose(1, 0, 2) if g else r
        nq = (p[1]-p[0]).cross(p[3]-p[0]).normalized(); c = sum(p, Vector()) / 4 + nq * .3; n = comodo(c.x, c.y); eixos = []
        for k, (u0, u1) in enumerate(((p[0], p[1]), (p[0], p[3]))):
            t = r.shape[1-k]; ix = np.arange(t); d = u1 - u0; e = 0 if abs(d.x) > .01 else 1 if abs(d.y) > .01 else 2
            if n and e < 2 and d.length > .5 and t > 8:
                w = u0[e] + d[e] * ix / (t-1); lo, hi = COMODOS[n][e] + h, COMODOS[n][e+2] - h; bom = np.nonzero((w > lo + 1.5/dens) & (w < hi - 1.5/dens))[0]
                if len(bom): ix = np.clip(ix, bom[0], bom[-1])
            eixos.append(ix)
        r = r[eixos[1]][:, eixos[0]]
        if min(r.shape[:2]) < 24:              # pecas finas: media larga ao longo da peca
            v = np.sqrt(np.minimum(r, 8)); 
            for ax in (0, 1):
                k = min(9, v.shape[ax]); q = np.concatenate([np.take(v, [0]*k, ax), v, np.take(v, [-1]*k, ax)], ax); v = sum(np.take(q, np.arange(v.shape[ax]) + k + j, ax) * math.exp(-j*j/(k*k*.4+.1)) for j in range(-k, k+1)) / sum(math.exp(-j*j/(k*k*.4+.1)) for j in range(-k, k+1))
            r = v * v
        m[y:y+b, x:x+a] = r.transpose(1, 0, 2) if g else r
    return m
bordas(luz); lim = acabamento(limpar(luz)); bordas(lim)
cod = lambda v: (np.sqrt(np.clip(v, 0, 8) / 8) * 255 + .5).astype('u1')
Image.fromarray(cod(lim)[::-1]).save(f'{OUT}/luz_0.png'); log('luz media', lim.mean((0,1)))

# ------------------------------------------------------------ exportacao
def bloco(f, nome, mapa, rec, brilho, me, sel, cor):
    lt = np.empty(len(me.loops), 'i4'); me.loops.foreach_get('vertex_index', lt); co = np.empty(len(me.vertices)*3, 'f'); me.vertices.foreach_get('co', co); co = co.reshape(-1, 3)
    nr = np.empty(len(me.loops)*3, 'f'); me.loops.foreach_get('normal', nr); tg = np.empty(len(me.loops)*3, 'f'); me.loops.foreach_get('tangent', tg); sg = np.empty(len(me.loops), 'f'); me.loops.foreach_get('bitangent_sign', sg)
    u = np.empty(len(me.loops)*2, 'f'); me.uv_layers['UV'].data.foreach_get('uv', u); u2 = np.zeros(len(me.loops)*2, 'f')
    if mapa >= 0: me.uv_layers['Luz'].data.foreach_get('uv', u2)
    li = sel.ravel(); t = [0, 2, 1]
    d = np.c_[co[lt[li]][:, t], nr.reshape(-1,3)[li][:, t], tg.reshape(-1,3)[li][:, t], -sg[li], u.reshape(-1,2)[li], u2.reshape(-1,2)[li]].astype('<f4'); c = cor[lt[li]] if cor is not None else np.zeros((len(li), 4), 'u1')
    chave = np.c_[np.round(d, 4), c]; _, pri, inv = np.unique(chave, axis=0, return_index=True, return_inverse=True); tri = inv.reshape(-1, 3)[:, t].astype('<i4')
    b = nome.encode(); f.write(struct.pack('<i', len(b)) + b + struct.pack('<iifi', mapa, rec, brilho, len(pri))); f.write(d[pri].tobytes()); f.write(c[pri].astype('u1').tobytes()); f.write(struct.pack('<i', tri.size) + tri.tobytes()); return len(pri), len(tri)
def exportar(f, ob, mapa, cor):
    me = ob.data; bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.triangulate(bm, faces=bm.faces); bm.to_mesh(me); bm.free(); me.calc_tangents(uvmap='UV'); mi = np.empty(len(me.polygons), 'i4'); me.polygons.foreach_get('material_index', mi); grupos = {}
    for k, mt in enumerate(me.materials): grupos.setdefault(mt.name.split('.')[0], []).append(k)
    for nm, ks in grupos.items():
        p = np.nonzero(np.isin(mi, ks))[0]
        if len(p): yield bloco(f, nm, mapa, int(me.materials[ks[0]].get('recorte', 0)), 0.55 if nm.startswith('modern_ceiling') else 0.0, me, np.c_[p*3, p*3+1, p*3+2], cor)
v = np.empty(len(MOV.data.vertices)*4, 'f'); MOV.data.color_attributes['luz'].data.foreach_get('color', v); v = v.reshape(-1, 4)[:, :3]; ar = np.empty(len(MOV.data.edges)*2, 'i4'); MOV.data.edges.foreach_get('vertices', ar); ar = ar.reshape(-1, 2)
nv = np.empty(len(MOV.data.vertices)*3, 'f'); MOV.data.vertices.foreach_get('normal', nv); nv = nv.reshape(-1, 3); jt = (nv[ar[:, 0]] * nv[ar[:, 1]]).sum(1) > .9
for _ in range(2):                           # suaviza entre vertices vizinhos da mesma face
    so, pe = v * 2, np.full((len(v), 1), 2, 'f'); a, b = ar[jt].T; np.add.at(so, a, v[b]); np.add.at(so, b, v[a]); np.add.at(pe, a, 1); np.add.at(pe, b, 1); v = so / pe
cv = np.c_[cod(v), np.full(len(MOV.data.vertices), 255, 'u1')]
corpo = open(f'{OUT}/casa.bytes', 'wb'); corpo.write(struct.pack('<i', 0)); T = list(exportar(corpo, ARQ, 0, None)) + list(exportar(corpo, MOV, -1, cv))
# vidros claros das janelas: fim de tarde do lado de fora
g = np.linspace(0, 1, 256)[:, None, None]; ceu = (np.array([[[250, 214, 170]]]) * (1-g) + np.array([[[196, 214, 236]]]) * g); Image.fromarray(np.broadcast_to(ceu, (256, 256, 3)).astype('u1')[::-1]).save(f'{OUT}/vidro.jpg', quality=92)
vq, vi = [], []
for eixo, pos, ini, fim, ab in PAREDES[:4]:
    s = 1 if pos == 0 else -1
    for c, l, z0, z1 in ab:
        a, b = (c-l/2, c+l/2); pts = [((a, z0), (0,0)), ((b, z0), (1,0)), ((b, z1), (1,1)), ((a, z1), (0,1))]; n = (0,0,s) if eixo == 'x' else (s,0,0); k = len(vq)
        for (q, z), uvp in pts: vq.append((*((q, z, pos) if eixo == 'x' else (pos, z, q)), *n, *((1,0,0) if eixo == 'x' else (0,0,1)), 1, *uvp, 0, 0))
        A = np.array([vq[k+j][:3] for j in range(3)]); 
        o = (0,1,2,0,2,3) if np.dot(np.cross(A[1]-A[0], A[2]-A[0]), n) > 0 else (0,2,1,0,3,2)   # Unity: frente = horario visto de frente, normal = produto vetorial canhoto
        vi += [k + j for j in o]
b = b'vidro'; corpo.write(struct.pack('<i', len(b)) + b + struct.pack('<iifi', -1, 0, 3.2, len(vq)) + np.array(vq, '<f4').tobytes() + bytes([0,0,0,255])*len(vq) + struct.pack('<i', len(vi)) + np.array(vi, '<i4').tobytes())
corpo.seek(0); corpo.write(struct.pack('<i', len(T) + 1)); corpo.close(); log('malhas', len(T)+1, 'vertices', sum(a for a, _ in T), 'triangulos', sum(b for _, b in T))

rgb = np.zeros((Pz, L, 3), 'f'); nc = list(COMODOS)
for k, n in enumerate(nc):                   # luz do piso por celula (borrada: representa a luz no corpo)
    x, y, a, b, g_ = REC[k*2]; r = lim[y:y+b, x:x+a]; r = r.transpose(1, 0, 2) if g_ else r; x0, y0, x1, y1 = COMODOS[n]
    for z in range(round(y0/CEL), round(y1/CEL)):
        for q in range(round(x0/CEL), round(x1/CEL)): rgb[z, q] = r[min(r.shape[0]-1, int(((z+.5)*CEL-y0)/(y1-y0)*r.shape[0])), min(r.shape[1]-1, int(((q+.5)*CEL-x0)/(x1-x0)*r.shape[1]))]
liv = (altura < .12).astype('f')[..., None]; s = np.zeros_like(rgb); p = np.zeros_like(liv)
for dy in range(-5, 6):
    for dx in range(-5, 6): k = math.exp(-(dx*dx+dy*dy)/12); s += np.roll(np.roll(np.minimum(rgb, 3)*liv, dy, 0), dx, 1)*k; p += np.roll(np.roll(liv, dy, 0), dx, 1)*k
rgb = s / np.maximum(p, 1e-3)
with open(f'{OUT}/mapa.bytes', 'wb') as f:
    f.write(struct.pack('<iifff', L, Pz, CEL, 0, 0) + struct.pack('<fff', *CONTAGEM) + struct.pack('<i', len(COMODOS)))
    for n, r in COMODOS.items(): b = n.encode(); f.write(struct.pack('<i', len(b)) + b + struct.pack('<4f', *r))
    f.write(np.clip(np.ceil(altura/.02), 0, 255).astype('u1').tobytes()); f.write((np.sqrt(np.clip(rgb, 0, 4)/4)*255).astype('u1').tobytes())
# reflexo do ambiente (panorama no hall)
cam = bpy.data.cameras.new('pan'); cam.type = 'PANO'; cam.panorama_type = 'EQUIRECTANGULAR'; o = bpy.data.objects.new('pan', cam); o.location = (10.25, 9.6, 1.5); o.rotation_euler = (math.pi/2, 0, 0); COL.objects.link(o); cena.camera = o
cy.samples = 48; cy.use_denoising = True; r = cena.render; r.resolution_x, r.resolution_y = 1024, 512; r.filepath = f'{CACHE}/pan.exr'; r.image_settings.file_format = 'OPEN_EXR'; bpy.ops.render.render(write_still=True)
im = bpy.data.images.load(f'{CACHE}/pan.exr'); a = np.array(im.pixels[:], 'f').reshape(512, 1024, 4)[::-1, :, :3]; Image.fromarray(cod(a)).save(f'{OUT}/ambiente.png')
bpy.ops.wm.save_as_mainfile(filepath=f'{CACHE}/casa.blend'); log('pronto')
