#!/usr/bin/env python3
"""Check the room-graph JSONs against the C# rasterizer's routing rules, without Unity.

Mirrors RoomRasterizer.Route/TryRoute: a corridor is routable only when the two rooms face each other on one
axis across >= MinWallGap(3) wall cells and overlap on the other axis. Simulates the carve into a char grid,
then reports connectivity, door-gating, and the maze-feel metrics the plan sets bands for.
"""
import json, glob, os, sys
from collections import deque

MIN_WALL_GAP = 3
MIN_ROOM_SIDE = 3

def min_gap(c):
    return MIN_WALL_GAP + 1 if (c.get("doorFrom") or c.get("doorTo")) else MIN_WALL_GAP

def load(path):
    with open(path) as f:
        return json.load(f)

def bounds(r):
    # Grid coordinates: the rasterizer puts a one-cell wall ring round the map, so a room at JSON (x,y)
    # occupies grid (x+1 .. x+w, y+1 .. y+h).
    return r["x"] + 1, r["y"] + 1, r["x"] + r["w"], r["y"] + r["h"]

def route(level, corr):
    a = level["rooms_by_id"][corr["from"]]
    b = level["rooms_by_id"][corr["to"]]
    for horizontal in (True, False):
        got = try_route(a, b, corr, horizontal)
        if got:
            return got
    return None

def try_route(a, b, corr, horizontal):
    ax0, ay0, ax1, ay1 = bounds(a)
    bx0, by0, bx1, by1 = bounds(b)
    if horizontal:
        a_left = ax1 < bx0
        b_left = bx1 < ax0
        if not (a_left or b_left):
            return None
        gap = (bx0 - ax1 - 1) if a_left else (ax0 - bx1 - 1)
        if gap < min_gap(corr):
            return None
        lo, hi = max(ay0, by0), min(ay1, by1)
        if hi < lo:
            return None
        y = (lo + hi) // 2
        if a_left:
            sx, ex = ax1 + 1, bx0 - 1
        else:
            sx, ex = ax0 - 1, bx1 + 1
        return ("h", sx, ex, y, corr)
    else:
        a_below = ay1 < by0
        b_below = by1 < ay0
        if not (a_below or b_below):
            return None
        gap = (by0 - ay1 - 1) if a_below else (ay0 - by1 - 1)
        if gap < min_gap(corr):
            return None
        lo, hi = max(ax0, bx0), min(ax1, bx1)
        if hi < lo:
            return None
        x = (lo + hi) // 2
        if a_below:
            sy, ey = ay1 + 1, by0 - 1
        else:
            sy, ey = ay0 - 1, by1 + 1
        return ("v", sy, ey, x, corr)

def check(name, level):
    errs = []
    rooms = level["rooms"]
    level["rooms_by_id"] = {r["id"]: r for r in rooms}
    W = max(r["x"] + r["w"] for r in rooms) + 2
    H = max(r["y"] + r["h"] for r in rooms) + 2
    grid = [["#"] * W for _ in range(H)]
    for r in rooms:
        gx0, gy0, gx1, gy1 = bounds(r)
        for yy in range(gy0, gy1 + 1):
            for xx in range(gx0, gx1 + 1):
                grid[yy][xx] = r["id"]

    seen_edges = set()
    for corr in level["corridors"]:
        key = frozenset((corr["from"], corr["to"]))
        if key in seen_edges:
            errs.append(f"corridor {corr['from']}->{corr['to']} is declared twice")
        seen_edges.add(key)
        got = route(level, corr)
        if not got:
            errs.append(f"corridor {corr['from']}->{corr['to']} not routable")
            continue
        orient, s, e, fixed, c = got
        if orient == "h":
            cells = [(x, fixed) for x in range(s, e + 1)]
        else:
            cells = [(fixed, y) for y in range(s, e + 1)]
        for i, (x, y) in enumerate(cells):
            if grid[y][x] != "#":
                errs.append(f"corridor {c['from']}->{c['to']} crosses occupied cell {x},{y} ({grid[y][x]})")
            ch = "."
            if i == 0 and c.get("doorFrom"):
                ch = "L" if c.get("lockedFrom") else "D"
            elif i == len(cells) - 1 and c.get("doorTo"):
                ch = "L" if c.get("lockedTo") else "D"
            grid[y][x] = ch

    # graph checks
    adj = {r["id"]: [] for r in rooms}
    for c in level["corridors"]:
        adj[c["from"]].append(c["to"]); adj[c["to"]].append(c["from"])
    def reach(start, block_doors, block_locked=False):
        seen = {start}; q = deque([start])
        gated = set()
        locked = set()
        for c in level["corridors"]:
            if c.get("doorFrom") or c.get("doorTo"):
                gated.add(frozenset((c["from"], c["to"])))
            if c.get("lockedFrom") or c.get("lockedTo"):
                locked.add(frozenset((c["from"], c["to"])))
        while q:
            u = q.popleft()
            for v in adj[u]:
                edge = frozenset((u, v))
                if block_doors and edge in gated:
                    continue
                if block_locked and edge in locked:
                    continue
                if v not in seen:
                    seen.add(v); q.append(v)
        return seen
    r_all = reach(level["start"], False)
    if level["goal"] not in r_all:
        errs.append("goal unreachable with doors open")
    if len(r_all) != len(rooms):
        errs.append(f"not all rooms reachable: {sorted(set(adj) - r_all)}")
    r_closed = reach(level["start"], True)
    if level["goal"] in r_closed:
        errs.append("goal reachable with doors closed (no door gates it)")

    # Soft-lock: an ordinary door can be opened, a locked one cannot. So a valve must sit on the
    # start side of every locked edge, which is exactly "reachable with locked edges blocked".
    r_locked = reach(level["start"], False, block_locked=True)
    valves = [c["room"] for c in level["content"] if c["kind"] == "valve"]
    locks = [c for c in level["corridors"] if c.get("lockedFrom") or c.get("lockedTo")]
    if locks and not valves:
        errs.append("a door is locked but no valve opens it")
    for room in valves:
        if room not in r_locked:
            errs.append(f"valve in room {room} is behind the locked door it opens")

    # metrics
    n = len(rooms)
    deg = [len(adj[r["id"]]) for r in rooms]
    branch = sum(deg) / n
    leaves = sum(1 for d in deg if d == 1)
    de = leaves / n
    junc = sum(1 for d in deg if d >= 3) / n
    # BFS dist start->goal
    dist = {level["start"]: 0}; q = deque([level["start"]])
    while q:
        u = q.popleft()
        for v in adj[u]:
            if v not in dist:
                dist[v] = dist[u] + 1; q.append(v)
    sol = dist.get(level["goal"], -1)
    loops = len(level["corridors"]) - (n - 1)
    if sol < 3:
        errs.append(f"goal is only {sol} rooms from the start; the maze is over too soon")
    if not (1.5 <= branch <= 2.6):
        errs.append(f"branch factor {branch:.2f} is outside the maze band 1.5-2.6")
    if loops < 0 or loops > 2:
        errs.append(f"{loops} loops; the plan allows 0-2")
    if leaves < 1:
        errs.append("no dead end to explore")
    for item in level.get("content", []):
        if item["kind"] == "crawler":
            patrol = item.get("patrol") or [item["room"]]
            if len(patrol) < 2:
                errs.append("crawler has one beat, so it never moves")
            if len(set(patrol)) != 1 or (patrol and patrol[0] != item["room"]):
                errs.append(f"crawler patrol {patrol} leaves room {item['room']}; "
                            "it has no pathfinding and would walk through a wall")
            for room in patrol:
                if room not in level["rooms_by_id"]:
                    errs.append(f"crawler patrol names missing room {room}")
    print(f"{name:32s} rooms={n:2d} edges={len(level['corridors']):2d} loops={loops} "
          f"branch={branch:.2f} deadEnd={de:.2f} junc={junc:.2f} sol={sol}")
    return errs

def main():
    failures = 0
    paths = sorted(glob.glob("Assets/Data/Levels/Level*_*.json"))
    if not paths:
        print("no JSONs found; run Tools/room_forge.py first")
        return 1
    for p in paths:
        level = load(p)
        errs = check(os.path.basename(p)[:-5], level)
        if errs:
            failures += 1
            print("  FAIL")
            for e in errs:
                print("    -", e)
    print("FAILURES:", failures)
    return 1 if failures else 0

if __name__ == "__main__":
    sys.exit(main())
