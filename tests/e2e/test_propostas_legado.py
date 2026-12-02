import os
import json, sys, urllib.request, urllib.error

B = os.environ.get("E2E_API", "http://localhost:5099")
EQ1 = "44444444-4444-4444-4444-444444444441"
EQ2 = "44444444-4444-4444-4444-444444444442"
S1, S2, S3 = ("55555555-5555-5555-5555-55555555555%d" % i for i in (1, 2, 3))
CA = "33333333-3333-3333-3333-333333333333"
CLIENT = "77777777-7777-7777-7777-777777777777"
LEGACY = "99999999-9999-9999-9999-999999999999"
fails = []


def call(method, path, body=None, token=None, expect=None):
    req = urllib.request.Request(B + path, method=method)
    req.add_header("Content-Type", "application/json")
    if token:
        req.add_header("Authorization", "Bearer " + token)
    data = json.dumps(body).encode() if body is not None else None
    try:
        with urllib.request.urlopen(req, data) as r:
            status, raw = r.status, r.read()
    except urllib.error.HTTPError as e:
        status, raw = e.code, e.read()
    payload = json.loads(raw) if raw else None
    if expect is not None and status != expect:
        fails.append(f"{method} {path}: expected {expect}, got {status} {payload}")
    return status, payload


def check(cond, msg):
    print(("OK   " if cond else "FAIL ") + msg)
    if not cond:
        fails.append(msg)


MONEY = ("price", "total", "subtotal", "rate", "revenue", "weight", "spent", "value")
QTY_OK = ("fromvalue", "tovalue", "approvalrate", "monthlyrevenue", "totalequipmentquantity", "totalsamplequantity", "totalproposals", "totalclients",
          "totalservices", "totalequipments")


def money_keys(node, path=""):
    found = []
    if isinstance(node, dict):
        for k, v in node.items():
            lk = k.lower()
            if any(m in lk for m in MONEY) and lk not in QTY_OK:
                found.append(path + "." + k)
            found += money_keys(v, path + "." + k)
    elif isinstance(node, list):
        for i, v in enumerate(node):
            found += money_keys(v, f"{path}[{i}]")
    return found


_, c = call("POST", "/api/auth/login", {"email": "comercial@t.com", "password": "Password123!"}, expect=200)
_, e = call("POST", "/api/auth/login", {"email": "engenheiro@t.com", "password": "Password123!"}, expect=200)
COM, ENG = c["token"], e["token"]

# 1. Proposta legada migrada
_, p = call("GET", f"/api/proposals/{LEGACY}", token=COM, expect=200)
check(p["totalPrice"] == 350 and len(p["items"]) == 2, "legada: total 350 e 2 itens")
check(p["displayCode"] == "v2026-0001-serv-crv Rev.00", "legada: displayCode Rev.00")
check(p["finalPrice"] == 350 and p["discountAmount"] == 0 and p["internalValue"] + p["subcontractedValue"] == 350,
      "legada: migração preenche valor final, interno e subcontratado")
check(p["requestedAt"] is None and p["responseDays"] is None and p["deliverables"] == [] and p["paymentTermsText"] == "",
      "legada: campos novos vazios sem inventar dados")
rf = [s for i in p["items"] for s in i["services"] if s["description"] == "Ensaio RF"][0]
check(rf["roleHours"][0]["hours"] == 2.5 and rf["roleHours"][0]["hourlyRate"] == 20, "legada: horas por cargo congeladas")
_, pe = call("GET", f"/api/proposals/{LEGACY}", token=ENG, expect=200)
check(money_keys(pe) == [], f"engenheiro: proposta sem chaves de valor {money_keys(pe)}")

_, adm = call("POST", "/api/auth/login", {"email": "admin@t.com", "password": "Password123!"}, expect=200)
ADM = adm["token"]

# 2. Equipamento migrado: tipo, acreditação, modelo do fabricante e tecnologias do catálogo
_, eq = call("GET", f"/api/equipment/{EQ1}", token=COM, expect=200)
principal = eq["technologies"][0]
check(eq["type"] == 1 and eq["isAccredited"] is False and eq["manufacturerModelId"] and principal["technologyId"],
      "migração: equipamento vira Ensaio, não acreditado, com modelo do fabricante e tecnologia do catálogo")
check("requirement" not in eq and "criticalAnalysisId" not in eq and "scope" not in eq, "migração: sem requisito, escopo geral e análise crítica")
body = {"name": eq["name"], "manufacturerId": eq["manufacturerId"], "model": eq["model"], "type": 1, "isAccredited": False, "isActive": True,
        "technologies": [{"technologyId": principal["technologyId"], "name": principal["name"], "scope": principal["scope"]},
                         {"name": "LoRa", "scope": "<p>LoRa</p>"}]}
call("PUT", f"/api/equipment/{EQ1}", body, token=COM, expect=403)  # Comercial só visualiza
_, eq = call("PUT", f"/api/equipment/{EQ1}", body, token=ENG, expect=200)
check(len(eq["technologies"]) == 2 and eq["version"] == 2, "equipamento: 2 tecnologias, versão 2")
lora = [t for t in eq["technologies"] if t["name"] == "LoRa"][0]
dup = dict(body, technologies=[{"name": "X"}, {"name": "x"}])
call("PUT", f"/api/equipment/{EQ1}", dup, token=ENG, expect=400)
_, vers = call("GET", f"/api/versions?entityName=Equipment&entityId={EQ1}", token=COM, expect=200)
check([v["version"] for v in vers] == [2, 1] and len(vers[0]["snapshot"]["technologies"]) == 2 and vers[0]["changedByUserName"] == "Engenheiro Teste",
      "versões do equipamento: 2 e 1, com autor")
_, techs = call("GET", "/api/equipment/technologies", token=COM, expect=200)
check({"Principal", "LoRa"} <= {t["name"] for t in techs}, "tecnologia digitada fica salva no catálogo")
_, models = call("GET", f"/api/manufacturers/{eq['manufacturerId']}/models?search=m", token=ENG, expect=200)
check([m["name"] for m in models] == ["M1"], "modelos do fabricante sugeridos pelo nome")

# 3. Análise crítica extinta: as horas ficam no serviço
call("GET", f"/api/criticalanalyses/{CA}", token=COM, expect=404)
_, s1 = call("PUT", f"/api/services/{S1}", {"technologyId": principal["technologyId"], "deadlineDays": 10, "type": 1,
                                            "engineerHours": 8, "technicianHours": 16.5}, token=ENG, expect=200)
check(s1["engineerHours"] == 8 and s1["technicianHours"] == 16.5 and s1["version"] == 2, "serviço: horas operacionais e versão 2")
_, s4 = call("POST", "/api/services", {"equipmentId": EQ1, "technologyId": lora["technologyId"], "price": 100, "deadlineDays": 10, "type": 1},
             token=ADM, expect=201)
S4 = s4["id"]

# 4. Nova proposta com quantidades, mesmo equipamento com outra tecnologia
_, eq2 = call("GET", f"/api/equipment/{EQ2}", token=COM, expect=200)
items = [
    {"equipmentId": EQ1, "technologyId": principal["id"], "equipmentQuantity": 150, "sampleQuantity": 3, "serviceIds": [S1, S2]},
    {"equipmentId": EQ1, "technologyId": lora["id"], "equipmentQuantity": 10, "sampleQuantity": 1, "serviceIds": [S4]},
    {"equipmentId": EQ2, "technologyId": eq2["technologies"][0]["id"], "equipmentQuantity": 1, "sampleQuantity": 0, "serviceIds": [S3]},
]
contact2 = "88888888-8888-8888-8888-888888888882"
_, np = call("POST", "/api/proposals", {"clientId": CLIENT, "contactId": contact2, "notes": "obs", "items": items}, token=COM, expect=201)
check(np["totalPrice"] == 150 * 150 + 10 * 100 + 200, f"nova proposta: total 23700 (veio {np['totalPrice']})")
check(np["items"][0]["subtotal"] == 22500 and np["totalEquipmentQuantity"] == 161 and np["totalSampleQuantity"] == 4, "nova proposta: subtotal e quantidades")
check(np["items"][0]["engineerHours"] == 8 and np["items"][0]["technicianHours"] == 16.5, "nova proposta: horas dos serviços congeladas")
check(np["client"]["contact"]["name"] == "João", "nova proposta: contato escolhido congelado")
call("POST", "/api/proposals", {"clientId": CLIENT, "items": [items[0], items[0]]}, token=COM, expect=400)
call("POST", "/api/proposals", {"clientId": CLIENT, "items": [dict(items[0], serviceIds=[S3])]}, token=COM, expect=400)
call("POST", "/api/proposals", {"clientId": CLIENT, "items": [dict(items[1], serviceIds=[S1])]}, token=COM, expect=400)  # tecnologia diferente
call("POST", "/api/proposals", {"clientId": CLIENT, "items": items}, token=ENG, expect=403)

# 5. Congelamento: muda preço do serviço e o nome do equipamento
call("PUT", f"/api/services/{S1}", {"price": 999, "deadlineDays": 10, "type": 1}, token=COM, expect=200)
call("PUT", f"/api/equipment/{EQ1}", dict(body, name="Medidor Renomeado",
     technologies=[{"technologyId": principal["technologyId"], "name": "Principal"}, {"technologyId": lora["technologyId"], "name": "LoRa"}]),
     token=ENG, expect=200)
_, again = call("GET", f"/api/proposals/{np['id']}", token=COM, expect=200)
check(again["totalPrice"] == 23700 and again["items"][0]["equipmentName"] == "Medidor", "proposta congelada após mudar cadastro")

# 6. Comercial sem preço no corpo não muda nada; prazo é do Engenheiro; engenheiro não vê preço
call("PUT", f"/api/services/{S1}", {"deadlineDays": 12, "type": 2}, token=COM, expect=200)
_, s1 = call("GET", f"/api/services/{S1}", token=COM, expect=200)
check(s1["price"] == 999 and s1["deadlineDays"] == 10 and s1["type"] == 1, "serviço: Comercial não altera prazo nem tipo")
call("PUT", f"/api/services/{S1}", {"technologyId": principal["technologyId"], "deadlineDays": 12, "type": 1, "engineerHours": 8, "technicianHours": 16.5},
     token=ENG, expect=200)
_, s1 = call("GET", f"/api/services/{S1}", token=COM, expect=200)
check(s1["price"] == 999 and s1["deadlineDays"] == 12, "serviço: update do Engenheiro mantém preço")
_, se = call("GET", "/api/services", token=ENG, expect=200)
check(money_keys(se) == [], f"engenheiro: serviços sem valor {money_keys(se)[:3]}")
_, sv = call("GET", f"/api/versions?entityName=Service&entityId={S1}", token=ENG, expect=200)
check(money_keys([v["snapshot"] for v in sv]) == [], "engenheiro: snapshot de versão sem valor")

# 7. Revisões
call("POST", f"/api/proposals/{np['id']}/lock", {}, token=COM, expect=200)
_, rev = call("POST", f"/api/proposals/{np['id']}/revisions", {"revisionReason": "cliente pediu 200", "items": [dict(items[0], equipmentQuantity=200)]}, token=COM, expect=201)
check(rev["revision"] == 1 and rev["displayCode"].endswith("Rev.01") and rev["code"] == np["code"], "revisão: Rev.01 com mesmo código")
check(rev["responseDays"] == np["responseDays"] and rev["requestedAt"] == np["requestedAt"], "revisão: tempo de resposta conta da Rev.00")
check(rev["totalPrice"] == 200 * (999 + 50), f"revisão usa preço atual do cadastro (veio {rev['totalPrice']})")
_, old = call("GET", f"/api/proposals/{np['id']}", token=COM, expect=200)
check(not old["isCurrentRevision"] and old["supersededByProposalId"] == rev["id"] and old["totalPrice"] == 23700, "revisão anterior congelada e substituída")
call("POST", f"/api/proposals/{np['id']}/approve", {"clientId": CLIENT}, token=COM, expect=400)
call("POST", f"/api/proposals/{np['id']}/revisions", {"items": items}, token=COM, expect=400)
_, revs = call("GET", f"/api/proposals/{rev['id']}/revisions", token=ENG, expect=200)
check([r["revision"] for r in revs] == [0, 1] and money_keys(revs) == [], "lista de revisões (engenheiro sem valor)")
_, lst = call("GET", "/api/proposals", token=COM, expect=200)
check(np["id"] not in [x["id"] for x in lst] and rev["id"] in [x["id"] for x in lst], "lista padrão só traz revisão atual")

# 8. Etapa / status e linha do tempo
call("PUT", f"/api/proposals/{rev['id']}/stage", {"stage": 3}, token=ENG, expect=400)  # execução só depois de aprovada
call("PUT", f"/api/proposals/{rev['id']}/stage", {"stage": 2}, token=ENG, expect=200)
_, ap = call("POST", f"/api/proposals/{rev['id']}/approve", {"clientId": CLIENT}, token=COM, expect=200)
check([ev["type"] for ev in ap["events"]] == ["Revised", "StageChanged", "StatusChanged"], f"linha do tempo {[ev['type'] for ev in ap['events']]}")
call("POST", f"/api/proposals/{rev['id']}/revisions", {"items": items}, token=COM, expect=400)

# 9. Cliente completo, versão e visão geral
_, cl = call("GET", f"/api/clients/{CLIENT}", token=COM, expect=200)
upd = {"name": cl["name"], "tradeName": "Cliente", "cnpj": cl["cnpj"], "stateRegistration": "123", "street": "Av. B", "number": "100",
       "district": "Centro", "city": "Campinas", "state": "sp", "zipCode": "13000-000", "website": "c.com", "segment": "Telecom",
       "contacts": [{"id": x["id"], "name": x["name"], "email": x["email"], "phone": x["phone"], "role": x["role"]} for x in cl["contacts"]]}
_, cl = call("PUT", f"/api/clients/{CLIENT}", upd, token=COM, expect=200)
check(cl["state"] == "SP" and cl["version"] == 2 and "Campinas/SP" in cl["fullAddress"], f"cliente: campos novos, versão 2 ({cl['fullAddress']})")
_, ov = call("GET", f"/api/clients/{CLIENT}/overview", token=COM, expect=200)
check(ov["stats"]["totalProposals"] == 2 and ov["stats"]["approved"] == 1 and ov["stats"]["inExecution"] == 1, f"overview: stats {ov['stats']}")
_, ove = call("GET", f"/api/clients/{CLIENT}/overview", token=ENG, expect=200)
check(money_keys(ove) == [], f"engenheiro: overview sem valor {money_keys(ove)}")
_, legacy_after = call("GET", f"/api/proposals/{LEGACY}", token=COM, expect=200)
check(legacy_after["client"]["fullAddress"] == "Rua A, 10 - SP", "snapshot do cliente na proposta não mudou")

# 10. Dashboard e relatório
_, de = call("GET", "/api/dashboard/summary", token=ENG, expect=200)
check(money_keys(de) == [], f"engenheiro: dashboard sem valor {money_keys(de)}")
_, dc = call("GET", "/api/dashboard/summary", token=COM, expect=200)
check(dc["totalProposals"] == 2 and dc["totalRevenue"] == 350 + 200 * 1049, f"dashboard comercial conta só revisões atuais ({dc['totalProposals']}, {dc['totalRevenue']})")
_, cr = call("GET", "/api/reports/clients", token=ENG, expect=200)
check(money_keys(cr) == [], "engenheiro: relatório de clientes sem valor")

# 11. SignalR negotiate
st, neg = call("POST", f"/hubs/proposals/negotiate?negotiateVersion=1&access_token={COM}")
check(st == 200 and "connectionToken" in (neg or {}), "SignalR: negotiate autenticado")
st, _ = call("POST", "/hubs/proposals/negotiate?negotiateVersion=1")
check(st == 401, "SignalR: sem token = 401")

# 12. Exclusão apaga todas as revisões
call("DELETE", f"/api/proposals/{rev['id']}", token=COM, expect=204)
call("GET", f"/api/proposals/{np['id']}", token=COM, expect=404)

print("\n%d falha(s)" % len(fails))
for f in fails:
    print(" -", f)
sys.exit(1 if fails else 0)
