# -*- coding: utf-8 -*-
"""解析 Stage1_Ranch.scene：输出指定节点（及祖先链、世界坐标）。"""
import re, sys, io

SCENE = r'Project/Assets/_Game/Scenes/Stage1_Ranch.scene'
targets = sys.argv[1:]

go = {}      # gameobject fileID -> name
tf = {}      # transform fileID -> (goID, fatherID, localPos)
comp2go = {} # component fileID -> goID

cur_id = None
cur_type = None
buf = {}

def flush():
    global cur_id, cur_type, buf
    if cur_id is None:
        buf = {}
        return
    if cur_type == '1':
        name = buf.get('m_Name')
        go[cur_id] = name
    elif cur_type == '4':
        m = re.search(r'\{fileID: (\d+)\}', buf.get('m_GameObject', 'fileID: 0'))
        gid = int(m.group(1)) if m else 0
        f = re.search(r'm_Father: \{fileID: (\d+)\}', buf.get('m_Father', ''))
        fid = int(f.group(1)) if f else 0
        p = re.search(r'm_LocalPosition: \{x: ([-\d.e]+), y: ([-\d.e]+), z: ([-\d.e]+)\}', buf.get('m_LocalPosition', ''))
        pos = tuple(float(v) for v in p.groups()) if p else (0, 0, 0)
        tf[cur_id] = (gid, fid, pos)
    comp2go[cur_id] = None
    cur_id = None
    cur_type = None
    buf = {}

with io.open(SCENE, encoding='utf-8') as f:
    for line in f:
        m = re.match(r'--- !u!(\d+) &(\d+)', line)
        if m:
            flush()
            cur_type, cur_id = m.group(1), int(m.group(2))
            continue
        if cur_id is None:
            continue
        if ': ' in line and line.startswith('  '):
            key = line.strip().split(':', 1)[0]
            if key in ('m_Name', 'm_GameObject', 'm_Father', 'm_LocalPosition'):
                buf[key] = line.strip()
flush()

# transform fileID -> go name
tf_go_name = {tid: go.get(gid) for tid, (gid, fid, pos) in tf.items()}
go2tf = {}
for tid, (gid, fid, pos) in tf.items():
    go2tf[gid] = (tid, fid, pos)

def world_pos(gid):
    chain = []
    tid = go2tf.get(gid, (None,))[0]
    x = y = z = 0.0
    cur = tid
    depth = 0
    while cur and cur in tf and depth < 40:
        g, f, p = tf[cur]
        x += p[0]; y += p[1]; z += p[2]
        cur = f
        depth += 1
    return (round(x, 2), round(y, 2), round(z, 2))

def ancestry(gid):
    names = []
    tid = go2tf.get(gid, (None,))[0]
    cur = tid
    depth = 0
    while cur and cur in tf and depth < 40:
        g, f, p = tf[cur]
        names.append(go.get(g))
        cur = f
        depth += 1
    return ' < '.join(n for n in names if n)

for gid, name in go.items():
    if name in targets:
        print(f'{name}: world={world_pos(gid)} | {ancestry(gid)}')
