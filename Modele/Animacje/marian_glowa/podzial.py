"""Loop subdivision as a sparse operator. Everything on the face is S @ control points."""

import numpy as np
from scipy.sparse import coo_matrix, identity, vstack
from scipy.sparse.linalg import spsolve, splu


def edges_of(tri):
    e = np.sort(np.concatenate([tri[:, [0, 1]], tri[:, [1, 2]], tri[:, [2, 0]]]), 1)
    u, inv, ct = np.unique(e, axis=0, return_inverse=True, return_counts=True)
    return u, inv.ravel().reshape(3, -1).T, ct


def loop(tri, n):
    e, te, ct = edges_of(tri)
    m = len(e)
    assert ct.max() == 2, ct.max()
    opp = np.zeros((m, 2), int) - 1
    for k in range(3):
        for t, (a, o) in enumerate(zip(te[:, k], tri[:, (k + 2) % 3])):
            opp[a, 0 if opp[a, 0] < 0 else 1] = o
    b = ct == 1
    R = []
    C = []
    V = []

    def put(r, c, v):
        R.append(np.asarray(r).ravel())
        C.append(np.asarray(c).ravel())
        V.append(np.broadcast_to(v, np.shape(r)).ravel().astype(float))

    i = np.nonzero(~b)[0]
    put(n + i, e[i, 0], 0.375)
    put(n + i, e[i, 1], 0.375)
    put(n + i, opp[i, 0], 0.125)
    put(n + i, opp[i, 1], 0.125)
    j = np.nonzero(b)[0]
    put(n + j, e[j, 0], 0.5)
    put(n + j, e[j, 1], 0.5)
    val = np.bincount(e.ravel(), minlength=n)
    onb = np.zeros(n, bool)
    onb[e[b].ravel()] = True
    beta = np.where(val == 3, 3 / 16, 3 / (8 * np.maximum(val, 1)))
    q = np.nonzero(~onb)[0]
    put(q, q, 0)
    V[-1] = 1 - val[q] * beta[q]
    f = ~onb[e[:, 0]]
    put(e[f, 0], e[f, 1], 0)
    V[-1] = beta[e[f, 0]]
    f = ~onb[e[:, 1]]
    put(e[f, 1], e[f, 0], 0)
    V[-1] = beta[e[f, 1]]
    q = np.nonzero(onb)[0]
    put(q, q, 0.75)
    put(e[j, 0], e[j, 1], 0.125)
    put(e[j, 1], e[j, 0], 0.125)
    S = coo_matrix((np.concatenate(V), (np.concatenate(R), np.concatenate(C))), shape=(n + m, n)).tocsr()
    a, b2, c = tri.T
    ab, bc, ca = te[:, 0] + n, te[:, 1] + n, te[:, 2] + n
    return S, np.concatenate([np.stack(x, 1) for x in ((a, ab, ca), (ab, b2, bc), (ca, bc, c), (ab, bc, ca))])


def levels(tri, n, k):
    S = identity(n, format="csr")
    for _ in range(k):
        s, tri = loop(tri, S.shape[0])
        S = s @ S
    return S, tri


def laplace(tri, n):
    e, _, ct = edges_of(tri)
    d = np.bincount(e.ravel(), minlength=n)
    L = coo_matrix(
        (np.r_[np.ones(len(e)), np.ones(len(e))], (np.r_[e[:, 0], e[:, 1]], np.r_[e[:, 1], e[:, 0]])), shape=(n, n)
    ).tocsr()
    D = coo_matrix((1 / d, (range(n), range(n))), shape=(n, n))
    return identity(n, format="csr") - D @ L


def fit(S, tri, target, smooth=0.02, weight=None):
    """Control points whose subdivided surface passes near the landmarks without copying their noise."""
    n = S.shape[1]
    A = S[:n]
    W = coo_matrix((np.ones(n) if weight is None else weight, (range(n), range(n))), shape=(n, n)).tocsr()
    L = laplace(tri, n)
    LL = L @ L
    M = (A.T @ W @ A + smooth * (LL.T @ LL)).tocsc()
    return splu(M).solve(A.T @ W @ target)


def loops_of(tri):
    e, _, ct = edges_of(tri)
    b = e[ct == 1]
    adj = {}
    for x, y in b:
        adj.setdefault(x, []).append(y)
        adj.setdefault(y, []).append(x)
    out = []
    seen = set()
    for s in adj:
        if s in seen:
            continue
        r = [s]
        seen.add(s)
        p = None
        c = s
        while True:
            nx = [w for w in adj[c] if w != p and w not in seen]
            if not nx:
                break
            p, c = c, nx[0]
            r.append(c)
            seen.add(c)
        out.append(r)
    return sorted(out, key=len)
