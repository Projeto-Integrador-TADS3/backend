"""Trava de edição de proposta: uma pessoa edita por vez e as demais veem quem está editando."""
import os
import json, sys, time, threading, urllib.request, urllib.error

B = os.environ.get("E2E_API", "http://localhost:5099")
LEASE = int(os.environ.get("E2E_LOCK_LEASE", "5"))
fails = []


def call(method, path, body=None, token=None, expect=None):
    req = urllib.request.Request(B + path, method=method)
    req.add_header("Content-Type", "application/json")
    if token:
        req.add_header("Authorization", "Bearer " + token)
    data = json.dumps(body).encode() if body is not None else None
    try:
        with urllib.request.urlopen(req, data) as r:
            status, content = r.status, r.read()
    except urllib.error.HTTPError as e:
        status, content = e.code, e.read()
    try:
        payload = json.loads(content) if content else None
    except ValueError:
        payload = content[:200]
    if expect is not None and status != expect:
        fails.append(f"{method} {path}: esperado {expect}, veio {status} {str(payload)[:160]}")
        print(f"FAIL {method} {path}: esperado {expect}, veio {status} {str(payload)[:160]}")
    return status, payload


def check(cond, msg):
    print(("OK   " if cond else "FAIL ") + msg)
    if not cond:
        fails.append(msg)


def login(email):
    return call("POST", "/api/auth/login", {"email": email, "password": "Password123!"}, expect=200)[1]["token"]


ADM = login("admin@t.com")
call("POST", "/api/auth/register", {"name": "Comercial Dois", "email": "comercial2@t.com", "cpf": "11122233344", "password": "Password123!",
                                    "confirmPassword": "Password123!", "role": "Comercial"}, token=ADM, expect=201)
COM, COM2, ENG = login("comercial@t.com"), login("comercial2@t.com"), login("engenheiro@t.com")

_, man = call("POST", "/api/manufacturers", {"name": "Fab"}, token=COM, expect=201)
_, ca = call("POST", "/api/criticalanalyses", {"title": "CA", "content": "c", "engineerHours": 8, "technicianHours": 4}, token=COM, expect=201)
_, eq = call("POST", "/api/equipment", {"name": "Eq", "manufacturerId": man["id"], "model": "M", "requirement": "R", "criticalAnalysisId": ca["id"],
                                        "isActive": True, "technologies": [{"name": "Wi-Fi"}]}, token=COM, expect=201)
_, sv = call("POST", "/api/services", {"equipmentId": eq["id"], "description": "S", "price": 100, "deadlineDays": 5, "type": 1,
                                       "roleHours": [{"role": "Engenheiro", "hours": 2, "hourlyRate": 30}]}, token=COM, expect=201)
_, cl = call("POST", "/api/clients", {"name": "Cliente", "cnpj": "44.444.444/0001-44", "contacts": [{"name": "Ana", "email": "a@x.com", "phone": "1"}]},
             token=COM, expect=201)
item = {"equipmentId": eq["id"], "technologyId": eq["technologies"][0]["id"], "equipmentQuantity": 1, "sampleQuantity": 0, "serviceIds": [sv["id"]]}
_, p = call("POST", "/api/proposals", {"clientId": cl["id"], "items": [item]}, token=COM, expect=201)
pid = p["id"]
check(p.get("editLock") is None, "proposta nova sem trava")

# revisar exige a trava
call("POST", f"/api/proposals/{pid}/revisions", {"items": [item]}, token=COM, expect=409)
call("POST", f"/api/proposals/{pid}/lock", {}, token=ENG, expect=403)

_, lk = call("POST", f"/api/proposals/{pid}/lock", {}, token=COM, expect=200)
check(lk["isMine"] and lk["userName"] == "Comercial Teste" and lk["leaseSeconds"] == LEASE, "trava: comercial assume a edição")

st, other = call("POST", f"/api/proposals/{pid}/lock", {}, token=COM2, expect=409)
check(other["lock"]["userName"] == "Comercial Teste" and not other["lock"]["isMine"] and "Comercial Teste" in other["message"],
      f"trava: segundo comercial vê quem está editando ({other.get('message')})")

_, seen = call("GET", f"/api/proposals/{pid}", token=COM2, expect=200)
check(seen["editLock"]["userName"] == "Comercial Teste" and not seen["editLock"]["isMine"], "detalhe: outros veem quem está editando")
_, mine = call("GET", f"/api/proposals/{pid}", token=COM, expect=200)
check(mine["editLock"]["isMine"], "detalhe: quem edita vê que a trava é dele")
_, lst = call("GET", "/api/proposals/list?pageSize=50", token=ENG, expect=200)
row = next(i for i in lst["items"] if i["id"] == pid)
check(row["editingByUserName"] == "Comercial Teste", "lista: mostra quem está editando")

# ninguém mais mexe enquanto a trava está ativa
call("POST", f"/api/proposals/{pid}/revisions", {"items": [item]}, token=COM2, expect=409)
call("POST", f"/api/proposals/{pid}/approve", {}, token=COM2, expect=409)
call("POST", f"/api/proposals/{pid}/reject", {}, token=COM2, expect=409)
call("PUT", f"/api/proposals/{pid}/stage", {"stage": 1}, token=ENG, expect=409)
call("DELETE", f"/api/proposals/{pid}", token=COM2, expect=409)
_, link = call("POST", f"/api/proposals/{pid}/share-link", token=COM2, expect=200)
call("POST", f"/api/public/proposals/{link['token']}/approve", {"decidedBy": "Ana"}, expect=409)
print("OK   trava: revisão, decisão, etapa, exclusão e aceite do cliente bloqueados para os demais")

# renovação mantém o início; soltar a trava de outro não tem efeito
_, renewed = call("POST", f"/api/proposals/{pid}/lock", {}, token=COM, expect=200)
check(renewed["acquiredAt"] == lk["acquiredAt"] and renewed["expiresAt"] >= lk["expiresAt"], "renovação: mantém o horário de início")
call("DELETE", f"/api/proposals/{pid}/lock", token=COM2, expect=204)
_, still = call("GET", f"/api/proposals/{pid}", token=COM2, expect=200)
check(still["editLock"] and still["editLock"]["userName"] == "Comercial Teste", "soltar: só quem edita libera a própria trava")

# só Admin pode assumir a edição de outra pessoa
call("POST", f"/api/proposals/{pid}/lock", {"force": True}, token=COM2, expect=409)
_, taken = call("POST", f"/api/proposals/{pid}/lock", {"force": True}, token=ADM, expect=200)
check(taken["userName"] == "Admin Teste", "admin: assume a edição")
call("POST", f"/api/proposals/{pid}/revisions", {"items": [item]}, token=COM, expect=409)
call("DELETE", f"/api/proposals/{pid}/lock", token=ADM, expect=204)
_, free = call("GET", f"/api/proposals/{pid}", token=COM, expect=200)
check(free.get("editLock") is None, "soltar: trava liberada")

# revisões simultâneas de quem tem a trava: uma passa, as outras dão 409, e a trava é liberada
call("POST", f"/api/proposals/{pid}/lock", {}, token=COM, expect=200)
results = []
def revise():
    results.append(call("POST", f"/api/proposals/{pid}/revisions", {"revisionReason": "x", "items": [dict(item, equipmentQuantity=2)]}, token=COM)[0])
threads = [threading.Thread(target=revise) for _ in range(3)]
[t.start() for t in threads]
[t.join() for t in threads]
check(results.count(201) == 1 and all(r in (400, 409) for r in results if r != 201),
      f"concorrência: uma revisão criada e as outras recusadas ({sorted(results)})")
_, revs = call("GET", f"/api/proposals/{pid}/revisions", token=COM, expect=200)
current = next(r for r in revs if r["isCurrentRevision"])
_, cur = call("GET", f"/api/proposals/{current['id']}", token=COM2, expect=200)
check(cur.get("editLock") is None and cur["revision"] == 1, "revisão salva libera a trava")
call("POST", f"/api/proposals/{pid}/lock", {}, token=COM, expect=400)

# trava expira se a pessoa some sem liberar
call("POST", f"/api/proposals/{current['id']}/lock", {}, token=COM2, expect=200)
call("POST", f"/api/proposals/{current['id']}/lock", {}, token=COM, expect=409)
time.sleep(LEASE + 1)
_, after = call("GET", f"/api/proposals/{current['id']}", token=COM, expect=200)
check(after.get("editLock") is None, "expiração: trava some sem renovação")
_, again = call("POST", f"/api/proposals/{current['id']}/lock", {}, token=COM, expect=200)
check(again["userName"] == "Comercial Teste", "expiração: outra pessoa assume")
call("POST", f"/api/proposals/{current['id']}/revisions", {"items": [item]}, token=COM2, expect=409)

# a própria trava não impede quem edita de decidir; proposta aprovada não pode ser travada
call("POST", f"/api/proposals/{current['id']}/approve", {}, token=COM, expect=200)
call("DELETE", f"/api/proposals/{current['id']}/lock", token=COM, expect=204)
call("POST", f"/api/proposals/{current['id']}/lock", {}, token=COM2, expect=400)

if fails:
    print(f"\n{len(fails)} falha(s)")
    sys.exit(1)
print("\nTrava de edição: tudo certo.")
