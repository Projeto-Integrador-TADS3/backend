"""Testes de segurança contra a API de teste (banco vazio). Também cria os usuários de teste."""
import os
import json, sys, urllib.request, urllib.error

B = os.environ.get("E2E_API", "http://localhost:5099")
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
        print(f"FAIL {method} {path}: esperado {expect}, veio {status}")
    return status, payload


def check(cond, msg):
    print(("OK   " if cond else "FAIL ") + msg)
    if not cond:
        fails.append(msg)


def keys(node):
    out = set()
    if isinstance(node, dict):
        for k, v in node.items():
            out.add(k.lower())
            out |= keys(v)
    elif isinstance(node, list):
        for v in node:
            out |= keys(v)
    return out


def user(name, email, cpf, role):
    return {"name": name, "email": email, "cpf": cpf, "password": "Password123!", "confirmPassword": "Password123!", "role": role}


# ---- cadastro: bootstrap e restrição
call("POST", "/api/auth/register", user("Eng Primeiro", "x@t.com", "99988877766", "Engenheiro"), expect=400)
call("POST", "/api/auth/register", user("Admin Teste", "admin@t.com", "11122233341", "Admin"), expect=201)
call("POST", "/api/auth/register", user("Intruso", "intruso@t.com", "11122233349", "Admin"), expect=401)
_, a = call("POST", "/api/auth/login", {"email": "admin@t.com", "password": "Password123!"}, expect=200)
ADM = a["token"]
call("POST", "/api/auth/register", user("Comercial Teste", "comercial@t.com", "11122233342", "Comercial"), token=ADM, expect=201)
call("POST", "/api/auth/register", user("Engenheiro Teste", "engenheiro@t.com", "11122233343", "Engenheiro"), token=ADM, expect=201)
_, c = call("POST", "/api/auth/login", {"email": "comercial@t.com", "password": "Password123!"}, expect=200)
_, e = call("POST", "/api/auth/login", {"email": "engenheiro@t.com", "password": "Password123!"}, expect=200)
COM, ENG = c["token"], e["token"]
eng_id = e["user"]["id"]
call("POST", "/api/auth/register", user("Outro", "outro@t.com", "11122233348", "Admin"), token=ENG, expect=403)
call("POST", "/api/auth/register", user("Outro", "outro@t.com", "11122233348", "Admin"), token=COM, expect=403)
print("OK   cadastro: bootstrap só Admin; depois só Admin cadastra")

# ---- usuários
call("PUT", f"/api/users/{eng_id}", {"name": "Eng", "email": "engenheiro@t.com", "cpf": "11122233343", "role": "Admin"}, token=ENG, expect=403)
_, us = call("GET", "/api/users", token=ENG, expect=200)
check(all(u["cpf"] == "" for u in us), "usuários: engenheiro não vê CPF de ninguém")
_, us = call("GET", "/api/users", token=ADM, expect=200)
check(all(u["cpf"] for u in us), "usuários: admin vê CPF")
adm_id = [u for u in us if u["role"] == "Admin"][0]["id"]
call("GET", f"/api/users/{adm_id}", token=ENG, expect=403)
call("GET", f"/api/users/{eng_id}", token=ENG, expect=200)
call("PUT", f"/api/users/{adm_id}", {"name": "Admin Teste", "email": "admin@t.com", "cpf": "11122233341", "role": "Comercial"}, token=ADM, expect=400)
print("OK   usuários: só Admin edita; último Admin não perde o papel")

# ---- anônimo bloqueado
for path in ["/api/proposals", "/api/services", "/api/equipment", "/api/clients", "/api/criticalanalyses",
             "/api/dashboard/summary", "/api/versions?entityName=Service&entityId=00000000-0000-0000-0000-000000000001"]:
    call("GET", path, expect=401)
call("GET", "/api/health/check", expect=200)
print("OK   anônimo: endpoints de dados exigem login (health continua aberto)")

# ---- catálogo + proposta
_, man = call("POST", "/api/manufacturers", {"name": "Fab"}, token=COM, expect=201)
_, ca = call("POST", "/api/criticalanalyses", {"title": "CA", "content": "c", "engineerHours": 8, "technicianHours": 4}, token=COM, expect=201)
_, eq = call("POST", "/api/equipment", {"name": "Eq", "manufacturerId": man["id"], "model": "M", "requirement": "R", "criticalAnalysisId": ca["id"],
                                        "isActive": True, "technologies": [{"name": "Wi-Fi"}]}, token=COM, expect=201)
_, sv = call("POST", "/api/services", {"equipmentId": eq["id"], "description": "S", "price": 100, "deadlineDays": 5, "type": 1,
                                       "roleHours": [{"role": "Engenheiro", "hours": 2, "hourlyRate": 30}]}, token=COM, expect=201)
_, cl = call("POST", "/api/clients", {"name": "Cliente", "cnpj": "33.333.333/0001-33",
                                      "contacts": [{"name": "Ana", "email": "a@x.com", "phone": "1"}, {"name": "Bia", "email": "b@x.com", "phone": "2"}]},
             token=COM, expect=201)
item = {"equipmentId": eq["id"], "technologyId": eq["technologies"][0]["id"], "equipmentQuantity": 3, "sampleQuantity": 1, "serviceIds": [sv["id"]]}
_, p = call("POST", "/api/proposals", {"clientId": cl["id"], "items": [item]}, token=COM, expect=201)

# ---- erros: formato único { message } também para dados inválidos
_, bad_body = call("POST", "/api/proposals", {"clientId": "nao-e-guid", "items": []}, token=COM, expect=400)
check(isinstance(bad_body, dict) and bad_body.get("message") == 'Dados inválidos no campo "clientId".'
      and bad_body.get("errors") == {"clientId": ["Valor inválido."]},
      f"erros: validação devolve message + errors ({str(bad_body)[:120]})")
_, nf = call("GET", "/api/proposals/00000000-0000-0000-0000-000000000001", token=COM, expect=404)
check(nf == {"message": "Proposta não encontrada"} or (isinstance(nf, dict) and nf.get("message") == "Proposta não encontrada"), "erros: 404 com message")

# ---- preço: lista de permissão
_, se = call("GET", f"/api/services/{sv['id']}", token=ENG, expect=200)
check("price" not in keys(se) and "hourlyrate" not in keys(se), "preço: engenheiro sem preço no serviço")
_, sc = call("GET", f"/api/services/{sv['id']}", token=COM, expect=200)
check(sc["price"] == 100, "preço: comercial vê preço")

# ---- aprovação: só equipe ou link
call("POST", f"/api/proposals/{p['id']}/approve", {"clientId": cl["id"]}, expect=401)
call("POST", f"/api/proposals/{p['id']}/approve", {}, token=ENG, expect=403)
call("POST", f"/api/proposals/{p['id']}/share-link", token=ENG, expect=403)
_, link = call("POST", f"/api/proposals/{p['id']}/share-link", token=COM, expect=200)
tok = link["token"]
_, pub = call("GET", f"/api/public/proposals/{tok}", expect=200)
check(pub["totalPrice"] == 300 and pub["canDecide"], "link: cliente vê o total da proposta e pode decidir")
leaked = keys(pub) & {"hourlyrate", "baseprice", "baseprice", "financialpriceattime", "commercialpriceattime", "commercialweightattime",
                      "rolehours", "engineerhours", "technicianhours", "criticalanalysiscontent", "basepriceattime"}
check(not leaked, f"link: sem composição interna de custo {leaked}")
bad = tok[:-2] + ("AA" if not tok.endswith("AA") else "BB")
call("GET", f"/api/public/proposals/{bad}", expect=404)
call("GET", "/api/public/proposals/nao-e-um-token", expect=404)
print("OK   link: token adulterado ou inválido = 404")

# revisão invalida o link antigo
call("POST", f"/api/proposals/{p['id']}/lock", {}, token=COM, expect=200)
_, rev = call("POST", f"/api/proposals/{p['id']}/revisions", {"revisionReason": "qtd", "items": [dict(item, equipmentQuantity=5)]}, token=COM, expect=201)
_, old = call("GET", f"/api/public/proposals/{tok}", expect=200)
check(not old["isCurrentRevision"] and not old["canDecide"], "link: revisão substituída não aceita resposta")
call("POST", f"/api/public/proposals/{tok}/approve", {"decidedBy": "Ana"}, expect=400)
_, link2 = call("POST", f"/api/proposals/{rev['id']}/share-link", token=COM, expect=200)
_, dec = call("POST", f"/api/public/proposals/{link2['token']}/approve", {"decidedBy": "Ana Souza"}, expect=200)
check(dec["status"] == 2 and not dec["canDecide"], "link: cliente aprova a revisão atual")
call("POST", f"/api/public/proposals/{link2['token']}/reject", {"decidedBy": "Ana"}, expect=400)
_, full = call("GET", f"/api/proposals/{rev['id']}", token=COM, expect=200)
check(any(ev["userName"] == "Cliente (Ana Souza)" for ev in full["events"]), "link: linha do tempo registra quem aprovou")

# ---- clientes/contatos
call("PUT", f"/api/clients/{cl['id']}", {"name": "X", "cnpj": "33.333.333/0001-33", "contacts": []}, token=ENG, expect=403)
contact = cl["contacts"][1]
call("DELETE", f"/api/clients/{cl['id']}/contacts/{contact['id']}", token=ENG, expect=403)
_, before = call("GET", f"/api/clients/{cl['id']}", token=COM, expect=200)
call("PUT", f"/api/clients/{cl['id']}/contacts/{contact['id']}", {"name": "Bia Lima", "email": "b@x.com", "phone": "2"}, token=COM, expect=200)
call("DELETE", f"/api/clients/{cl['id']}/contacts/{contact['id']}", token=COM, expect=204)
_, after = call("GET", f"/api/clients/{cl['id']}", token=COM, expect=200)
check(after["version"] == before["version"] + 2, f"contatos: editar e excluir sobem a versão do cliente ({before['version']}→{after['version']})")
_, vers = call("GET", f"/api/versions?entityName=Client&entityId={cl['id']}", token=COM, expect=200)
check(len(vers[0]["snapshot"]["contacts"]) == 1 and len(vers[1]["snapshot"]["contacts"]) == 2, "contatos: foto da versão com todos os contatos")
call("DELETE", f"/api/clients/{cl['id']}/contacts/{cl['contacts'][0]['id']}", token=COM, expect=400)
_, c2 = call("POST", f"/api/clients/{cl['id']}/contacts", {"name": "Caio", "email": "c@x.com", "phone": "3"}, token=COM, expect=200)
_, vers = call("GET", f"/api/versions?entityName=Client&entityId={cl['id']}", token=COM, expect=200)
check(len(vers[0]["snapshot"]["contacts"]) == 2, "contatos: criar contato grava foto completa")

# ---- SignalR exige login
call("POST", "/hubs/proposals/negotiate?negotiateVersion=1", expect=401)
st, _ = call("POST", f"/hubs/proposals/negotiate?negotiateVersion=1&access_token={ENG}")
check(st == 200, "SignalR: autenticado conecta")

print("\n%d falha(s)" % len(fails))
for f in fails:
    print(" -", f)
sys.exit(1 if fails else 0)
