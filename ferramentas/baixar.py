"""Baixa modelos e texturas da Poly Haven (CC0) para a pasta de cache. Uso: python baixar.py <cache>"""
import json, os, sys, urllib.request, concurrent.futures as cf
C = sys.argv[1]
MODELOS = """sofa_03 sofa_02 mid_century_lounge_chair modern_coffee_table_01 modern_wooden_cabinet Television_01 wooden_bookshelf_worn potted_plant_02 potted_plant_04
vintage_grandfather_clock_01 painted_wooden_bench ArmChair_01 chinese_screen_panels modern_ceiling_lamp_01 dining_table painted_wooden_chair_01 electric_stove painted_wooden_cabinet_02
GothicBed_01 ClassicNightstand_01 GothicCommode_01 desk_lamp_arm_01 WoodenTable_03 GreenChair_01 wooden_display_shelves_01 steel_frame_shelves_03 worn_metal_rack wooden_crate_01 wooden_crate_02 cardboard_box_01
Barrel_01 book_encyclopedia_set_01 ornate_mirror_01 side_table_01 Ottoman_01 fancy_picture_frame_01 ceramic_vase_01 wall_clock painted_wooden_cabinet""".split()
TEXTURAS = "herringbone_parquet marble_tiles beige_wall_001 white_plaster_02 blue_plaster_wall yellow_plaster_02 grey_plaster_03 concrete_floor_worn_001 oak_wood_planks white_planks_clean poly_wool_herringbone fabric_pattern_07 wool_boucle dark_wooden_planks interior_tiles laminate_floor_02".split()
def get(u):
    r = urllib.request.Request(u, headers={'User-Agent': 'jogo-esconde-esconde'}); return urllib.request.urlopen(r, timeout=90).read()
def salvar(u, p):
    if os.path.exists(p): return
    os.makedirs(os.path.dirname(p), exist_ok=True); d = get(u); open(p, 'wb').write(d)
def modelo(i):
    try:
        g = json.loads(get(f'https://api.polyhaven.com/files/{i}'))['gltf']['1k']['gltf']; salvar(g['url'], f'{C}/{i}/{i}.gltf')
        for n, f in g['include'].items(): salvar(f['url'], f'{C}/{i}/{n}')
        return i + ' ok'
    except Exception as e: return f'{i} FALHOU {e}'
def textura(i):
    try:
        g = json.loads(get(f'https://api.polyhaven.com/files/{i}'))
        for k, s in (('Diffuse', ''), ('nor_gl', '_n'), ('Rough', '_r')): salvar(g[k]['1k']['jpg']['url'], f'{C}/tex/{i}{s}.jpg')
        return i + ' ok'
    except Exception as e: return f'{i} FALHOU {e}'
with cf.ThreadPoolExecutor(6) as ex:
    for r in list(ex.map(modelo, MODELOS)) + list(ex.map(textura, TEXTURAS)):
        if 'FALHOU' in r: print(r)
print('modelos', len(MODELOS), 'texturas', len(TEXTURAS))
