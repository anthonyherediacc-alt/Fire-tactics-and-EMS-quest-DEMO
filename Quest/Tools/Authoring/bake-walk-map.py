"""Bake collision clearance from the supplied station's actual GLB triangle surfaces."""
import json
import struct
from collections import deque
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

base = Path(__file__).resolve().parents[2]
res = base / "Assets/EMS/Resources"
data = (res / "Dock3Station.glb").read_bytes()
length = struct.unpack_from("<I", data, 12)[0]
gltf = json.loads(data[20:20 + length])
binary = memoryview(data)[28 + length:]

def accessor(index):
    a = gltf["accessors"][index]
    view = gltf["bufferViews"][a["bufferView"]]
    dt = np.dtype({5121:"u1", 5123:"<u2", 5125:"<u4", 5126:"<f4"}[a["componentType"]])
    axes = {"SCALAR":1, "VEC3":3}[a["type"]]
    return np.ndarray((a["count"], axes), dtype=dt, buffer=binary,
                      offset=view.get("byteOffset", 0)+a.get("byteOffset", 0),
                      strides=(view.get("byteStride", dt.itemsize*axes), dt.itemsize))

def transform(node):
    if "matrix" in node:
        return np.array(node["matrix"]).reshape(4,4).T
    x,y,z,w = node.get("rotation", [0,0,0,1])
    r = np.array([[1-2*(y*y+z*z),2*(x*y-w*z),2*(x*z+w*y)],
                  [2*(x*y+w*z),1-2*(x*x+z*z),2*(y*z-w*x)],
                  [2*(x*z-w*y),2*(y*z+w*x),1-2*(x*x+y*y)]])
    m = np.eye(4)
    m[:3,:3] = r @ np.diag(node.get("scale", [1,1,1]))
    m[:3,3] = node.get("translation", [0,0,0])
    return m

cell = .1
origin = (-18., -16.)
image = Image.new("L", (360,320), 0)
draw = ImageDraw.Draw(image)
def raster(p):
    return (round((-p[0]-origin[0])/cell), round((p[2]-origin[1])/cell))

def visit(index, parent):
    n = gltf["nodes"][index]
    world = parent @ transform(n)
    for child in n.get("children", []):
        visit(child,world)
    if "mesh" not in n:
        return
    for primitive in gltf["meshes"][n["mesh"]]["primitives"]:
        p = accessor(primitive["attributes"]["POSITION"]) @ world[:3,:3].T + world[:3,3]
        triangles = p[accessor(primitive["indices"]).reshape(-1,3)]
        for h in (.44, .92, 1.42):
            cut = triangles[(triangles[:,:,1].min(1)<h)&(triangles[:,:,1].max(1)>h)]
            for tri in cut:
                points = []
                for a,b in zip(tri, tri[[1,2,0]]):
                    if (a[1]<h)!=(b[1]<h):
                        points.append(raster(a + (b-a)*((h-a[1])/(b[1]-a[1]))))
                if len(points)==2:
                    draw.line(points,fill=255)

for index in gltf["scenes"][gltf.get("scene",0)]["nodes"]:
    visit(index, np.eye(4))
# A 10 cm radius accounts for head clearance. It also closes pinholes in imported mesh seams.
image = image.filter(ImageFilter.MaxFilter(3))
# Mark connected walkable regions. The supplied store has a closed façade, so
# walking up to an entrance must offer the same transition as choosing its sign.
grid = np.asarray(image).copy()
h,w=grid.shape
region=0
for row,col in zip(*np.where(grid == 0)):
    if grid[row,col] != 0:
        continue
    region+=1
    if region >= 255:
        raise ValueError("Too many isolated regions")
    grid[row,col]=region
    queue=deque([(row,col)])
    while queue:
        a,b=queue.popleft()
        for y,x in ((a-1,b),(a+1,b),(a,b-1),(a,b+1)):
            if 0<=y<h and 0<=x<w and grid[y,x]==0:
                grid[y,x]=region
                queue.append((y,x))
out = res / "Dock3StationWalkMap.bytes"
out.write_bytes(struct.pack("<4sHHfff",b"WLK1",image.width,image.height,*origin,cell) + grid.tobytes())
print(out.name, image.width, image.height, "occupied cells", np.count_nonzero(image), "regions", region)
