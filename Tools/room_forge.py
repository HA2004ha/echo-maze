#!/usr/bin/env python3
"""Emit the nine room-graph levels for chapters II-X.

This is the generator §1 of Docs/LEVELS/ROOM_GENERATION.md calls for: a seeded randomized DFS
spanning tree over a coarse room lattice, then a controlled number of loop edges. Rooms sit on a
10-cell pitch with 4-6 cell sides, so any two orthogonal neighbours have a gap of at least 4 wall
cells — exactly what the C# rasterizer needs for a corridor whose ends may both be doors.

The committed JSON is the level. The seed is a record, not a runtime input: regenerating with the
same seed reproduces the file, and a designer may still hand-edit the JSON afterwards (the C#
validator and the EditMode tests apply to whatever is committed).
"""
import json, os, random, sys
from collections import deque

OUT = "Assets/Data/Levels"
PITCH = 10

# Room ids are written into the grid as the room's floor character, so they may not be a character
# the map already uses for something else (D door, L locked door, C crawler, c patrol, E exit,
# P spawn, G glass, S sanctuary, R plate, Z holdout, N noise, V valve). These are the free letters,
# in the order rooms are named.
ROOM_LETTERS = list("ABFHIKMOQTUWXY")

CONFIGS = {
    # name, seed, lattice cols x rows, room count, loops, extra doors, locked goal edge
    "Level02_Corridor":      dict(seed=2,  cols=3, rows=2, rooms=5,  loops=0, extra_doors=0, locked=False),
    "Level03_FloodedWing":   dict(seed=3,  cols=3, rows=2, rooms=6,  loops=0, extra_doors=0, locked=False),
    "Level04_ListeningRoom": dict(seed=4,  cols=3, rows=3, rooms=7,  loops=1, extra_doors=0, locked=False),
    "Level05_SumpStairs":    dict(seed=5,  cols=3, rows=3, rooms=7,  loops=1, extra_doors=1, locked=False),
    "Level06_BoilerRun":     dict(seed=6,  cols=4, rows=2, rooms=8,  loops=1, extra_doors=1, locked=True),
    "Level07_DryWell":       dict(seed=7,  cols=4, rows=2, rooms=8,  loops=2, extra_doors=1, locked=False),
    "Level08_ColdStore":     dict(seed=8,  cols=3, rows=3, rooms=9,  loops=2, extra_doors=1, locked=True),
    "Level09_Floodgate":     dict(seed=9,  cols=4, rows=3, rooms=10, loops=2, extra_doors=2, locked=True),
    "Level10_Sump":          dict(seed=10, cols=4, rows=3, rooms=12, loops=2, extra_doors=2, locked=True),
}

# Content briefs: how many of each kind, and the rooms they prefer. "solution" means rooms on the
# start-goal path (excluding both ends); "hub"/"alcove"/"passage" are graph roles derived after the
# topology is built. The crawler is one per level and gets a clear beat inside a single room.
CONTENT = {
    "Level02_Corridor":      dict(crawler=1, sanctuary=1, glass=0, noise=0, hollow=1, box=1),
    "Level03_FloodedWing":   dict(crawler=0, sanctuary=1, glass=3, noise=1, hollow=0, box=1),
    "Level04_ListeningRoom": dict(crawler=1, sanctuary=1, glass=1, noise=0, hollow=1, box=1),
    "Level05_SumpStairs":    dict(crawler=1, sanctuary=1, glass=3, noise=0, hollow=0, box=1),
    "Level06_BoilerRun":     dict(crawler=1, sanctuary=1, glass=1, noise=2, hollow=0, box=1),
    "Level07_DryWell":       dict(crawler=1, sanctuary=1, glass=1, noise=0, hollow=2, box=1),
    "Level08_ColdStore":     dict(crawler=1, sanctuary=1, glass=1, noise=0, hollow=0, box=3),
    "Level09_Floodgate":     dict(crawler=1, sanctuary=1, glass=2, noise=1, hollow=1, box=1),
    "Level10_Sump":          dict(crawler=1, sanctuary=2, glass=2, noise=1, hollow=1, box=2),
}


def neighbours(cell, cols, rows):
    c, r = cell
    for dc, dr in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        nc, nr = c + dc, r + dr
        if 0 <= nc < cols and 0 <= nr < rows:
            yield (nc, nr)


def spanning_tree(cols, rows, start, rng):
    """Randomized DFS over the whole lattice. Returns parent map oriented away from start."""
    parent = {start: None}
    order = list(neighbours(start, cols, rows))
    rng.shuffle(order)
    stack = [(start, iter(order))]
    while stack:
        node, pending = stack[-1]
        advanced = False
        for nxt in pending:
            if nxt in parent:
                continue
            parent[nxt] = node
            kids = list(neighbours(nxt, cols, rows))
            rng.shuffle(kids)
            stack.append((nxt, iter(kids)))
            advanced = True
            break
        if not advanced:
            stack.pop()
    return parent


def prune_to(parent, start, count, rng):
    """Remove leaves (never the start) until count cells remain. A pruned leaf keeps the tree connected."""
    children = {cell: [n for n, p in parent.items() if p == cell] for cell in parent}
    active = set(parent)
    while len(active) > count:
        leaves = [cell for cell in active if cell != start and len(children.get(cell, [])) == 0]
        if not leaves:
            break
        victim = rng.choice(sorted(leaves))
        active.remove(victim)
        par = parent[victim]
        if par is not None and par in children:
            children[par].remove(victim)
    return active


def tree_edges(parent, active, start):
    edges = []
    for cell in active:
        if cell == start:
            continue
        par = parent[cell]
        if par in active:
            edges.append((par, cell))
    return edges


def bfs(adjacency, start):
    dist = {start: 0}
    queue = deque([start])
    while queue:
        node = queue.popleft()
        for nxt in adjacency[node]:
            if nxt not in dist:
                dist[nxt] = dist[node] + 1
                queue.append(nxt)
    return dist


def shortest_distance(edges, start, goal):
    adjacency = {}
    for a, b in edges:
        adjacency.setdefault(a, []).append(b)
        adjacency.setdefault(b, []).append(a)
    dist = {start: 0}
    queue = deque([start])
    while queue:
        node = queue.popleft()
        for nxt in adjacency.get(node, ()):
            if nxt not in dist:
                dist[nxt] = dist[node] + 1
                queue.append(nxt)
    return dist.get(goal, 10 ** 9)


def add_loops(edges, active, cols, rows, start, goal, count, rng, min_solution):
    """Add extra edges, never incident to the goal (its single edge is the gate).

    A loop is a shortcut or a second way round, not a replacement for the route: a candidate that
    would drop the start-to-goal walk below `min_solution` rooms is rejected, otherwise a single
    lucky loop beside the gate turns a six-room chapter into a two-door corridor.
    """
    existing = {frozenset((a, b)) for a, b in edges}
    candidates = []
    for cell in sorted(active):
        if cell == goal:
            continue
        for nxt in sorted(neighbours(cell, cols, rows)):
            if nxt not in active or nxt == goal:
                continue
            key = frozenset((cell, nxt))
            if key not in existing:
                candidates.append((cell, nxt))
    rng.shuffle(candidates)

    added = []
    for a, b in candidates:
        if len(added) >= count:
            break
        key = frozenset((a, b))
        # The reverse of a candidate is also in the shuffled list; the set check is what stops the
        # same corridor being written twice with its ends swapped.
        if key in existing:
            continue
        if shortest_distance(edges + [(a, b)], start, goal) < min_solution:
            continue
        edges.append((a, b))
        added.append((a, b))
        existing.add(key)
    return edges


def build_topology(cfg, rng):
    cols, rows = cfg["cols"], cfg["rows"]
    start = (0, rows - 1)
    parent = spanning_tree(cols, rows, start, rng)
    active = prune_to(parent, start, cfg["rooms"], rng)
    edges = tree_edges(parent, active, start)

    adjacency = {cell: [] for cell in active}
    for a, b in edges:
        adjacency[a].append(b)
        adjacency[b].append(a)

    # The goal is the deepest room: a maze ends at the far end of the dig, not beside the entrance.
    dist = bfs(adjacency, start)
    goal = max(sorted(dist), key=lambda cell: (dist[cell], cell[0], cell[1]))
    min_solution = max(3, dist[goal] // 2)
    edges = add_loops(edges, active, cols, rows, start, goal, cfg["loops"], rng, min_solution)

    adjacency = {cell: [] for cell in active}
    for a, b in edges:
        adjacency[a].append(b)
        adjacency[b].append(a)
    return start, goal, active, edges, adjacency


def room_size(kind, rng):
    if kind == "hub":
        return rng.choice([(6, 5), (6, 6), (5, 6)])
    if kind == "alcove":
        return (4, 4)
    if kind == "entrance":
        return (5, 5)
    if kind == "goal":
        return rng.choice([(5, 5), (6, 5), (5, 6)])
    return rng.choice([(5, 5), (4, 4), (5, 4), (4, 5)])


def roles(active, adjacency, start, goal):
    kind = {}
    for cell in active:
        degree = len(adjacency[cell])
        if cell == start:
            kind[cell] = "entrance"
        elif cell == goal:
            kind[cell] = "goal"
        elif degree >= 3:
            kind[cell] = "hub"
        elif degree == 1:
            kind[cell] = "alcove"
        else:
            kind[cell] = "passage"
    return kind


def solution_path(adjacency, start, goal):
    """BFS parent chain, preferring the tree edge when a loop gives two equal-length routes."""
    parent = {start: None}
    queue = deque([start])
    while queue:
        node = queue.popleft()
        if node == goal:
            break
        for nxt in sorted(adjacency[node]):
            if nxt not in parent:
                parent[nxt] = node
                queue.append(nxt)
    path = [goal]
    while path[-1] != start:
        path.append(parent[path[-1]])
    return list(reversed(path))


def pick(pool, used, rng, prefer_degree=False, adjacency=None):
    choices = [cell for cell in pool if cell not in used]
    if not choices:
        return None
    if prefer_degree and adjacency is not None:
        choices.sort(key=lambda cell: (-len(adjacency[cell]), cell))
        return choices[0]
    return rng.choice(choices)


def choose_rooms(active, adjacency, start, goal, kind, rng):
    """Pick rooms by role, never the start or goal, widest first when a category runs out."""
    hubs = sorted([c for c in active if kind[c] == "hub"], key=lambda c: (-len(adjacency[c]), c))
    alcoves = sorted([c for c in active if kind[c] == "alcove"])
    passages = sorted([c for c in active if kind[c] == "passage"], key=lambda c: (-len(adjacency[c]), c))
    path = solution_path(adjacency, start, goal)
    middle = [c for c in path if c not in (start, goal)]

    def ordered(pool):
        return [c for c in pool if c not in (start, goal)]

    result = {}
    result["hub"] = ordered(hubs)
    result["alcove"] = ordered(alcoves)
    result["passage"] = ordered(passages)
    result["middle"] = ordered(middle)
    result["any"] = ordered(sorted(active))
    return result


def assign_content(cfg, active, adjacency, start, goal, kind, edges, rng):
    brief = CONTENT[cfg["name"]]
    rooms = choose_rooms(active, adjacency, start, goal, kind, rng)
    used = {start, goal}
    content = []

    def take(category, count):
        picked = []
        pool = [c for c in rooms[category] if c not in used]
        if category == "middle":
            # Spread along the route rather than taking the same three adjacent rooms.
            if count == 1 and pool:
                picked.append(pool[len(pool) // 2])
            else:
                step = max(1, len(pool) // max(1, count))
                for i in range(count):
                    if i * step < len(pool):
                        picked.append(pool[i * step])
            pool = [c for c in pool if c not in picked]
        if len(picked) < count:
            # A room already holding a set piece is not offered again: otherwise a small graph puts
            # the sanctuary, the crate, the glass and the hollow in the same four-by-four room.
            for pool_name in ("hub", "passage", "alcove", "any"):
                for cell in rooms[pool_name]:
                    if len(picked) >= count:
                        break
                    if cell not in picked and cell not in used:
                        picked.append(cell)
                if len(picked) >= count:
                    break
        picked = picked[:count]
        for cell in picked:
            used.add(cell)
        return picked

    # A sanctuary or a box changes how a room is read, so place the set pieces first. Then the
    # route rooms get their glass/noise, and the hollows go in alcoves.
    sanctuary_rooms = take("hub", brief["sanctuary"])
    for cell in sanctuary_rooms:
        content.append({"kind": "sanctuary", "room": None, "_cell": cell})

    box_rooms = take("passage", brief["box"])
    for cell in box_rooms:
        content.append({"kind": "box", "room": None, "_cell": cell})

    for kind_name, category in (("glass", "middle"), ("noise", "passage"), ("hollow", "alcove")):
        count = brief[kind_name]
        if count:
            for cell in take(category, count):
                content.append({"kind": kind_name, "room": None, "_cell": cell})

    if cfg["locked"]:
        # One valve, on the start side of the locked goal edge. The goal room's own room is sealed, so
        # any other room is reachable before the door if the player can open the ordinary doors.
        valve_room = None
        for cell in rooms["middle"] or rooms["hub"] or rooms["any"]:
            if cell not in (start, goal):
                valve_room = cell
                break
        if valve_room is not None:
            content.append({"kind": "valve", "room": None, "_cell": valve_room})

    if brief["crawler"]:
        # One clear room, wide enough for a beat, without a box or a sanctuary in it: a creature walking
        # a sanctuary's room would either ignore the safe zone or stand inside it, both wrong.
        setpieces = set(box_rooms) | set(sanctuary_rooms)
        candidates = [c for c in rooms["hub"] + rooms["passage"] + rooms["middle"]
                      if c not in (start, goal) and c not in setpieces]
        if candidates:
            crawler_room = candidates[0]
            # Three beats in the one room: the rasterizer spreads them along its longest axis, so the
            # creature walks a clear line and never tries to cross a wall or a doorway.
            content.append({"kind": "crawler", "room": None, "_cell": crawler_room,
                            "_patrol": [crawler_room, crawler_room, crawler_room]})

    return content


def build_level(name, cfg):
    cfg = dict(cfg, name=name)
    rng = random.Random(cfg["seed"])
    start, goal, active, edges, adjacency = build_topology(cfg, rng)
    kind = roles(active, adjacency, start, goal)

    # Name rooms in reading order: bottom row first, left to right. The letters are the free map
    # characters, so the letter is also the floor the rasterizer writes.
    ordered = sorted(active, key=lambda cell: (cell[1], cell[0]))
    letters = {}
    for cell, letter in zip(ordered, ROOM_LETTERS):
        letters[cell] = letter

    rooms = []
    for cell in ordered:
        w, h = room_size(kind[cell], rng)
        rooms.append({
            "id": letters[cell],
            "kind": kind[cell],
            "x": cell[0] * PITCH,
            "y": cell[1] * PITCH,
            "w": w,
            "h": h,
        })

    content = assign_content(cfg, active, adjacency, start, goal, kind, edges, rng)

    # Orient tree edges away from the start, so "from" is the parent. Loops keep the order they were
    # found in. A door at the start end of the first dig teaches the verb; a door (sometimes locked)
    # at the goal end proves the exit is gated; extra doors add pressure without moving the gate.
    first_edge = None
    for a, b in edges:
        if a == start:
            first_edge = (a, b)
            break
    if first_edge is None:
        for a, b in edges:
            if b == start:
                first_edge = (b, a)
                break

    goal_parent = None
    for a, b in edges:
        if b == goal:
            goal_parent = a
        elif a == goal:
            goal_parent = b

    corridors = []
    for a, b in edges:
        c = {"from": letters[a], "to": letters[b], "width": 1,
             "doorFrom": False, "doorTo": False, "lockedFrom": False, "lockedTo": False}
        if first_edge and a == first_edge[0] and b == first_edge[1]:
            c["doorFrom"] = True
        if b == goal and a == goal_parent:
            c["doorTo"] = True
        corridors.append(c)

    # Extra doors: chosen after the fixed ones so the start and goal gates are never overwritten.
    fixed = {i for i, c in enumerate(corridors) if c["doorFrom"] or c["doorTo"]}
    candidates = [i for i in range(len(corridors)) if i not in fixed]
    rng.shuffle(candidates)
    for i in candidates[:cfg["extra_doors"]]:
        if rng.random() < 0.5:
            corridors[i]["doorFrom"] = True
        else:
            corridors[i]["doorTo"] = True

    if cfg["locked"]:
        for c in corridors:
            if c["to"] == letters[goal] and c["from"] == letters[goal_parent]:
                c["doorTo"] = True
                c["lockedTo"] = True
            elif c["from"] == letters[goal] and c["to"] == letters[goal_parent]:
                c["doorFrom"] = True
                c["lockedFrom"] = True

    for item in content:
        item["room"] = letters[item.pop("_cell")]
        if "_patrol" in item:
            item["patrol"] = [letters[cell] for cell in item.pop("_patrol")]

    # A stable order: rooms in reading order, content by kind, corridors in graph order.
    content.sort(key=lambda item: ("crawler", "sanctuary", "valve", "glass", "noise", "hollow", "box")
                 .index(item["kind"]))

    return {
        "name": name,
        "seed": cfg["seed"],
        "cellSize": 2.0,
        "start": letters[start],
        "goal": letters[goal],
        "rooms": rooms,
        "corridors": corridors,
        "content": content,
    }


def main():
    os.makedirs(OUT, exist_ok=True)
    for name, cfg in CONFIGS.items():
        doc = build_level(name, cfg)
        path = os.path.join(OUT, name + ".json")
        with open(path, "w") as f:
            json.dump(doc, f, indent=2)
            f.write("\n")
        print("wrote", path)
    return 0


if __name__ == "__main__":
    sys.exit(main())
