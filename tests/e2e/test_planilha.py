"""Campos da planilha legada: laboratório, organismo, entregáveis, desconto e forma de pagamento."""
import os
import datetime, json, subprocess, sys, urllib.request, urllib.error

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
            status, content = r.status, r.read()
    except urllib.error.HTTPError as e:
        status, content = e.code, e.read()
    if expect is not None and status != expect:
        fails.append(f"{method} {path}: esperado {expect}, veio {status} {content[:200]}")
        print(f"FAIL {method} {path}: esperado {expect}, veio {status} {content[:200]}")
    if raw:
        return status, content
    try:
        return status, (json.loads(content) if content else None)
    except ValueError:
        return status, content[:200]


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


def sql(statement):
    subprocess.run(["docker", "exec", os.environ.get("E2E_DB_CONTAINER", "easy-e2e-mysql"), "mysql", "-uroot", "-proot", "easy_e2e",
                    "-e", statement], check=True, capture_output=True)


MONEY_PARTS = ("price", "value", "revenue", "ticket", "spent", "discount", "payment", "installments")


def money_leaks(node, path=""):
    out = []
    if isinstance(node, dict):
        for k, v in node.items():
            # Só campos-folha: "monthlyRevenue" é o nome de uma lista de contagens, não um valor.
            if not isinstance(v, (dict, list)) and any(part in k.lower() for part in MONEY_PARTS):
                out.append(path + "." + k)
            out += money_leaks(v, path + "." + k)
    elif isinstance(node, list):
        for i, v in enumerate(node):
            out += money_leaks(v, f"{path}[{i}]")
    return out


def revise(proposal_id, body, expect=201):
    call("POST", f"/api/proposals/{proposal_id}/lock", {}, token=COM, expect=200)
    status, payload = call("POST", f"/api/proposals/{proposal_id}/revisions", body, token=COM, expect=expect)
    if status != 201:
        call("DELETE", f"/api/proposals/{proposal_id}/lock", token=COM)
    return status, payload


COMMERCIAL_KEYS = {"internalvalue", "subcontractedvalue", "discounttype", "discountvalue", "discountamount",
                   "finalprice", "paymentmethod", "installments", "paymentnotes", "paymenttermstext",
                   "totalprice", "defaultpaymentterms"}

tok = {}
for role in ("comercial", "engenheiro", "admin"):
    _, r = call("POST", "/api/auth/login", {"email": f"{role}@t.com", "password": "Password123!"}, expect=200)
    tok[role] = r["token"]
COM, ENG, ADM = tok["comercial"], tok["engenheiro"], tok["admin"]
today = datetime.date.today()

# ---- catálogo: 1 serviço interno (100) e 1 externo (50) no mesmo equipamento
# Cadastros técnicos: Engenheiro e Admin. Equipamento acreditado => selo Anatel automático na proposta.
_, man = call("POST", "/api/manufacturers", {"name": "Fab Planilha"}, token=ADM, expect=201)
_, eq = call("POST", "/api/equipment", {"name": "Alicate Amperímetro", "manufacturerId": man["id"], "model": "AX", "type": 2,
                                        "isAccredited": True, "isActive": True, "technologies": [{"name": "Principal", "scope": "<p>Faixa 0-600 A</p>"}]},
             token=ADM, expect=201)
TECH = eq["technologies"][0]["technologyId"]
call("POST", "/api/services", {"equipmentId": eq["id"], "technologyId": TECH, "price": 100, "deadlineDays": 10, "type": 1}, token=COM, expect=403)
_, s_int = call("POST", "/api/services", {"equipmentId": eq["id"], "technologyId": TECH, "price": 100, "deadlineDays": 10, "type": 1,
                                          "engineerHours": 2, "technicianHours": 1}, token=ADM, expect=201)
# Externo: só o Engenheiro cadastra (sem preço); o Comercial precifica antes de usar na proposta.
_, s_ext = call("POST", "/api/services", {"equipmentId": eq["id"], "technologyId": TECH, "deadlineDays": 30, "type": 2}, token=ENG, expect=201)
_, cli_tmp = call("POST", "/api/clients", {"name": "Cliente Externo Sem Preço", "cnpj": "11.444.777/0001-61",
                                           "contacts": [{"name": "Dani", "email": "d@x.com", "phone": "3"}]}, token=COM, expect=201)
call("POST", "/api/proposals", {"clientId": cli_tmp["id"], "items": [{"equipmentId": eq["id"], "technologyId": eq["technologies"][0]["id"],
     "equipmentQuantity": 1, "sampleQuantity": 0, "serviceIds": [s_ext["id"]]}]}, token=COM, expect=400)  # Externo sem preço
_, s_ext = call("PUT", f"/api/services/{s_ext['id']}", {"financialPrice": 50, "commercialPrice": 50,
                                                         "commercialWeight": 100, "deadlineDays": 1, "type": 1}, token=COM, expect=200)
check(s_ext["price"] == 50 and s_ext["deadlineDays"] == 30 and s_ext["type"] == 2, "Comercial altera só o preço do serviço")
ITEMS = [{"equipmentId": eq["id"], "technologyId": eq["technologies"][0]["id"], "equipmentQuantity": 2,
          "sampleQuantity": 1, "serviceIds": [s_int["id"], s_ext["id"]]}]  # total 300: interno 200, externo 100

_, cli = call("POST", "/api/clients", {"name": "Cliente Planilha", "cnpj": "33.333.333/0001-91", "defaultPaymentTerms": "Faturado 28 DDL",
                                       "contacts": [{"name": "Bia", "email": "b@x.com", "phone": "1"}]}, token=COM, expect=201)
check(cli["defaultPaymentTerms"] == "Faturado 28 DDL", "cliente guarda condição de pagamento padrão")
_, cli_eng = call("GET", f"/api/clients/{cli['id']}", token=ENG, expect=200)
check("defaultpaymentterms" not in keys(cli_eng), "engenheiro não vê condição de pagamento do cliente")
_, cli2 = call("POST", "/api/clients", {"name": "Cliente Sem Condição", "cnpj": "44.444.444/0001-91",
                                        "contacts": [{"name": "Caio", "email": "c@x.com", "phone": "2"}]}, token=COM, expect=201)

# ---- sem laboratório cadastrado: campo opcional, proposta salva sem laboratório e com padrões
_, p0 = call("POST", "/api/proposals", {"clientId": cli2["id"], "items": ITEMS}, token=COM, expect=201)
check(p0["laboratoryId"] is None and p0["laboratoryName"] == "", "sem laboratórios cadastrados, proposta fica sem laboratório")
check(p0["requestedAt"] == today.isoformat(), "data da solicitação padrão = hoje")
check(p0["responseDays"] == 0, "tempo de resposta 0 quando solicitada hoje")
check(p0["language"] == 1 and p0["resultLanguage"] == 1, "idiomas padrão = português")
check(p0["deliverables"] == [3] and p0["certificationBody"] is None, "equipamento acreditado traz o selo Anatel; sem organismo por padrão")
check(p0["natel"]["hasSeal"], "proposta com equipamento acreditado tem selo Anatel")
check(p0["paymentMethod"] == 2 and p0["paymentTermsText"] == "À vista", "cliente sem condição padrão → à vista")
check(p0["totalPrice"] == 300 and p0["finalPrice"] == 300 and p0["discountAmount"] == 0, "sem desconto, valor final = total")
check(p0["internalValue"] == 200 and p0["subcontractedValue"] == 100, "valor interno e subcontratado calculados pelo tipo de serviço")

# ---- laboratórios: Engenheiro e Admin escrevem; com um ativo, ele é escolhido sozinho
call("POST", "/api/laboratories", {"name": "Lab X"}, token=COM, expect=403)
_, lab1 = call("POST", "/api/laboratories", {"name": "Telecom"}, token=ADM, expect=201)
call("POST", "/api/laboratories", {"name": "Telecom"}, token=ADM, expect=400)
_, p1 = call("POST", "/api/proposals", {"clientId": cli["id"], "items": ITEMS}, token=COM, expect=201)
check(p1["laboratoryId"] == lab1["id"] and p1["laboratoryName"] == "Telecom", "com um laboratório ativo, ele é escolhido sozinho")
check(p1["paymentMethod"] == 1 and p1["paymentTermsText"] == "Faturado 28 DDL", "cliente com condição padrão → conforme cadastro")

_, lab2 = call("POST", "/api/laboratories", {"name": "Calibração"}, token=ADM, expect=201)
call("POST", "/api/proposals", {"clientId": cli["id"], "items": ITEMS}, token=COM, expect=400)  # dois ativos, precisa escolher
_, inactive = call("POST", "/api/laboratories", {"name": "Antigo", "isActive": False}, token=ADM, expect=201)
check(inactive["isActive"] is False, "laboratório pode nascer inativo")
call("POST", "/api/proposals", {"clientId": cli["id"], "laboratoryId": inactive["id"], "items": ITEMS}, token=COM, expect=400)
_, labs = call("GET", "/api/laboratories", token=ENG, expect=200)
check({l["name"] for l in labs} == {"Telecom", "Calibração"}, "listagem padrão traz só laboratórios ativos")

# ---- organismo certificador
call("POST", "/api/certification-bodies", {"name": "OCD Y", "type": 1}, token=COM, expect=403)
_, ocd = call("POST", "/api/certification-bodies", {"name": "OCD Brasil", "type": 1, "email": "Ocd@Brasil.com", "phone": "11 9999"}, token=ENG, expect=201)
check(ocd["email"] == "ocd@brasil.com" and ocd["version"] == 1, "organismo criado e versionado")

full = {
    "clientId": cli["id"], "laboratoryId": lab2["id"], "items": ITEMS,
    "requestedAt": (today - datetime.timedelta(days=3)).isoformat(),
    "language": 2, "deliverables": [3, 1, 3],
    "certificationBody": {"id": ocd["id"], "contactName": "Rui", "reference": "REQ-123"},
    "discountType": 1, "discountValue": 10,
    "paymentMethod": 3, "installments": 3, "paymentNotes": "boleto",
}
_, p2 = call("POST", "/api/proposals", full, token=COM, expect=201)
check(p2["laboratoryName"] == "Calibração", "laboratório escolhido é gravado")
check(p2["responseDays"] == 3, "tempo de resposta em dias")
check(p2["language"] == 2 and p2["resultLanguage"] == 2, "idioma do resultado segue o da proposta")
check(p2["deliverables"] == [1, 3], "entregáveis sem repetição e ordenados")
cb = p2["certificationBody"] or {}
check(cb.get("name") == "OCD Brasil" and cb.get("type") == 1 and cb.get("reference") == "REQ-123", "organismo congelado na proposta")
check(cb.get("contactEmail") == "ocd@brasil.com" and cb.get("contactPhone") == "11 9999", "contato do organismo herda e-mail/telefone do cadastro")
check(p2["discountAmount"] == 30 and p2["finalPrice"] == 270, "desconto de 10% sobre 300")
check(p2["paymentTermsText"] == "Parcelado em 3 vezes · boleto", "texto da condição de pagamento")

# ---- validações
bad = lambda **kw: {**full, **kw}
call("POST", "/api/proposals", bad(requestedAt=(today + datetime.timedelta(days=2)).isoformat()), token=COM, expect=400)
call("POST", "/api/proposals", bad(discountType=2, discountValue=301), token=COM, expect=400)
call("POST", "/api/proposals", bad(discountType=1, discountValue=101), token=COM, expect=400)
call("POST", "/api/proposals", bad(installments=1), token=COM, expect=400)
call("POST", "/api/proposals", bad(installments=None), token=COM, expect=400)
call("POST", "/api/proposals", bad(clientId=cli2["id"], paymentMethod=1), token=COM, expect=400)
call("POST", "/api/proposals", bad(deliverables=[9]), token=COM, expect=400)
_, p_val = call("POST", "/api/proposals", bad(discountType=2, discountValue=300), token=COM, expect=201)
check(p_val["finalPrice"] == 0, "desconto em reais igual ao total é aceito")
_, p_round = call("POST", "/api/proposals", bad(discountType=1, discountValue=33.333, certificationBody=None, deliverables=[]), token=COM, expect=201)
check(p_round["discountValue"] == 33.33 and p_round["discountAmount"] == 99.99 and p_round["finalPrice"] == 200.01,
      f"desconto percentual arredonda em 2 casas ({p_round['discountAmount']}, {p_round['finalPrice']})")

# ---- engenheiro vê solicitação e entrega, mas nada comercial
_, p2_eng = call("GET", f"/api/proposals/{p2['id']}", token=ENG, expect=200)
leak = COMMERCIAL_KEYS & keys(p2_eng)
check(not leak, f"engenheiro não recebe campos comerciais ({sorted(leak)})")
check(p2_eng["deliverables"] == [1, 3] and p2_eng["certificationBody"]["name"] == "OCD Brasil" and p2_eng["laboratoryName"] == "Calibração",
      "engenheiro vê entregáveis, organismo e laboratório")
_, lst_eng = call("GET", "/api/proposals/list?pageSize=200", token=ENG, expect=200)
check(not (COMMERCIAL_KEYS & keys(lst_eng)), "listagem do engenheiro sem campos comerciais")
_, csv_eng = call("GET", "/api/proposals/export", token=ENG, expect=200, raw=True)
header_eng = csv_eng.decode("utf-8-sig").splitlines()[0]
check("Organismo" in header_eng and "Desconto" not in header_eng and "Condição de pagamento" not in header_eng,
      "CSV do engenheiro tem organismo e não tem colunas comerciais")
_, ver_eng = call("GET", f"/api/versions?entityName=Client&entityId={cli['id']}", token=ENG, expect=200)
check("defaultpaymentterms" not in keys(ver_eng), "histórico do cliente esconde condição de pagamento do engenheiro")
_, ver_ocd = call("GET", f"/api/versions?entityName=CertificationBody&entityId={ocd['id']}", token=COM, expect=200)
check(len(ver_ocd) == 1, "histórico de versões do organismo")

# ---- revisão herda tudo e recalcula o texto de pagamento a partir do cadastro
_, p1_rev = revise(p1["id"], {"items": ITEMS, "deliverables": [2]})
check(p1_rev["laboratoryId"] == lab1["id"], "revisão herda o laboratório (mesmo com dois ativos)")
check(p1_rev["paymentMethod"] == 1 and p1_rev["deliverables"] == [2, 3], "revisão herda forma de pagamento e aceita entregáveis novos (selo mantido)")
call("PUT", f"/api/clients/{cli['id']}", {"name": "Cliente Planilha", "cnpj": "33.333.333/0001-91", "defaultPaymentTerms": "30/60 DDL",
                                          "contacts": [{"id": cli["contacts"][0]["id"], "name": "Bia", "email": "b@x.com", "phone": "1"}]},
     token=COM, expect=200)
# Rev.00 emitida há 2 dias (solicitada há 3): tempo de resposta = 1 dia, e a revisão herda essa emissão.
sql(f"UPDATE Proposals SET CreatedAt = UTC_TIMESTAMP() - INTERVAL 2 DAY, OriginalIssuedAt = UTC_TIMESTAMP() - INTERVAL 2 DAY WHERE Id = '{p2['id']}'")
_, p2_rev = revise(p2["id"], {"items": ITEMS, "paymentMethod": 1})
check(p2_rev["responseDays"] == 1, f"tempo de resposta da revisão conta até a emissão da Rev.00 (veio {p2_rev['responseDays']})")
check(p2_rev["paymentTermsText"] == "30/60 DDL · boleto", "revisão usa a condição atual do cadastro e herda a observação")
check(p2_rev["requestedAt"] == full["requestedAt"] and p2_rev["discountAmount"] == 30 and p2_rev["certificationBody"]["reference"] == "REQ-123",
      "revisão herda solicitação, desconto e organismo")
_, p2_rev2 = revise(p2_rev["id"], {"items": ITEMS, "certificationBody": None})
check(p2_rev2["certificationBody"] is None, "certificationBody: null remove o organismo")
_, old = call("GET", f"/api/proposals/{p2['id']}", token=COM, expect=200)
check(old["paymentTermsText"] == "Parcelado em 3 vezes · boleto", "revisão anterior continua congelada")

# ---- filtros, ordenação e totais
_, by_lab = call("GET", f"/api/proposals/list?laboratoryId={lab2['id']}", token=COM, expect=200)
check(by_lab["totalCount"] >= 1 and all(i["laboratoryName"] == "Calibração" for i in by_lab["items"]), "filtro por laboratório")
_, by_ocd = call("GET", f"/api/proposals/list?certificationBodyId={ocd['id']}&includeSuperseded=true", token=COM, expect=200)
check(by_ocd["totalCount"] == 3, "filtro por organismo (p2, sua Rev.01 e p_val)")
_, by_del = call("GET", "/api/proposals/list?deliverable=1&deliverable=3&includeSuperseded=true", token=COM, expect=200)
check(by_del["totalCount"] == 4 and all({1, 3} <= set(i["deliverables"]) for i in by_del["items"]), "filtro por entregáveis")
_, by_search = call("GET", "/api/proposals/list?search=REQ-123&includeSuperseded=true", token=COM, expect=200)
check(by_search["totalCount"] == 3, "busca pela referência do organismo")
_, all_list = call("GET", "/api/proposals/list?pageSize=200", token=COM, expect=200)
items = all_list["items"]
check(all_list["totals"]["finalPrice"] == round(sum(i["finalPrice"] for i in items), 2), "total de valor final na listagem")
_, sorted_list = call("GET", "/api/proposals/list?sort=value&pageSize=200", token=COM, expect=200)
finals = [i["finalPrice"] for i in sorted_list["items"]]
check(finals == sorted(finals), "ordenação por valor usa o valor final")

# ---- CSV comercial e painel
_, csv_com = call("GET", "/api/proposals/export", token=COM, expect=200, raw=True)
header = csv_com.decode("utf-8-sig").splitlines()[0]
check(all(c in header for c in ("Laboratório", "Entregáveis", "Valor interno", "Desconto", "Valor final", "Condição de pagamento")),
      "CSV comercial com colunas novas")
check("Selo Anatel" in csv_com.decode("utf-8-sig"), "CSV traduz os entregáveis")
_, dash = call("GET", "/api/dashboard/commercial", token=COM, expect=200)
check(dash["kpis"]["averageResponseDays"] is not None, "painel comercial com tempo médio de resposta")
expected_total = round(sum(i["finalPrice"] for i in items), 2)
check(abs(dash["kpis"]["totalValue"] - expected_total) < 0.01, "painel comercial soma o valor final")
_, dash_eng = call("GET", "/api/dashboard/engineering", token=ENG, expect=200)
check(all("deliverables" in q for q in dash_eng["queue"]), "fila de engenharia traz entregáveis")
leak = money_leaks(dash_eng)
check(not leak, f"painel de engenharia sem campos de valor ({leak[:3]})")
_, summary_eng = call("GET", "/api/dashboard/summary", token=ENG, expect=200)
leak = money_leaks(summary_eng)
check(not leak, f"resumo (app) sem campos de valor para o engenheiro ({leak[:3]})")
_, overview_eng = call("GET", f"/api/clients/{cli['id']}/overview", token=ENG, expect=200)
leak = money_leaks(overview_eng)
check(not leak, f"visão geral do cliente sem campos de valor para o engenheiro ({leak[:3]})")
followups = dash["followUps"]
check(followups and all("finalPrice" in f and f["totalPrice"] >= f["finalPrice"] for f in followups),
      "follow-ups trazem valor cheio e valor final")
_, summary_com = call("GET", "/api/dashboard/summary", token=COM, expect=200)
check(all("finalPrice" in r for r in summary_com["recentProposals"]), "resumo (app) traz valor final nas recentes")

# ---- página pública do cliente
_, link = call("POST", f"/api/proposals/{p2_rev2['id']}/share-link", token=COM, expect=200)
_, pub = call("GET", f"/api/public/proposals/{link['token']}", expect=200)
check(pub["finalPrice"] == 270 and pub["discountAmount"] == 30 and pub["paymentTermsText"] == "30/60 DDL · boleto", "página pública mostra desconto e condição")
check("internalvalue" not in keys(pub) and "subcontractedvalue" not in keys(pub), "página pública não mostra valor interno/subcontratado")

# ---- idioma do resultado na revisão
_, lang1 = revise(p2_rev2["id"], {"items": ITEMS, "language": 1})
check(lang1["language"] == 1 and lang1["resultLanguage"] == 1, "resultado no mesmo idioma acompanha a troca de idioma da proposta")
_, lang2 = revise(lang1["id"], {"items": ITEMS, "resultLanguage": 2})
_, lang3 = revise(lang2["id"], {"items": ITEMS, "notes": "sem mudar idioma"})
check(lang3["language"] == 1 and lang3["resultLanguage"] == 2, "idioma de resultado escolhido à parte é mantido na revisão")

# ---- revisões que dependem de cadastro mudado depois
st, err = revise(p0["id"], {"items": ITEMS}, expect=400)
check("laboratório" in str(err), "revisão de proposta sem laboratório pede o laboratório quando há vários ativos")
_, p0_rev = revise(p0["id"], {"items": ITEMS, "laboratoryId": lab2["id"]})
check(p0_rev["laboratoryName"] == "Calibração", "revisão de proposta antiga aceita laboratório informado")

call("PUT", f"/api/clients/{cli['id']}", {"name": "Cliente Planilha", "cnpj": "33.333.333/0001-91", "defaultPaymentTerms": "",
                                          "contacts": [{"id": cli["contacts"][0]["id"], "name": "Bia", "email": "b@x.com", "phone": "1"}]},
     token=COM, expect=200)
st, err = revise(p1_rev["id"], {"items": ITEMS}, expect=400)
check("condição de pagamento padrão" in str(err), "revisão 'conforme cadastro' sem condição no cliente explica o erro")
call("PUT", f"/api/laboratories/{lab1['id']}", {"name": "Telecom", "isActive": False}, token=ADM, expect=200)
_, p1_rev2 = revise(p1_rev["id"], {"items": ITEMS, "paymentMethod": 2})
check(p1_rev2["laboratoryId"] == lab1["id"] and p1_rev2["paymentTermsText"] == "À vista",
      "revisão mantém laboratório que foi inativado e aceita trocar a forma de pagamento")
call("POST", "/api/proposals", {"clientId": cli2["id"], "laboratoryId": lab1["id"], "items": ITEMS}, token=COM, expect=400)
_, auto_lab = call("POST", "/api/proposals", {"clientId": cli2["id"], "items": ITEMS}, token=COM, expect=201)
check(auto_lab["laboratoryId"] == lab2["id"], "com um único laboratório ativo de novo, ele volta a ser escolhido sozinho")

# ---- aprovação usa o valor final
call("POST", f"/api/proposals/{lang3['id']}/approve", {}, token=COM, expect=200)
_, approved_list = call("GET", f"/api/proposals/list?status=2&clientId={cli['id']}", token=COM, expect=200)
check(approved_list["totals"]["approvedPrice"] == 270, f"valor aprovado soma o valor final ({approved_list['totals']['approvedPrice']})")
_, overview = call("GET", f"/api/clients/{cli['id']}/overview", token=COM, expect=200)
check(overview["stats"]["approvedValue"] == 270, "visão geral do cliente soma o valor final aprovado")
call("POST", f"/api/proposals/{lang3['id']}/revisions", {"items": ITEMS}, token=COM, expect=400)

# ---- permissões dos cadastros novos
call("PUT", f"/api/certification-bodies/{ocd['id']}", {"name": "OCD Brasil", "type": 1}, token=COM, expect=403)
call("DELETE", f"/api/laboratories/{lab2['id']}", token=COM, expect=403)
call("DELETE", f"/api/certification-bodies/{ocd['id']}", token=COM, expect=403)
_, ocd_v2 = call("PUT", f"/api/certification-bodies/{ocd['id']}", {"name": "OCD Brasil", "type": 2, "email": "novo@ocd.com"}, token=ENG, expect=200)
check(ocd_v2["version"] == 2, "editar organismo gera nova versão")
_, p2_frozen = call("GET", f"/api/proposals/{p2['id']}", token=COM, expect=200)
check(p2_frozen["certificationBody"]["type"] == 1 and p2_frozen["certificationBody"]["contactEmail"] == "ocd@brasil.com",
      "proposta mantém o organismo congelado após editar o cadastro")

# ---- exclusão protegida
call("DELETE", f"/api/laboratories/{lab2['id']}", token=ADM, expect=400)
call("DELETE", f"/api/certification-bodies/{ocd['id']}", token=ENG, expect=400)
call("DELETE", f"/api/laboratories/{inactive['id']}", token=ADM, expect=204)

print()
if fails:
    print(f"{len(fails)} falha(s)")
    sys.exit(1)
print("Planilha: tudo certo")
