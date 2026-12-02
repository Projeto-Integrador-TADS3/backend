import os
import json, subprocess, sys, urllib.request, urllib.error

B = os.environ.get("E2E_API", "http://localhost:5099")
fails = []


def call(method, path, body=None, token=None, expect=None, raw=False):
    req = urllib.request.Request(B + path, method=method)
    req.add_header("Content-Type", "application/json")
    if token:
        req.add_header("Authorization", "Bearer " + token)
    data = json.dumps(body).encode() if body is not None else None
    try:
        with urllib.request.urlopen(req, data) as r:
            status, content, headers = r.status, r.read(), dict(r.headers)
    except urllib.error.HTTPError as e:
        status, content, headers = e.code, e.read(), dict(e.headers)
    if expect is not None and status != expect:
        fails.append(f"{method} {path}: expected {expect}, got {status} {content[:200]}")
    if raw:
        return status, content, headers
    return status, (json.loads(content) if content else None)


def check(cond, msg):
    print(("OK   " if cond else "FAIL ") + msg)
    if not cond:
        fails.append(msg)


def sql(statement):
    subprocess.run(["docker", "exec", os.environ.get("E2E_DB_CONTAINER", "easy-e2e-mysql"), "mysql", "-uroot", "-proot", "easy_e2e", "-e", statement],
                   check=True, capture_output=True)


MONEY = ("price", "value", "revenue", "ticket", "spent")


def money_keys(node, path=""):
    out = []
    if isinstance(node, dict):
        for k, v in node.items():
            if any(m in k.lower() for m in MONEY):
                out.append(path + "." + k)
            out += money_keys(v, path + "." + k)
    elif isinstance(node, list):
        for i, v in enumerate(node):
            out += money_keys(v, f"{path}[{i}]")
    return out


tok = {}
for role in ("comercial", "engenheiro", "admin"):
    _, r = call("POST", "/api/auth/login", {"email": f"{role}@t.com", "password": "Password123!"}, expect=200)
    tok[role] = r["token"]
COM, ENG, ADM = tok["comercial"], tok["engenheiro"], tok["admin"]

# ---- catálogo
# Cadastros técnicos são do Engenheiro e do Admin; o Comercial só visualiza.
call("POST", "/api/manufacturers", {"name": "Fab Comercial"}, token=COM, expect=403)
_, man = call("POST", "/api/manufacturers", {"name": "Fab"}, token=ADM, expect=201)


def equipment(name, techs):
    _, e = call("POST", "/api/equipment", {"name": name, "manufacturerId": man["id"], "model": "M", "type": 1,
                                            "isAccredited": False, "isActive": True,
                                            "technologies": [{"name": t, "scope": f"<p>{t}</p>"} for t in techs]}, token=ADM, expect=201)
    return e


A = equipment("Equip A", ["Wi-Fi", "LoRa"])
Bq = equipment("Equip B", ["BLE"])
C = equipment("Equip C", ["NFC"])


def service(eq, tech_index, price, days, hours=(8, 4)):
    _, s = call("POST", "/api/services", {"equipmentId": eq["id"], "technologyId": eq["technologies"][tech_index]["technologyId"],
                                          "price": price, "deadlineDays": days, "type": 1,
                                          "engineerHours": hours[0], "technicianHours": hours[1]}, token=ADM, expect=201)
    return s


s1, s2, s3 = service(A, 0, 100, 10), service(A, 1, 50, 20), service(Bq, 0, 200, 5)
s4 = service(C, 0, 10, 1, hours=(0, 0))


def client(name, cnpj):
    _, c = call("POST", "/api/clients", {"name": name, "cnpj": cnpj, "city": "Campinas", "state": "SP",
                                          "contacts": [{"name": "Ana", "email": "a@x.com", "phone": "1"}]}, token=COM, expect=201)
    return c


X, Y = client("Cliente X", "11.111.111/0001-91"), client("Cliente Y", "22.222.222/0001-91")


def item(eq, tech_index, qty, svcs, samples=0):
    return {"equipmentId": eq["id"], "technologyId": eq["technologies"][tech_index]["id"], "equipmentQuantity": qty,
            "sampleQuantity": samples, "serviceIds": [s["id"] for s in svcs]}


def proposal(cl, items, token):
    _, p = call("POST", "/api/proposals", {"clientId": cl["id"], "items": items}, token=token, expect=201)
    return p


P1 = proposal(X, [item(A, 0, 10, [s1])], COM)                          # 1000
P2 = proposal(X, [item(Bq, 0, 2, [s3]), item(A, 1, 1, [s2])], COM)       # 450
P3 = proposal(Y, [item(Bq, 0, 1, [s3])], COM)                            # 200
P4 = proposal(Y, [item(A, 0, 5, [s1], samples=2)], ADM)                  # 500
P5 = proposal(Y, [item(Bq, 0, 1, [s3])], ADM)                            # 200
for p, cl in ((P1, X), (P2, X), (P5, Y)):
    call("POST", f"/api/proposals/{p['id']}/approve", {"clientId": cl["id"]}, token=COM, expect=200)
call("POST", f"/api/proposals/{P3['id']}/reject", {"clientId": Y["id"]}, token=COM, expect=200)
call("PUT", f"/api/proposals/{P1['id']}/stage", {"stage": 3}, token=ENG, expect=200)
call("PUT", f"/api/proposals/{P5['id']}/stage", {"stage": 4}, token=ENG, expect=200)
# datas (UTC, meio-dia para evitar borda de fuso)
sql(f"UPDATE Proposals SET CreatedAt='2026-09-10 15:00:00', ApprovedAt='2026-09-12 15:00:00' WHERE Id='{P1['id']}'")
sql(f"UPDATE Proposals SET CreatedAt='2026-10-05 15:00:00', ApprovedAt='2026-10-30 15:00:00' WHERE Id='{P2['id']}'")
sql(f"UPDATE Proposals SET CreatedAt='2026-11-01 15:00:00', DecidedAt='2026-11-04 15:00:00' WHERE Id='{P3['id']}'")
# as demais também ficam em datas fixas: sem isso o teste dependeria do mês em que roda
sql(f"UPDATE Proposals SET CreatedAt='2026-11-10 15:00:00' WHERE Id='{P4['id']}'")
sql(f"UPDATE Proposals SET CreatedAt='2026-11-12 15:00:00', ApprovedAt='2026-11-15 15:00:00' WHERE Id='{P5['id']}'")
# simula o que a API grava na aprovação/decisão (as datas acima foram retroagidas à mão)
sql("UPDATE Proposals SET DecidedAt = COALESCE(ApprovedAt, DecidedAt), "
    "ExpectedDeliveryAt = IF(ApprovedAt IS NULL, NULL, DATE_ADD(ApprovedAt, INTERVAL MaxDeadlineDays DAY))")
# P2 (aprovada em outubro) precisa estar no prazo seja qual for o dia em que o teste roda; só a P1 é a atrasada
sql(f"UPDATE Proposals SET ExpectedDeliveryAt = DATE_ADD(UTC_TIMESTAMP(), INTERVAL 30 DAY) WHERE Id='{P2['id']}'")

# ---- listagem
_, l = call("GET", "/api/proposals/list?year=2026&month=11", token=COM, expect=200)
check(l["totalCount"] == 3 and l["totals"]["totalPrice"] == 900 and l["totals"]["approvedPrice"] == 200, f"lista nov/26: 3 propostas, R$ 900 ({l['totalCount']}, {l['totals'].get('totalPrice')})")
_, l = call("GET", f"/api/proposals/list?clientId={X['id']}&status=2", token=COM, expect=200)
check(l["totalCount"] == 2, "lista: cliente X aprovadas = 2")
_, l = call("GET", "/api/proposals/list?status=1&status=3", token=COM, expect=200)
check(l["totalCount"] == 2, "lista: status múltiplo emitida+reprovada = 2")
_, l = call("GET", "/api/proposals/list?search=22222222", token=COM, expect=200)
check(l["totalCount"] == 3, "lista: busca por dígitos do CNPJ")
_, l = call("GET", "/api/proposals/list?search=equip%20a", token=COM, expect=200)
check(l["totalCount"] == 3, f"lista: busca por equipamento ({l['totalCount']})")
_, l = call("GET", "/api/proposals/list?from=2026-09-01&to=2026-10-31&sort=-value", token=COM, expect=200)
check([i["totalPrice"] for i in l["items"]] == [1000, 450], "lista: período set–out ordenado por valor")
_, l = call("GET", "/api/proposals/list?pageSize=2&page=2&sort=createdAt", token=COM, expect=200)
check(l["totalPages"] == 3 and len(l["items"]) == 2 and l["totals"]["count"] == 5, "lista: paginação com totais do filtro inteiro")
_, le = call("GET", "/api/proposals/list?sort=-value", token=ENG, expect=200)
check(money_keys(le) == [], f"engenheiro: lista sem valor {money_keys(le)[:3]}")
p1row = [i for i in le["items"] if i["id"] == P1["id"]][0]
check(p1row["expectedDeliveryAt"].startswith("2026-09-22") and p1row["engineerHours"] == 8, f"lista: entrega prevista e horas ({p1row['expectedDeliveryAt']})")
call("GET", "/api/proposals/list?month=5", token=COM, expect=400)

# ---- exportação
st, body, headers = call("GET", "/api/proposals/export?year=2026", token=COM, raw=True)
text = body.decode("utf-8-sig")
check(st == 200 and body.startswith(b"\xef\xbb\xbf") and "Valor total" in text.splitlines()[0] and len(text.splitlines()) == 6, "export comercial: BOM, coluna de valor, 5 linhas")
check("1000,00" in text, "export: número em formato pt-BR")
st, body, _ = call("GET", "/api/proposals/export", token=ENG, raw=True)
check(st == 200 and "Valor" not in body.decode("utf-8-sig"), "export engenheiro: sem coluna de valor")

# ---- painel comercial
call("GET", "/api/dashboard/commercial", token=ENG, expect=403)
_, d = call("GET", "/api/dashboard/commercial?year=2026&month=11", token=COM, expect=200)
k = d["kpis"]
check((k["totalProposals"], k["approved"], k["rejected"], k["issued"]) == (3, 1, 1, 1), f"comercial nov: contagens {k}")
check(k["conversionRate"] == 50 and k["approvedValue"] == 200 and k["pipelineValue"] == 500, "comercial nov: conversão 50%, aprovado 200, pipeline 500")
check(d["previousKpis"]["totalProposals"] == 1 and d["previousKpis"]["totalValue"] == 450, "comercial: período anterior = outubro")
check([m["month"] for m in d["monthly"]] == ["2026-11"] and d["monthly"][0]["issued"] == 3, "comercial: série mensal do período")
check(d["byUser"] is None, "comercial: sem desempenho da equipe para Comercial")
check(len(d["followUps"]) == 1 and d["followUps"][0]["id"] == P4["id"], "comercial: follow-up = emitida em aberto")
_, d = call("GET", "/api/dashboard/commercial", token=ADM, expect=200)
check(len(d["monthly"]) == 12 and d["previousKpis"] is None, "comercial sem filtro: 12 meses, sem comparação")
users = {u["userName"]: u for u in d["byUser"]}
check(users["Comercial Teste"]["proposals"] == 3 and users["Admin Teste"]["approvedValue"] == 200, f"admin: desempenho por responsável {users.keys()}")
check(d["topClients"][0]["clientName"] == "Cliente X" and d["topClients"][0]["approvedValue"] == 1450, "comercial: top cliente X com 1450 aprovados")
check(d["topEquipments"][0]["equipmentName"] == "Equip A", "comercial: top equipamento")
_, d = call("GET", f"/api/dashboard/commercial?clientId={Y['id']}", token=COM, expect=200)
check(d["kpis"]["totalProposals"] == 3, "comercial: filtro por cliente")

# ---- painel engenharia
call("GET", "/api/dashboard/engineering", token=COM, expect=403)
_, g = call("GET", "/api/dashboard/engineering", token=ENG, expect=200)
check(money_keys(g) == [], f"engenharia: sem nenhum valor {money_keys(g)[:3]}")
k = g["kpis"]
check((k["openExecution"], k["overdue"], k["inExecution"], k["awaitingStart"]) == (2, 1, 1, 1), f"engenharia: fila {k}")
check(k["openEngineerHours"] == 24 and k["openTechnicianHours"] == 12, "engenharia: horas em aberto 24/12")
check(k["openEquipmentQuantity"] == 13 and k["pendingTechnicalAnalysis"] == 1, "engenharia: equipamentos a testar e pendentes de análise")
check(g["queue"][0]["id"] == P1["id"] and g["queue"][0]["daysRemaining"] < 0, "engenharia: atrasada no topo da fila")
check({c["name"] for c in g["catalog"]["servicesWithoutHours"]} == {"Ensaio de NFC — Equip C"}, "engenharia: serviço sem horas")
check(g["catalog"]["equipmentsWithoutServices"] == [], "engenharia: todo equipamento tem serviço")
check({t["technologyName"] for t in g["technologies"]} == {"Wi-Fi", "BLE", "LoRa"}, "engenharia: tecnologias em demanda")
_, g = call("GET", "/api/dashboard/engineering?year=2026&month=10", token=ADM, expect=200)
check(g["kpis"]["approvedInPeriod"] == 1 and g["kpis"]["openExecution"] == 2, "engenharia out/26: aprovadas no período por data de aprovação; fila ignora período")

print("\n%d falha(s)" % len(fails))
for f in fails:
    print(" -", f)
sys.exit(1 if fails else 0)
