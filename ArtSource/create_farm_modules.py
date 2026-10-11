"""Export four authored static low-poly OBJ modules; no external dependencies.

Coordinates here use Unity axes: X length, Y height, Z width. Each module has a
bottom-center pivot. Edge slopes face +Z; corner slopes face +X and +Z.
The game only instantiates the resulting prefabs; this file is not runtime code.
"""
import math
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUTPUT = os.path.join(ROOT, "Assets", "FarmingIsland", "Models", "Farming")
os.makedirs(OUTPUT, exist_ok=True)

def author(name, vertices, faces):
    centroid = tuple(sum(v[i] for v in vertices) / len(vertices) for i in range(3))
    polygons, normals = [], []
    for face in faces:
        a, b, c = [vertices[i] for i in face[:3]]
        u, v = [b[i] - a[i] for i in range(3)], [c[i] - a[i] for i in range(3)]
        n = [u[1]*v[2] - u[2]*v[1], u[2]*v[0] - u[0]*v[2], u[0]*v[1] - u[1]*v[0]]
        center = [sum(vertices[j][i] for j in face) / len(face) for i in range(3)]
        if sum(n[i] * (center[i] - centroid[i]) for i in range(3)) < 0:
            face = tuple(reversed(face))
            n = [-component for component in n]
        length = math.sqrt(sum(component * component for component in n))
        # OBJ is right-handed; Unity's OBJ importer mirrors X back on import.
        normals.append((-n[0]/length, n[1]/length, n[2]/length))
        polygons.append(tuple(reversed(face)))
    path = os.path.join(OUTPUT, name + '.obj')
    with open(path, 'w', encoding='ascii', newline='\n') as stream:
        stream.write('# Authored unit module. Bottom-center pivot; hard face normals.\n')
        stream.write('o ' + name + '\ns off\n')
        for x, y, z in vertices:
            stream.write(f'v {-x:.6f} {y:.6f} {z:.6f}\n')
        for x, y, z in normals:
            stream.write(f'vn {x:.6f} {y:.6f} {z:.6f}\n')
        for index, face in enumerate(polygons, 1):
            stream.write('f ' + ' '.join(f'{v+1}//{index}' for v in face) + '\n')


# A flat top with only 4.5cm of elevation. Internal sides meet other modules.
author('FarmBaseCenter', [
    (-.5, 0, -.5), (.5, 0, -.5), (.5, 0, .5), (-.5, 0, .5),
    (-.5, .045, -.5), (.5, .045, -.5), (.5, .045, .5), (-.5, .045, .5),
], [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5),
    (2, 3, 7, 6), (3, 0, 4, 7)])

# Bevel is part of the module: no perimeter strip laid over old squares.
author('FarmBaseEdge', [
    (-.5, 0, -.5), (.5, 0, -.5), (.5, 0, .5), (-.5, 0, .5),
    (-.5, .045, -.5), (.5, .045, -.5), (.5, .045, .32), (-.5, .045, .32),
], [(0, 3, 2, 1), (4, 5, 6, 7), (7, 6, 2, 3), (0, 1, 5, 4),
    (1, 2, 6, 5), (3, 0, 4, 7)])

# The +X/+Z footprint corner is chamfered; both neighboring edge profiles match.
author('FarmBaseCorner', [
    (-.5, 0, -.5), (.5, 0, -.5), (.5, 0, .34), (.34, 0, .5), (-.5, 0, .5),
    (-.5, .045, -.5), (.32, .045, -.5), (.32, .045, .32), (-.5, .045, .32),
], [(0, 4, 3, 2, 1), (5, 6, 7, 8), (0, 1, 6, 5),
    (1, 2, 7, 6), (2, 3, 7), (3, 4, 8, 7), (4, 0, 5, 8)])

# One straight segment along X. Broad flat crest and hard-faced, shallow slopes.
# End faces touch at cell boundaries; only the two row ends are inset in Unity.
profile = [(-.38, 0), (-.25, .025), (-.17, .055), (.17, .055), (.25, .025), (.38, 0)]
verts = [(x, height, z) for x in (-.5, .5) for z, height in profile]
count = len(profile)
faces = [(i, i + 1, count + i + 1, count + i) for i in range(count - 1)]
faces += [tuple(range(count - 1, -1, -1)), tuple(range(count, 2 * count)),
          (0, count, 2 * count - 1, count - 1)]
author('FarmFurrow', verts, faces)

print('FARM_MODULES_AUTHORED: ' + OUTPUT)
