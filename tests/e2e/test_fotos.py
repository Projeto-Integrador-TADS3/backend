"""Fotos de equipamento com armazenamento local: envio, URL assinada, validações e exclusão."""
import os
import json, re, struct, sys, time, uuid, urllib.parse, urllib.request, urllib.error, zlib

B = os.environ.get("E2E_API", "http://localhost:5099")
fails = []


def call(method, path, body=None, token=None, expect=None, raw=False):
    req = urllib.request.Request(B + path, method=method)
    if token:
        req.add_header("Authorization", "Bearer " + token)
    data = None
    if body is not None:
        req.add_header("Content-Type", "application/json")
        data = json.dumps(body).encode()
    try:
        with urllib.request.urlopen(req, data) as r:
            status, content, headers = r.status, r.read(), r.headers
    except urllib.error.HTTPError as e:
        status, content, headers = e.code, e.read(), e.headers
    payload = content
    if not raw:
        try:
            payload = json.loads(content) if content else None
        except ValueError:
            payload = content[:200]
    if expect is not None and status != expect:
        fails.append(f"{method} {path}: esperado {expect}, veio {status} {str(payload)[:160]}")
        print(f"FAIL {method} {path}: esperado {expect}, veio {status} {str(payload)[:160]}")
    return (status, payload, headers) if raw else (status, payload)


def check(cond, msg):
    print(("OK   " if cond else "FAIL ") + msg)
    if not cond:
        fails.append(msg)


def png(color=(200, 30, 30), size=8):
    row = b"\x00" + bytes(color) * size
    raw = zlib.compress(row * size)

    def chunk(kind, data):
        body = kind + data
        return struct.pack(">I", len(data)) + body + struct.pack(">I", zlib.crc32(body) & 0xFFFFFFFF)

    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", size, size, 8, 2, 0, 0, 0))
            + chunk(b"IDAT", raw) + chunk(b"IEND", b""))


def upload(eq, token, content, mime="image/png", name="foto.png", primary=False):
    boundary = "----e2e" + uuid.uuid4().hex
    parts = [f'--{boundary}\r\nContent-Disposition: form-data; name="file"; filename="{name}"\r\nContent-Type: {mime}\r\n\r\n'.encode(),
             content, f'\r\n--{boundary}\r\nContent-Disposition: form-data; name="isPrimary"\r\n\r\n{str(primary).lower()}\r\n--{boundary}--\r\n'.encode()]
    req = urllib.request.Request(B + f"/api/equipment/{eq}/photos", data=b"".join(parts), method="POST")
    req.add_header("Content-Type", f"multipart/form-data; boundary={boundary}")
    if token:
        req.add_header("Authorization", "Bearer " + token)
    try:
        with urllib.request.urlopen(req) as r:
            return r.status, json.loads(r.read())
    except urllib.error.HTTPError as e:
        body = e.read()
        try:
            return e.code, json.loads(body)
        except ValueError:
            return e.code, body[:200]


def fetch(url):
    """GET numa URL absoluta devolvida pela API, trocando o host pelo da bateria (o container não conhece localhost:5099)."""
    parsed = urllib.parse.urlsplit(url)
    return call("GET", parsed.path + ("?" + parsed.query if parsed.query else ""), raw=True)


def login(email):
    return call("POST", "/api/auth/login", {"email": email, "password": "Password123!"}, expect=200)[1]["token"]


COM, ENG = login("comercial@t.com"), login("engenheiro@t.com")

_, man = call("POST", "/api/manufacturers", {"name": "Fab"}, token=COM, expect=201)
_, ca = call("POST", "/api/criticalanalyses", {"title": "CA", "content": "c", "engineerHours": 8, "technicianHours": 4}, token=COM, expect=201)
_, eq = call("POST", "/api/equipment", {"name": "Eq", "manufacturerId": man["id"], "model": "M", "requirement": "R", "criticalAnalysisId": ca["id"],
                                        "isActive": True, "technologies": [{"name": "Wi-Fi"}]}, token=COM, expect=201)
EQ = eq["id"]

# --- envio e leitura
IMG = png()
st, photo = upload(EQ, COM, IMG, primary=True)
check(st == 201 and photo.get("isPrimary") is True, "envio de foto devolve 201 e marca como principal")
url = photo["url"]
check("/api/files/equipment/" + EQ in url and "exp=" in url and "sig=" in url, "URL é assinada e aponta para a API")
st, content, headers = fetch(url)
check(st == 200 and content == IMG, "URL assinada devolve exatamente os bytes enviados, sem token")
check(headers.get("Content-Type") == "image/png" and headers.get("X-Content-Type-Options") == "nosniff", "tipo de conteúdo correto e nosniff")

_, listed = call("GET", f"/api/equipment/{EQ}/photos", token=COM, expect=200)
check(len(listed) == 1 and listed[0]["id"] == photo["id"], "listagem mostra a foto")
_, detail = call("GET", f"/api/equipment/{EQ}", token=ENG, expect=200)
check(len(detail["photos"]) == 1 and "sig=" in detail["photos"][0]["url"], "detalhe do equipamento (engenheiro) traz a URL assinada")
call("GET", f"/api/equipment/{EQ}/photos", expect=401)

# --- assinatura: adulteração, expiração e caminho
path, query = urllib.parse.urlsplit(url).path, urllib.parse.parse_qs(urllib.parse.urlsplit(url).query)
exp, sig = query["exp"][0], query["sig"][0]
check(call("GET", f"{path}?exp={exp}&sig={sig[:-2]}AA", raw=True)[0] == 403, "assinatura adulterada é recusada (403)")
check(call("GET", f"{path}?exp={int(exp) + 3600}&sig={sig}", raw=True)[0] == 403, "validade adulterada é recusada (403)")
check(call("GET", f"{path}?exp={int(time.time()) - 10}&sig={sig}", raw=True)[0] == 403, "link vencido é recusado (403)")
check(call("GET", path, raw=True)[0] == 403, "sem assinatura é recusado (403)")
other = path.rsplit("/", 1)[0] + "/" + uuid.uuid4().hex + ".png"
check(call("GET", f"{other}?exp={exp}&sig={sig}", raw=True)[0] == 403, "assinatura de um arquivo não vale para outro")
for evil in ("/api/files/../appsettings.json", "/api/files/%2e%2e/appsettings.json", "/api/files/equipment/..%2f..%2fappsettings.json"):
    s = call("GET", f"{evil}?exp={exp}&sig={sig}", raw=True)[0]
    check(s != 200, f"travessia de pasta não serve arquivo ({evil} -> {s})")

# --- validações do envio
st, err = upload(EQ, COM, b"GIF89a", mime="image/gif", name="a.gif")
check(st == 400, "formato fora de JPG/PNG/WEBP é recusado")
st, _ = upload(EQ, COM, b"", name="vazio.png")
check(st == 400, "arquivo vazio é recusado")
st, _ = upload(str(uuid.uuid4()), COM, IMG)
check(st == 404, "equipamento inexistente devolve 404")
st, _ = upload(EQ, None, IMG)
check(st == 401, "envio sem login devolve 401")

# --- principal, ordem, limite
photos = [photo]
for i in range(4):
    st, p = upload(EQ, COM, png((i * 40, 90, 200)))
    check(st == 201 and p["isPrimary"] is False, f"foto {i + 2} enviada")
    photos.append(p)
st, _ = upload(EQ, COM, IMG)
check(st == 409, "sexta foto é recusada (máximo de 5)")
_, promoted = call("PATCH", f"/api/equipment/{EQ}/photos/{photos[2]['id']}/promote", token=COM, expect=200)
check(promoted["isPrimary"] is True, "promover uma foto a principal")
_, listed = call("GET", f"/api/equipment/{EQ}/photos", token=COM, expect=200)
check(sum(1 for p in listed if p["isPrimary"]) == 1, "só uma foto principal por equipamento")
call("PATCH", f"/api/equipment/{EQ}/photos/{photos[1]['id']}/reorder", {"order": 100}, token=COM, expect=400)
_, reordered = call("PATCH", f"/api/equipment/{EQ}/photos/{photos[1]['id']}/reorder", {"order": 7}, token=COM, expect=200)
check(reordered["order"] == 7, "reordenar uma foto")

# --- exclusão: some da lista e o arquivo deixa de ser servido
victim = photos[3]
_, listed = call("GET", f"/api/equipment/{EQ}/photos", token=COM, expect=200)
victim_url = next(p["url"] for p in listed if p["id"] == victim["id"])
check(fetch(victim_url)[0] == 200, "foto existe antes de excluir")
call("DELETE", f"/api/equipment/{EQ}/photos/{victim['id']}", token=COM, expect=204)
check(fetch(victim_url)[0] == 404, "arquivo excluído deixa de ser servido (404)")
_, listed = call("GET", f"/api/equipment/{EQ}/photos", token=COM, expect=200)
check(all(p["id"] != victim["id"] for p in listed) and len(listed) == 4, "foto excluída sai da listagem")
call("DELETE", f"/api/equipment/{EQ}/photos/{victim['id']}", token=COM, expect=404)
st, _ = upload(EQ, COM, png((1, 2, 3)))
check(st == 201, "excluir libera vaga para nova foto")

print()
if fails:
    print(f"{len(fails)} FALHA(S)")
    sys.exit(1)
print("Todas as verificações de fotos passaram.")
