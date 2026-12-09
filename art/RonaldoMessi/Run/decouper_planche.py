# -*- coding: utf-8 -*-
"""
Découpe la planche de course de Ronaldo (2 lignes de 4 images) en Ronaldo_Run1..8.png.

1. Fond transparent par remplissage depuis les bords : un pixel est « fond » s'il est presque blanc
   (R, G et B > 225) ou peu opaque (alpha < 200) et relié au bord de la planche.
2. Les trous fermés presque transparents (alpha < 120) le deviennent aussi ; le reste devient opaque (alpha 255),
   comme les poses du jeu.
3. Découpe ligne par ligne (lignes vides), puis image par image (colonnes vides), recadrage sur la bbox.

Lancement (Python de Blender : numpy et OpenImageIO y sont fournis), depuis la racine du dépôt :
  "C:\\Program Files\\Blender Foundation\\Blender 5.3\\5.3\\python\\bin\\python.exe" -I art/RonaldoMessi/Run/decouper_planche.py
"""
import os
from collections import deque

import numpy as np
import OpenImageIO as oiio

HERE = os.path.dirname(os.path.abspath(__file__))
SHEET = os.path.join(HERE, "Ronaldo_Run_Sheet.png")
MARGIN = 2          # pixels transparents gardés autour de la silhouette
MIN_GAP = 6         # largeur minimale d'un espace vide entre deux images


def load_rgba(path):
    a = oiio.ImageBuf(path).get_pixels(oiio.UINT8)
    if a.shape[2] == 3:
        a = np.concatenate([a, np.full(a.shape[:2] + (1,), 255, np.uint8)], axis=2)
    return a.copy()


def flood_background(a):
    h, w = a.shape[:2]
    cand = ((a[..., :3] > 225).all(-1)) | (a[..., 3] < 200)
    bg = np.zeros((h, w), bool)
    q = deque()
    for y in range(h):
        for x in (0, w - 1):
            if cand[y, x] and not bg[y, x]:
                bg[y, x] = True
                q.append((y, x))
    for x in range(w):
        for y in (0, h - 1):
            if cand[y, x] and not bg[y, x]:
                bg[y, x] = True
                q.append((y, x))
    while q:
        y, x = q.popleft()
        for ny, nx in ((y - 1, x), (y + 1, x), (y, x - 1), (y, x + 1)):
            if 0 <= ny < h and 0 <= nx < w and cand[ny, nx] and not bg[ny, nx]:
                bg[ny, nx] = True
                q.append((ny, nx))
    return bg


def runs(filled, min_gap):
    """Intervalles [début, fin) de True séparés par au moins min_gap False."""
    out, start, gap = [], None, 0
    for i, v in enumerate(filled):
        if v:
            if start is None:
                start = i
            gap = 0
            end = i + 1
        elif start is not None:
            gap += 1
            if gap >= min_gap:
                out.append((start, end))
                start = None
    if start is not None:
        out.append((start, end))
    return out


def main():
    a = load_rgba(SHEET)
    bg = flood_background(a)
    # Trous fermés (entre un bras et le buste) : déjà presque transparents dans la planche.
    bg |= a[..., 3] < 120
    fg = ~bg
    a[..., 3] = np.where(fg, 255, 0)
    a[bg, :3] = 0
    # Les petits îlots isolés (poussière) ne comptent pas dans les découpes.
    rows = [r for r in runs(fg.sum(1) > 0, MIN_GAP) if r[1] - r[0] > 40]
    n = 0
    for y0, y1 in rows:
        band = fg[y0:y1]
        cols = [c for c in runs(band.sum(0) > 0, MIN_GAP) if c[1] - c[0] > 40]
        for x0, x1 in cols:
            m = band[:, x0:x1]
            ys, xs = np.nonzero(m)
            by0, by1 = y0 + ys.min(), y0 + ys.max() + 1
            bx0, bx1 = x0 + xs.min(), x0 + xs.max() + 1
            crop = np.zeros((by1 - by0 + 2 * MARGIN, bx1 - bx0 + 2 * MARGIN, 4), np.uint8)
            crop[MARGIN:-MARGIN, MARGIN:-MARGIN] = a[by0:by1, bx0:bx1]
            n += 1
            path = os.path.join(HERE, "Ronaldo_Run%d.png" % n)
            buf = oiio.ImageBuf(oiio.ImageSpec(crop.shape[1], crop.shape[0], 4, oiio.UINT8))
            buf.set_pixels(oiio.ROI(), crop)
            buf.write(path)
            print("Ronaldo_Run%d.png" % n, crop.shape[1], "x", crop.shape[0])
    if n != 8:
        raise SystemExit("ATTENTION : %d images trouvées au lieu de 8" % n)


if __name__ == "__main__":
    main()
