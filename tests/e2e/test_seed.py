"""Seed de demonstração: o SQL precisa gerar dados no formato atual (valores, desconto, pagamento, revisão, documento)."""
import os
import json, subprocess, sys, urllib.request, urllib.error

B = os.environ.get("E2E_API", "http://localhost:5099")
DB = os.environ.get("E2E_DB_CONTAINER", "easy-e2e-mysql")
HERE = os.path.dirname(os.path.abspath(__file__))
SCRIPTS = os.path.normpath(os.path.join(HERE, "..", "..", "scripts"))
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


def run_sql_file(name):
    with open(os.path.join(SCRIPTS, name), "rb") as f:
        r = subprocess.run(["docker", "exec", "-i", DB, "mysql", "-uroot", "-proot", "--default-character-set=utf8mb4", "easy_e2e"],
                           stdin=f, capture_output=True)
    if r.returncode != 0:
        fails.append(f"{name}: {r.stderr.decode()[-300:]}")
        print(f"FAIL {name}: {r.stderr.decode()[-300:]}")
    return r.returncode == 0


def scalar(statement):
    r = subprocess.run(["docker", "exec", DB, "mysql", "-uroot", "-proot", "easy_e2e", "-N", "-e", statement], capture_output=True, text=True)
    return r.stdout.strip()


def login(email):
    return call("POST", "/api/auth/login", {"email": email, "password": "Password123!"}, expect=200)[1]["token"]


ADM, ENG = login("admin@t.com"), login("engenheiro@t.com")

# o modelo da proposta pode já existir vazio (criado ao abrir a tela sem configurar): a seed precisa preenchê-lo
scalar("INSERT INTO ProposalDocumentSettings (Id, LegalName, TradeName, Cnpj, StateRegistration, Address, Phone, Email, Website, "
       "Accreditation, ValidityDays, TextsJson, SignatoriesJson, UpdatedByName, CreatedAt, LogoSha256, Version) "
       "VALUES ('d9000000-0000-0000-0000-000000000009', '', '', '', '', '', '', '', '', '', 30, '', '[]', '', UTC_TIMESTAMP(6), '', 1)")
check(run_sql_file("seed-demo-data.sql"), "seed de demonstração aplica sem erro")
check(run_sql_file("seed-demo-data.sql"), "seed pode ser repetida")
check(scalar("SELECT COUNT(*) FROM Proposals WHERE Id LIKE '60000000-%'") == "15", "repetir a seed não duplica propostas")

_, listing = call("GET", "/api/proposals/list?includeSuperseded=true&pageSize=100", token=ADM, expect=200)
check(listing["totalCount"] == 15, "15 propostas (14 + a Rev.01)")

PIDS = [f"60000000-0000-0000-0000-{n:012d}" for n in range(1, 16)]
props = {pid: call("GET", f"/api/proposals/{pid}", token=ADM, expect=200)[1] for pid in PIDS}

bad = []
for pid, p in props.items():
    n = pid[-2:]
    total, discount, final = p["totalPrice"], p["discountAmount"], p["finalPrice"]
    expected_discount = round(total * p["discountValue"] / 100, 2) if p["discountType"] == 1 else min(p["discountValue"], total)
    if abs(discount - expected_discount) > 0.011:
        bad.append(f"{n}: desconto {discount} != {expected_discount}")
    if abs(final - (total - discount)) > 0.011:
        bad.append(f"{n}: valor final {final} != {total - discount}")
    if abs(p["internalValue"] + p["subcontractedValue"] - total) > 0.011:
        bad.append(f"{n}: interno + subcontratado != total")
    if total <= 0 or final <= 0:
        bad.append(f"{n}: total/final zerado")
    if not p["paymentTermsText"]:
        bad.append(f"{n}: sem condição de pagamento")
    if not p["laboratoryName"]:
        bad.append(f"{n}: sem laboratório")
    if not p["requestedAt"]:
        bad.append(f"{n}: sem data da solicitação")
    if not p["deliverables"]:
        bad.append(f"{n}: sem entregáveis")
check(not bad, "valores, desconto, pagamento, laboratório, solicitação e entregáveis coerentes nas 15 propostas" + (": " + "; ".join(bad[:4]) if bad else ""))

check(any(p["discountType"] == 1 and p["discountValue"] > 0 for p in props.values())
      and any(p["discountType"] == 2 and p["discountValue"] > 0 for p in props.values()), "há desconto em percentual e em valor")
check(any(set(p["deliverables"]) >= {3, 4} for p in props.values()), "há proposta com Selo e Certificado Anatel")
check(any(5 in p["deliverables"] for p in props.values()), "há proposta com Selo Inmetro")
check(any(p["language"] == 2 for p in props.values()) and any(p["resultLanguage"] != p["language"] for p in props.values()),
      "há proposta em inglês e uma com resultado em outro idioma")
with_body = [p for p in props.values() if p.get("certificationBody")]
check(len(with_body) >= 3 and all(p["certificationBody"]["name"] and p["certificationBody"]["type"] in (1, 2, 3) for p in with_body),
      "organismos gravados nas propostas")
check(props[PIDS[3]]["paymentTermsText"].startswith("Parcelado em 2 vezes"), "parcelado vira texto 'Parcelado em N vezes'")
check(props[PIDS[2]]["paymentTermsText"] == "Parcelado em 3 vezes · Entrada em 30 dias", "observação de pagamento é anexada")

rev0, rev1 = props[PIDS[11]], props[PIDS[14]]
check(rev1["revision"] == 1 and rev1["previousRevisionId"] == PIDS[11] and rev1["isCurrentRevision"], "Rev.01 aponta para a Rev.00 e é a atual")
check(rev0["revision"] == 0 and rev0["supersededByProposalId"] == PIDS[14] and not rev0["isCurrentRevision"], "Rev.00 está substituída")
check(rev1["revisionReason"] != "" and rev1["code"] == rev0["code"], "revisão tem motivo e o mesmo código")

# o catálogo novo e o modelo da proposta vêm prontos
_, labs = call("GET", "/api/laboratories", token=ADM, expect=200)
_, bodies = call("GET", "/api/certification-bodies", token=ADM, expect=200)
check(len(labs) == 1 and len(bodies) == 2, "laboratório e organismos cadastrados")
_, settings = call("GET", "/api/proposal-document-settings", token=ADM, expect=200)
check(settings["legalName"].startswith("Laboratório Demo") and len(settings["signatories"]) == 2 and settings["isConfigured"],
      "modelo da proposta vazio é preenchido pela seed")
scalar("UPDATE ProposalDocumentSettings SET LegalName = 'Minha Empresa Real Ltda', Cnpj = '99.999.999/0001-99'")
check(run_sql_file("seed-demo-data.sql"), "seed roda de novo com o modelo já configurado")
_, settings2 = call("GET", "/api/proposal-document-settings", token=ADM, expect=200)
check(settings2["legalName"] == "Minha Empresa Real Ltda" and settings2["cnpj"] == "99.999.999/0001-99", "modelo já configurado nunca é sobrescrito pela seed")
_, doc = call("GET", f"/api/proposals/{PIDS[3]}/document", token=ADM, expect=200)
check(doc["isConfigured"] and doc["proposal"]["displayCode"].endswith("Rev.00") and set(doc["proposal"]["deliverables"]) == {1, 3, 4},
      "documento da proposta já abre com a seed")
call("POST", f"/api/proposals/{PIDS[3]}/document/generate", {}, token=ADM)
_, doc_en = call("GET", f"/api/proposals/{PIDS[4]}/document", token=ADM, expect=200)
check(doc_en["proposal"]["language"] == 2, "documento da proposta em inglês")
_, _ = call("GET", f"/api/proposals/{PIDS[0]}", token=ENG, expect=200)
_, eng = call("GET", f"/api/proposals/{PIDS[0]}", token=ENG, expect=200)
check("finalPrice" not in eng and "internalValue" not in eng and "discountAmount" not in eng, "engenheiro continua sem ver valores nas propostas da seed")

st, csv_body = call("GET", "/api/proposals/export?includeSuperseded=true", token=ADM)
check(st == 200, "exportação CSV funciona com os dados da seed")

# seed de volume
check(run_sql_file("seed-many-proposals.sql"), "seed de volume (250 propostas) aplica sem erro")
_, vol = call("GET", "/api/proposals/list?pageSize=5", token=ADM, expect=200)
check(vol["totalCount"] >= 264, "propostas de carga criadas")
bad_vol = scalar("SELECT COUNT(*) FROM Proposals WHERE Id LIKE '61000000-%' AND (FinalPrice <= 0 OR FinalPrice <> TotalPrice - DiscountAmount OR PaymentTermsText = '' OR LaboratoryName = '')")
check(bad_vol == "0", "propostas de carga com valor final, pagamento e laboratório preenchidos")

print()
if fails:
    print(f"{len(fails)} FALHA(S)")
    sys.exit(1)
print("Todas as verificações da seed passaram.")
