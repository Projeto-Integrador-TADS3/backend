"""Documento da proposta (Fase 3): modelo de texto, congelamento, selos Anatel e Inmetro, link público e permissões."""
import os
import base64, datetime, hashlib, json, re, subprocess, urllib.request, urllib.error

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
        fails.append(f"{method} {path}: esperado {expect}, veio {status} {content[:300]}")
        print(f"FAIL {method} {path}: esperado {expect}, veio {status} {content[:300]}")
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


def content_call(method, path, body=None, token=None, expect=None):
    """Ajuste de texto da proposta como a tela faz: abre a edição (trava), salva e libera."""
    pid = re.search(r"/api/proposals/([^/]+)/document/content", path).group(1)
    held = False
    if token:
        held = call("POST", f"/api/proposals/{pid}/lock", {}, token=token)[0] == 200
    try:
        return call(method, path, body, token=token, expect=expect)
    finally:
        if held:
            call("DELETE", f"/api/proposals/{pid}/lock", token=token)


def generate_call(path, body=None, token=None, expect=None):
    """Gerar o documento como a tela faz: "usar textos atuais" (refresh) abre a edição antes."""
    pid = re.search(r"/api/proposals/([^/]+)/document/generate", path).group(1)
    held = False
    if token and body and body.get("refresh"):
        held = call("POST", f"/api/proposals/{pid}/lock", {}, token=token)[0] == 200
    try:
        return call("POST", path, body, token=token, expect=expect)
    finally:
        if held:
            call("DELETE", f"/api/proposals/{pid}/lock", token=token)


def sql_scalar(statement):
    out = subprocess.run(["docker", "exec", os.environ.get("E2E_DB_CONTAINER", "easy-e2e-mysql"), "mysql", "-uroot", "-proot", "--default-character-set=utf8mb4", "-N", "easy_e2e",
                          "-e", statement], check=True, capture_output=True, text=True).stdout.strip()
    return out


def upload(path, filename, content, content_type, token):
    boundary = "----e2eboundary"
    body = (f"--{boundary}\r\nContent-Disposition: form-data; name=\"file\"; filename=\"{filename}\"\r\n"
            f"Content-Type: {content_type}\r\n\r\n").encode() + content + f"\r\n--{boundary}--\r\n".encode()
    req = urllib.request.Request(B + path, method="PUT", data=body)
    req.add_header("Content-Type", f"multipart/form-data; boundary={boundary}")
    if token:
        req.add_header("Authorization", "Bearer " + token)
    try:
        with urllib.request.urlopen(req) as r:
            status, raw = r.status, r.read()
    except urllib.error.HTTPError as e:
        status, raw = e.code, e.read()
    try:
        return status, json.loads(raw) if raw else None
    except ValueError:
        return status, raw[:200]


# PNG 1x1 válido
PNG = base64.b64decode("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==")
PNG2 = PNG + b"\x00"  # bytes diferentes, assinatura igual (só para trocar o hash)


SEAL_ONLY_MSG = "Envie a imagem do selo Anatel ou do selo Inmetro antes de mostrar só a imagem."


def message(payload):
    return payload.get("message", "") if isinstance(payload, dict) else str(payload)


tok = {}
for role in ("comercial", "engenheiro", "admin"):
    _, r = call("POST", "/api/auth/login", {"email": f"{role}@t.com", "password": "Password123!"}, expect=200)
    tok[role] = r["token"]
COM, ENG, ADM = tok["comercial"], tok["engenheiro"], tok["admin"]

# ---- catálogo e cliente
_, man = call("POST", "/api/manufacturers", {"name": "Fab Doc"}, token=COM, expect=201)
_, ca = call("POST", "/api/criticalanalyses", {"title": "CA Doc", "content": "análise interna sigilosa", "engineerHours": 2, "technicianHours": 1}, token=COM, expect=201)
_, eq = call("POST", "/api/equipment", {"name": "Roteador", "manufacturerId": man["id"], "model": "R1", "requirement": "Ato 1",
                                        "criticalAnalysisId": ca["id"], "isActive": True, "technologies": [{"name": "Wi-Fi"}]},
             token=COM, expect=201)
_, svc = call("POST", "/api/services", {"equipmentId": eq["id"], "description": "Ensaio", "price": 100, "deadlineDays": 10, "type": 1}, token=COM, expect=201)
ITEMS = [{"equipmentId": eq["id"], "technologyId": eq["technologies"][0]["id"], "equipmentQuantity": 2,
          "sampleQuantity": 1, "serviceIds": [svc["id"]]}]
_, cli = call("POST", "/api/clients", {"name": "Cliente Doc", "cnpj": "55.555.555/0001-55", "defaultPaymentTerms": "30 DDL",
                                       "contacts": [{"name": "Dora", "email": "d@x.com", "phone": "1"}]}, token=COM, expect=201)


def new_proposal(**extra):
    _, p = call("POST", "/api/proposals", {"clientId": cli["id"], "items": ITEMS, **extra}, token=COM, expect=201)
    return p


# ---- helpers do modelo
def cl(id, title, text, required=False, default=True):
    return {"id": id, "title": title, "text": text, "isRequired": required, "isEnabledByDefault": default}


def settings_now():
    return call("GET", "/api/proposal-document-settings", token=ADM, expect=200)[1]


def put_settings(body, expect=200, version="auto", token=None):
    """Salva o modelo com a versão atual (ou a informada), como a tela faz."""
    if version == "auto":
        cur = settings_now()
        version = cur["version"] if cur["isSaved"] else None
    return call("PUT", "/api/proposal-document-settings", {**body, "version": version}, token=token or ADM, expect=expect)


# ---- permissões do modelo
call("GET", "/api/proposal-document-settings", expect=401)
call("GET", "/api/proposal-document-settings", token=COM, expect=403)
call("GET", "/api/proposal-document-settings", token=ENG, expect=403)
call("PUT", "/api/proposal-document-settings", {}, token=COM, expect=403)
call("GET", "/api/proposal-document-settings/versions", token=COM, expect=403)
call("POST", "/api/proposal-document-settings/restore", {"version": 1}, token=COM, expect=403)
call("DELETE", "/api/proposal-document-settings/logo", token=COM, expect=403)
check(upload("/api/proposal-document-settings/logo", "l.png", PNG, "image/png", COM)[0] == 403, "comercial não envia logo")
check(upload("/api/proposal-document-settings/logo", "l.png", PNG, "image/png", None)[0] == 401, "logo exige login")
call("DELETE", "/api/proposal-document-settings/seal", token=COM, expect=403)
call("DELETE", "/api/proposal-document-settings/seal", token=ENG, expect=403)
call("DELETE", "/api/proposal-document-settings/seal", expect=401)
check(upload("/api/proposal-document-settings/seal", "s.png", PNG, "image/png", COM)[0] == 403, "comercial não envia o selo")
check(upload("/api/proposal-document-settings/seal", "s.png", PNG, "image/png", ENG)[0] == 403, "engenheiro não envia o selo")
check(upload("/api/proposal-document-settings/seal", "s.png", PNG, "image/png", None)[0] == 401, "selo exige login")
call("DELETE", "/api/proposal-document-settings/inmetro-seal", token=COM, expect=403)
call("DELETE", "/api/proposal-document-settings/inmetro-seal", token=ENG, expect=403)
call("DELETE", "/api/proposal-document-settings/inmetro-seal", expect=401)
check(upload("/api/proposal-document-settings/inmetro-seal", "s.png", PNG, "image/png", COM)[0] == 403, "comercial não envia o selo Inmetro")
check(upload("/api/proposal-document-settings/inmetro-seal", "s.png", PNG, "image/png", ENG)[0] == 403, "engenheiro não envia o selo Inmetro")
check(upload("/api/proposal-document-settings/inmetro-seal", "s.png", PNG, "image/png", None)[0] == 401, "selo Inmetro exige login")

_, s0 = call("GET", "/api/proposal-document-settings", token=ADM, expect=200)
check(s0["isSaved"] is False and s0["isConfigured"] is False and s0["version"] == 0, "sem modelo salvo: devolve padrão, não configurado")
check(s0["validityDays"] == 30 and s0["defaultValidityDays"] == 30, "validade padrão de 30 dias")
pt0 = s0["texts"]["pt"]
check("{cliente}" in pt0["intro"] and len(pt0["clauses"]) == 7, "padrão: abertura com campos e 7 cláusulas")
check(all(c["title"] and c["text"] and c["id"] for c in pt0["clauses"]), "cláusulas padrão têm id, título e texto")
check({c["id"] for c in pt0["clauses"] if c["isRequired"]} == {"validity", "prices"}, "validade e valores são obrigatórias por padrão")
check(s0["texts"]["en"]["clauses"][0]["title"] == "Proposal validity", "cláusulas padrão em inglês")
check(pt0 == s0["defaultTexts"]["pt"], "padrões ficam disponíveis para restaurar")
check("Frete" not in json.dumps(s0, ensure_ascii=False), "padrão não fala de frete")
check("cliente" in s0["allowedTokens"] and "validade" in s0["allowedTokens"], "lista de campos permitidos")
check(s0["signatories"] == [] and s0["logoDataUrl"] == "", "sem responsáveis técnicos nem logo por padrão")
check(s0["sealDataUrl"] == "" and s0["sealImageOnly"] is False, "sem imagem do selo por padrão, e a opção \"só a imagem\" desligada")
check(s0["inmetroSealDataUrl"] == "", "sem imagem do selo Inmetro por padrão")

# ---- documento antes de configurar a empresa
p_early = new_proposal()
_, d_early = call("GET", f"/api/proposals/{p_early['id']}/document", token=COM, expect=200)
check(d_early["isFrozen"] is False and d_early["isConfigured"] is False, "prévia funciona sem configuração, marcada como não configurada")
check(len(d_early["template"]["texts"]["clauses"]) == 7 and d_early["override"] is None, "prévia traz as cláusulas padrão e nenhum ajuste")
st, err = generate_call(f"/api/proposals/{p_early['id']}/document/generate", {}, token=COM)
check(st == 400 and "Modelo da proposta" in message(err), "gerar PDF sem empresa configurada → 400 com orientação")
st, err = content_call("PUT", f"/api/proposals/{p_early['id']}/document/content", {"intro": "x"}, token=COM)
check(st == 400 and "Modelo da proposta" in message(err), "ajustar textos sem empresa configurada → 400 com orientação")
_, ev_early = call("GET", f"/api/proposals/{p_early['id']}", token=COM, expect=200)
check(not any(e["type"].startswith("Document") for e in ev_early["events"]), "tentativas recusadas não registram evento")
call("POST", f"/api/proposals/{p_early['id']}/share-link", token=COM, expect=200)
_, d_early2 = call("GET", f"/api/proposals/{p_early['id']}/document", token=COM, expect=200)
check(d_early2["isFrozen"] is False, "link do cliente sem empresa configurada não congela nada")
_, link_early = call("POST", f"/api/proposals/{p_early['id']}/share-link", token=COM, expect=200)
st, err = call("GET", f"/api/public/proposals/{link_early['token']}/document")
check(st == 409 and "ainda não está disponível" in message(err), "documento público sem configuração → 409 com mensagem ao cliente")

# ---- permissões do documento
call("GET", f"/api/proposals/{p_early['id']}/document", expect=401)
call("GET", f"/api/proposals/{p_early['id']}/document", token=ENG, expect=403)
generate_call(f"/api/proposals/{p_early['id']}/document/generate", {}, token=ENG, expect=403)
content_call("PUT", f"/api/proposals/{p_early['id']}/document/content", {"intro": "x"}, token=ENG, expect=403)
content_call("DELETE", f"/api/proposals/{p_early['id']}/document/content", token=ENG, expect=403)
content_call("PUT", f"/api/proposals/{p_early['id']}/document/content", {"intro": "x"}, expect=401)
call("GET", "/api/proposals/00000000-0000-0000-0000-000000000000/document", token=COM, expect=404)
call("POST", "/api/proposals/00000000-0000-0000-0000-000000000000/document/generate", {}, token=COM, expect=404)
call("PUT", "/api/proposals/00000000-0000-0000-0000-000000000000/document/content", {"intro": "x"}, token=COM, expect=404)

# ---- modelo para o comercial (leitura) e ajuste na criação, com a empresa ainda não configurada
call("GET", "/api/proposal-document-template", expect=401)
call("GET", "/api/proposal-document-template", token=ENG, expect=403)
_, tpl_early = call("GET", "/api/proposal-document-template", token=COM, expect=200)
call("GET", "/api/proposal-document-template", token=ADM, expect=200)
check(tpl_early["isConfigured"] is False and len(tpl_early["texts"]["pt"]["clauses"]) == 7 and len(tpl_early["texts"]["en"]["clauses"]) == 7,
      "modelo para o comercial sem configuração: textos padrão nos dois idiomas, marcado como não configurado")
check("cliente" in tpl_early["allowedTokens"] and tpl_early["signatories"] == [], "modelo para o comercial traz os campos permitidos")
check(not any("dataurl" in k for k in keys(tpl_early)) and not any(k in keys(tpl_early) for k in ("price", "totalprice", "finalprice")),
      "modelo para o comercial não traz imagens nem valores")

def count_proposals():
    return len(call("GET", "/api/proposals?includeSuperseded=true", token=ADM, expect=200)[1])

oc0 = lambda id, title, text, enabled=True, custom=False: {"id": id, "title": title, "text": text, "enabled": enabled, "isCustom": custom}
early_clauses = [oc0(c["id"], c["title"], c["text"], c["isEnabledByDefault"]) for c in tpl_early["texts"]["pt"]["clauses"]]
p_early_ov = new_proposal(documentOverride={"intro": "Abertura antes de configurar", "clauses": early_clauses[:-1] + [oc0("extra", "Extra", "Texto extra", True, True)]})
_, d_early_ov = call("GET", f"/api/proposals/{p_early_ov['id']}/document", token=COM, expect=200)
check(d_early_ov["override"] and d_early_ov["override"]["intro"] == "Abertura antes de configurar" and d_early_ov["isFrozen"] is False,
      "ajuste na criação funciona com a empresa ainda não configurada (nada é congelado)")

# ---- validações do modelo
CLAUSES_PT = [cl("validity", "Validade", "{validade_dias} dias", required=True), cl("prazo", "Prazo", "Conforme {codigo}"),
              cl("opcional", "Opcional", "Só quando combinado", default=False)]
CLAUSES_EN = [cl("validity", "Validity", "{validade_dias} days", required=True), cl("prazo", "Lead time", "As per {codigo}")]
GOOD = {
    "legalName": "Laboratório Teste Ltda", "tradeName": "Lab Teste", "cnpj": "11.222.333/0001-44", "stateRegistration": "123",
    "address": "Rua A, 1", "phone": "11 4000-0000", "email": "Contato@Lab.com", "website": "lab.com.br",
    "accreditation": "ISO 17025", "validityDays": 45,
    "texts": {
        "pt": {"intro": "Olá {contato} da {cliente}.\r\n\r\nSegundo parágrafo.", "clauses": CLAUSES_PT,
               "anatelNotice": "Aviso Anatel de {codigo}", "closing": "Atenciosamente, {responsavel} / {emissor} em {data}"},
        "en": {"intro": "Hello {contato} at {cliente}.", "clauses": CLAUSES_EN, "anatelNotice": "Anatel notice", "closing": "Regards"},
    },
    "signatories": [{"name": "  Eng. Ana  ", "title": "Responsável técnico", "registration": "CREA-SP 123"},
                    {"name": "Téc. Bruno", "title": "", "registration": ""}],
}
bad = lambda **kw: {**GOOD, **kw}
badset = lambda lang="pt", **kw: {**GOOD, "texts": {**GOOD["texts"], lang: {**GOOD["texts"][lang], **kw}}}
st, err = put_settings(badset(intro="Oi {nome_inexistente}"), expect=None)
check(st == 400 and "nome_inexistente" in message(err), "campo desconhecido no texto → 400 citando o campo")
put_settings(badset("en", closing="x {y}"), expect=400)
put_settings(badset(intro="a" * 4001), expect=400)
st, err = put_settings(badset(clauses=[cl("a", "T {errado}", "texto")]), expect=None)
check(st == 400 and "errado" in message(err), "campo desconhecido no título da cláusula → 400")
put_settings(badset(clauses=[cl("a", "T", "texto {errado}")]), expect=400)
put_settings(badset(clauses=[cl("a", "T", "   ")]), expect=400)
put_settings(badset(clauses=[cl("a", "T", "x" * 2001)]), expect=400)
put_settings(badset(clauses=[cl("a", "T" * 121, "x")]), expect=400)
put_settings(badset(clauses=[cl("a", "T", "x"), cl("a", "U", "y")]), expect=400)
put_settings(badset(clauses=[cl("id inválido!", "T", "x")]), expect=400)
put_settings(badset(clauses=[cl("", "T", "x")]), expect=400)
put_settings(badset(clauses=[cl(f"c{i}", "T", "x") for i in range(31)]), expect=400)
put_settings(bad(validityDays=0), expect=400)
put_settings(bad(validityDays=366), expect=400)
put_settings(bad(email="sem-arroba"), expect=400)
put_settings(bad(email="a b@x.com"), expect=400)
put_settings(bad(legalName="x" * 161), expect=400)
put_settings(bad(signatories=[{"name": "  ", "title": "x", "registration": ""}]), expect=400)
put_settings(bad(signatories=[{"name": f"R{i}", "title": "", "registration": ""} for i in range(7)]), expect=400)
put_settings(bad(signatories=[{"name": "N" * 121, "title": "", "registration": ""}]), expect=400)
_, still = call("GET", "/api/proposal-document-settings", token=ADM, expect=200)
check(still["isSaved"] is False, "validações recusadas não gravam nada")

# ---- enviar a logo antes de salvar o modelo pela primeira vez (sem versão) funciona
st, first_logo = upload("/api/proposal-document-settings/logo", "l.png", PNG, "image/png", ADM)
check(st == 200 and first_logo["isSaved"] is True and first_logo["version"] == 1 and first_logo["isConfigured"] is False,
      "logo antes do primeiro salvamento: cria o modelo (versão 1), ainda não configurado")
call("DELETE", "/api/proposal-document-settings/logo?version=1", token=ADM, expect=200)
sql("DELETE FROM EntityVersions WHERE EntityName = 'ProposalDocumentSettings'")
sql("DELETE FROM ProposalDocumentSettings")
check(settings_now()["isSaved"] is False, "estado limpo de novo para os próximos testes")
_, nothing = call("DELETE", "/api/proposal-document-settings/logo", token=ADM, expect=200)
check(nothing["isSaved"] is False, "remover logo sem modelo salvo não cria registro")
_, nothing_seal = call("DELETE", "/api/proposal-document-settings/seal", token=ADM, expect=200)
check(nothing_seal["isSaved"] is False, "remover selo sem modelo salvo não cria registro")
_, nothing_inm = call("DELETE", "/api/proposal-document-settings/inmetro-seal", token=ADM, expect=200)
check(nothing_inm["isSaved"] is False, "remover selo Inmetro sem modelo salvo não cria registro")
st, first_seal = upload("/api/proposal-document-settings/seal", "s.png", PNG, "image/png", ADM)
check(st == 200 and first_seal["isSaved"] is True and first_seal["version"] == 1 and first_seal["isConfigured"] is False
      and first_seal["sealDataUrl"].startswith("data:image/png;base64,") and first_seal["logoDataUrl"] == "",
      "selo antes do primeiro salvamento: cria o modelo (versão 1), sem mexer na logo")
st, err = put_settings(bad(sealImageOnly=True), expect=None, version=1)
check(st == 200 and err["sealImageOnly"] is True and err["sealDataUrl"], "com imagem enviada, \"só a imagem\" é aceito")
sql("DELETE FROM EntityVersions WHERE EntityName = 'ProposalDocumentSettings'")
sql("DELETE FROM ProposalDocumentSettings")
check(settings_now()["isSaved"] is False, "estado limpo de novo (depois do selo) para os próximos testes")

st, err = put_settings(bad(sealImageOnly=True), expect=None)
check(st == 400 and message(err) == SEAL_ONLY_MSG, "só a imagem sem imagem do selo (modelo novo) → 400")
check(settings_now()["isSaved"] is False, "a recusa não cria o modelo")

# ---- empresa sem CNPJ: salva, mas segue "não configurada"
_, partial = put_settings(bad(cnpj=""), expect=200)
check(partial["isSaved"] is True and partial["isConfigured"] is False and partial["version"] == 1, "sem CNPJ: salva (versão 1) e continua não configurada")
generate_call(f"/api/proposals/{p_early['id']}/document/generate", {}, token=COM, expect=400)

# ---- modelo completo, com controle de versão
_, saved = put_settings(GOOD, expect=200)
check(saved["isConfigured"] is True and saved["version"] == 2 and saved["updatedByName"] == "Admin Teste", "modelo salvo e configurado (versão 2)")
check(saved["email"] == "contato@lab.com", "e-mail em minúsculas")
check(saved["signatories"][0]["name"] == "Eng. Ana", "nome do responsável sem espaços sobrando")
check("\r" not in saved["texts"]["pt"]["intro"], "quebras de linha normalizadas")
check([c["id"] for c in saved["texts"]["pt"]["clauses"]] == ["validity", "prazo", "opcional"], "cláusulas na ordem cadastrada")
check(saved["texts"]["pt"]["clauses"][2]["isEnabledByDefault"] is False, "cláusula opcional começa desligada")
forced = put_settings(badset(clauses=[cl("r", "Obrig", "x", required=True, default=False)]), expect=200)[1]
check(forced["texts"]["pt"]["clauses"][0]["isEnabledByDefault"] is True, "cláusula obrigatória é sempre ligada por padrão")
call("PUT", "/api/proposal-document-settings", {**GOOD, "version": 1}, token=ADM, expect=409)
st, err = call("PUT", "/api/proposal-document-settings", {**GOOD}, token=ADM)
check(st == 409 and "outra pessoa" in message(err), "salvar sem informar a versão (ou com versão velha) → 409")
_, v_ok = put_settings(GOOD, expect=200)
check(v_ok["version"] == 4, "salvar com a versão atual cria a próxima")
_, again = put_settings(badset(anatelNotice=""), expect=200)
check(again["texts"]["pt"]["anatelNotice"] == "", "texto esvaziado de propósito continua vazio (não volta ao padrão)")
_, no_clauses = put_settings(badset(clauses=[]), expect=200)
check(no_clauses["texts"]["pt"]["clauses"] == [], "lista de cláusulas vazia é aceita e continua vazia")
put_settings(GOOD, expect=200)

# ---- histórico de versões e restauração
_, vers = call("GET", "/api/proposal-document-settings/versions", token=ADM, expect=200)
nums = [v["version"] for v in vers]
check(nums == sorted(nums, reverse=True) and nums[0] == settings_now()["version"], f"histórico em ordem decrescente até a versão atual ({nums[:4]})")
check(all(v["changedByUserName"] == "Admin Teste" and v["changedAt"] for v in vers), "histórico registra quem e quando")
v_first_complete = next(v for v in vers if v["snapshot"]["cnpj"] == "11.222.333/0001-44" and v["version"] == 2)
check(v_first_complete["snapshot"]["legalName"] == "Laboratório Teste Ltda", "versão guarda o conteúdo da época")
check("logoData" not in json.dumps(vers) and "logoSha256" in vers[0]["snapshot"], "histórico guarda só o hash da logo, nunca a imagem")

cur = settings_now()
_, restored = call("POST", "/api/proposal-document-settings/restore", {"version": 3, "currentVersion": cur["version"]}, token=ADM, expect=200)
check(restored["version"] == cur["version"] + 1, "restaurar cria uma versão nova, sem apagar as antigas")
check(restored["texts"]["pt"]["clauses"][0]["id"] == "r", "conteúdo restaurado é o da versão pedida")
_, vers2 = call("GET", "/api/proposal-document-settings/versions", token=ADM, expect=200)
check(len(vers2) == len(vers) + 1, "histórico só cresce")
call("POST", "/api/proposal-document-settings/restore", {"version": 999, "currentVersion": restored["version"]}, token=ADM, expect=404)
call("POST", "/api/proposal-document-settings/restore", {"version": 2, "currentVersion": 1}, token=ADM, expect=409)
call("POST", "/api/proposal-document-settings/restore", {"version": 2}, token=ADM, expect=409)
call("POST", "/api/proposal-document-settings/restore", {"version": 2, "currentVersion": restored["version"]}, token=ADM, expect=200)
put_settings(GOOD, expect=200)

# ---- logo
cur = settings_now()
st, _ = upload(f"/api/proposal-document-settings/logo?version={cur['version']}", "l.gif", b"GIF89a" + b"\x00" * 20, "image/gif", ADM)
check(st == 400, "GIF é recusado")
st, _ = upload(f"/api/proposal-document-settings/logo?version={cur['version']}", "fake.png", b"isto nao e uma imagem" * 5, "image/png", ADM)
check(st == 400, "arquivo de texto com nome e tipo de PNG é recusado (confere o conteúdo)")
st, _ = upload(f"/api/proposal-document-settings/logo?version={cur['version']}", "svg.png", b"<svg xmlns='http://www.w3.org/2000/svg'><script>alert(1)</script></svg>", "image/png", ADM)
check(st == 400, "SVG disfarçado é recusado")
st, _ = upload(f"/api/proposal-document-settings/logo?version={cur['version']}", "big.png", PNG + b"\x00" * (300 * 1024), "image/png", ADM)
check(st == 400, "logo acima de 256 KB é recusada")
st, _ = upload(f"/api/proposal-document-settings/logo?version={cur['version']}", "vazio.png", b"", "image/png", ADM)
check(st == 400, "arquivo vazio é recusado")
st, _ = upload("/api/proposal-document-settings/logo?version=1", "l.png", PNG, "image/png", ADM)
check(st == 409, "logo com versão velha → 409")
st, logo1 = upload(f"/api/proposal-document-settings/logo?version={cur['version']}", "l.png", PNG, "image/png", ADM)
check(st == 200 and logo1["logoDataUrl"].startswith("data:image/png;base64,"), "PNG válido é aceito e volta como data URL")
check(logo1["version"] == cur["version"] + 1, "enviar logo cria uma versão")
_, vers3 = call("GET", "/api/proposal-document-settings/versions", token=ADM, expect=200)
check(vers3[0]["snapshot"]["logoSha256"] and vers3[0]["snapshot"]["logoSha256"] != vers3[1]["snapshot"]["logoSha256"], "histórico registra a troca de logo pelo hash")

# link enviado antes de a empresa estar configurada: o cliente só vê o documento depois de congelado
st, err = call("GET", f"/api/public/proposals/{link_early['token']}/document")
check(st == 409, "empresa configurada depois do link: o cliente não vê o modelo vivo, só o documento congelado")
generate_call(f"/api/proposals/{p_early['id']}/document/generate", {}, token=COM, expect=200)
call("GET", f"/api/public/proposals/{link_early['token']}/document", expect=200)
check(call("GET", f"/api/proposals/{p_early['id']}/document", token=COM, expect=200)[1]["isShared"] is True, "link enviado marca a revisão como enviada mesmo sem congelar")

# ---- gerar: congela (com logo), registra evento, conta gerações
today_br = (datetime.datetime.now(datetime.timezone.utc) - datetime.timedelta(hours=3)).date()
p_seal = new_proposal(deliverables=[1, 3, 4])
check(p_seal["deliverables"] == [1, 3, 4], "Certificado Anatel (4) é um entregável válido")
_, filt = call("GET", "/api/proposals/list?deliverable=4&pageSize=50", token=COM, expect=200)
check(any(i["id"] == p_seal["id"] for i in filt["items"]), "filtro por entregável Certificado Anatel")
_, csv_ok = call("GET", "/api/proposals/export", token=COM, expect=200)
call("POST", "/api/proposals", {"clientId": cli["id"], "items": ITEMS, "deliverables": [9]}, token=COM, expect=400)
p_inm = new_proposal(deliverables=[5, 1])
check(p_inm["deliverables"] == [1, 5], "Selo Inmetro (5) é um entregável válido, independente do Anatel")
_, filt5 = call("GET", "/api/proposals/list?deliverable=5&pageSize=50", token=COM, expect=200)
check(any(i["id"] == p_inm["id"] for i in filt5["items"]) and all(5 in i["deliverables"] for i in filt5["items"]), "filtro por entregável Selo Inmetro")
_, filt53 = call("GET", "/api/proposals/list?deliverable=5&deliverable=3&pageSize=50", token=COM, expect=200)
check(all({3, 5} <= set(i["deliverables"]) for i in filt53["items"]) and not any(i["id"] == p_inm["id"] for i in filt53["items"]), "filtro repetido (5 e 3) exige os dois")
_, csv5 = call("GET", "/api/proposals/export?deliverable=5", token=COM, expect=200, raw=True)
check("Selo Inmetro" in csv5.decode("utf-8-sig"), "CSV traduz o entregável Selo Inmetro")
check(call("GET", f"/api/proposals/{p_inm['id']}/document", token=COM, expect=200)[1]["proposal"]["deliverables"] == [1, 5], "documento traz o Selo Inmetro quando a proposta o inclui")
_, d_prev = call("GET", f"/api/proposals/{p_seal['id']}/document", token=COM, expect=200)
check(d_prev["isFrozen"] is False and d_prev["isConfigured"] is True and d_prev["generatedCount"] == 0, "antes de gerar: prévia com textos atuais")
check(d_prev["template"]["legalName"] == "Laboratório Teste Ltda" and d_prev["template"]["validityDays"] == 45, "prévia usa o modelo atual")
check(d_prev["template"]["logoDataUrl"] == logo1["logoDataUrl"] and d_prev["template"]["logoSha256"], "documento traz a logo")
check(set(d_prev["allowedTokens"]) == set(settings_now()["allowedTokens"]), "o documento informa os campos permitidos nos textos")
check(d_prev["proposal"]["deliverables"] == [1, 3, 4], "documento traz Selo e Certificado Anatel quando a proposta os inclui")
check(d_prev["validUntil"] == (today_br + datetime.timedelta(days=45)).isoformat(), f"validade = emissão + 45 dias ({d_prev['validUntil']})")
check([s["name"] for s in d_prev["template"]["signatories"]] == ["Eng. Ana", "Téc. Bruno"], "responsáveis técnicos na ordem cadastrada")
check(d_prev["proposal"]["issuedBy"] == "Comercial Teste" and d_prev["proposal"]["issuedByEmail"] == "comercial@t.com", "responsável comercial = quem emitiu")

_, g1 = generate_call(f"/api/proposals/{p_seal['id']}/document/generate", {}, token=COM, expect=200)
check(g1["isFrozen"] is True and g1["frozenAt"] and g1["generatedCount"] == 1, "gerar congela o modelo e conta 1 geração")
check(g1["lastGeneratedBy"] == "Comercial Teste" and g1["lastGeneratedAt"], "registra quem gerou e quando")
_, full = call("GET", f"/api/proposals/{p_seal['id']}", token=COM, expect=200)
check([e["type"] for e in full["events"]].count("DocumentGenerated") == 1, "evento DocumentGenerated na linha do tempo")
_, g2 = generate_call(f"/api/proposals/{p_seal['id']}/document/generate", None, token=COM, expect=200)
check(g2["generatedCount"] == 2 and g2["frozenAt"] == g1["frozenAt"], "gerar de novo não muda o congelamento e conta 2")

check(sql_scalar("SELECT COUNT(*) FROM Proposals WHERE DocumentSnapshotJson LIKE '%data:image%'") == "0", "o documento congelado guarda só o hash da logo, não a imagem")
check(int(sql_scalar("SELECT COUNT(*) FROM DocumentLogos")) == 1, "a imagem fica uma vez só, na tabela de logos")

# ---- mudar o modelo (e a logo) depois não altera proposta já gerada
cur = settings_now()
put_settings({**GOOD, "legalName": "Outro Nome SA", "validityDays": 10,
              "texts": {**GOOD["texts"], "pt": {**GOOD["texts"]["pt"], "intro": "Texto NOVO",
                                               "clauses": [cl("validity", "Validade", "{validade_dias} dias", required=True), cl("nova", "Nova", "Cláusula nova")]}}}, expect=200)
upload(f"/api/proposal-document-settings/logo?version={settings_now()['version']}", "l2.png", PNG2, "image/png", ADM)
_, d_frozen = call("GET", f"/api/proposals/{p_seal['id']}/document", token=COM, expect=200)
check(d_frozen["template"]["legalName"] == "Laboratório Teste Ltda" and "NOVO" not in d_frozen["template"]["texts"]["intro"], "documento gerado mantém o texto congelado")
check([c["id"] for c in d_frozen["template"]["texts"]["clauses"]] == ["validity", "prazo", "opcional"], "cláusulas congeladas não mudam")
check(d_frozen["template"]["logoDataUrl"] == logo1["logoDataUrl"], "logo congelada não muda quando a logo do modelo é trocada")
check(d_frozen["template"]["validityDays"] == 45 and d_frozen["validUntil"] == d_prev["validUntil"], "validade congelada também")
check(d_frozen["templateChangedSinceFrozen"] is True and d_frozen["canRefresh"] is True, "avisa que o modelo mudou e que dá para atualizar")

p_new = new_proposal()
_, d_new = call("GET", f"/api/proposals/{p_new['id']}/document", token=COM, expect=200)
check(d_new["template"]["legalName"] == "Outro Nome SA" and "NOVO" in d_new["template"]["texts"]["intro"], "proposta ainda não gerada usa o modelo novo")

_, g_ref = generate_call(f"/api/proposals/{p_seal['id']}/document/generate", {"refresh": True}, token=COM, expect=200)
check(g_ref["template"]["legalName"] == "Outro Nome SA" and g_ref["templateChangedSinceFrozen"] is False, "atualizar traz o modelo atual")
check([c["id"] for c in g_ref["template"]["texts"]["clauses"]] == ["validity", "nova"], "atualizar traz as cláusulas atuais")
check(g_ref["frozenAt"] != g1["frozenAt"] and g_ref["generatedCount"] == 3, "atualizar muda a data de congelamento e conta como geração")
_, full2 = call("GET", f"/api/proposals/{p_seal['id']}", token=COM, expect=200)
check(len([e for e in full2["events"] if e["type"] == "DocumentGenerated" and e["toValue"] == "refreshed"]) == 1, "evento de atualização identificado na linha do tempo")
put_settings(GOOD, expect=200)

# ---- ajuste por proposta (comercial)
p_ov = new_proposal(deliverables=[1, 3])
generate_call(f"/api/proposals/{p_ov['id']}/document/generate", {}, token=COM, expect=200)
_, base = call("GET", f"/api/proposals/{p_ov['id']}/document", token=COM, expect=200)
base_clauses = base["template"]["texts"]["clauses"]
check([c["id"] for c in base_clauses] == ["validity", "prazo", "opcional"] and base["override"] is None, "proposta nova: cláusulas do modelo, sem ajuste")
oc = lambda id, title, text, enabled=True, custom=False: {"id": id, "title": title, "text": text, "enabled": enabled, "isCustom": custom}
std = [oc(c["id"], c["title"], c["text"], c["isEnabledByDefault"]) for c in base_clauses]

# igual ao modelo → nada é gravado
_, same = content_call("PUT", f"/api/proposals/{p_ov['id']}/document/content", {"clauses": std, "intro": GOOD["texts"]["pt"]["intro"].replace("\r\n", "\n")}, token=COM, expect=200)
check(same["override"] is None, "ajuste idêntico ao modelo é descartado")

edited = [std[0], oc("prazo", "Prazo", "Prazo combinado: 5 dias úteis"), oc("opcional", "Opcional", "Só quando combinado", True), oc("x1", "Garantia", "90 dias de garantia dos serviços", True, True)]
_, ov = content_call("PUT", f"/api/proposals/{p_ov['id']}/document/content", {"intro": "Abertura só desta proposta", "clauses": edited}, token=COM, expect=200)
o = ov["override"]
check(o and o["intro"] == "Abertura só desta proposta" and o["closing"] is None and o["anatelNotice"] is None, "ajuste guarda só o que mudou")
check([c["id"] for c in o["clauses"]] == ["validity", "prazo", "opcional", "x1"] and o["clauses"][3]["isCustom"] is True, "cláusula nova fica marcada como só desta proposta")
check(o["updatedByName"] == "Comercial Teste" and o["updatedAt"], "ajuste registra quem e quando")
check(ov["template"]["texts"]["clauses"] == base_clauses, "o modelo congelado não é alterado pelo ajuste")
_, evs = call("GET", f"/api/proposals/{p_ov['id']}", token=COM, expect=200)
check([e["toValue"] for e in evs["events"] if e["type"] == "DocumentEdited"] == ["edited"], "só o ajuste real gera evento; salvar igual ao modelo não registra nada")
call("GET", f"/api/proposals/{p_ov['id']}", token=ENG, expect=200)

# cláusula obrigatória é só aviso: Comercial e Admin podem desligar, alterar e tirar da lista
off = [oc("validity", "Validade", "{validade_dias} dias", False)] + std[1:]
_, com_off = content_call("PUT", f"/api/proposals/{p_ov['id']}/document/content", {"clauses": off}, token=COM, expect=200)
check(com_off["override"]["clauses"][0]["enabled"] is False, "comercial pode desligar cláusula obrigatória só nesta proposta")
alt = [oc("validity", "Validade", "Texto alterado")] + std[1:]
_, com_alt = content_call("PUT", f"/api/proposals/{p_ov['id']}/document/content", {"clauses": alt}, token=COM, expect=200)
check(com_alt["override"]["clauses"][0]["text"] == "Texto alterado", "comercial pode alterar o texto de cláusula obrigatória")
_, com_rm = content_call("PUT", f"/api/proposals/{p_ov['id']}/document/content", {"clauses": std[1:]}, token=COM, expect=200)
check(next(c for c in com_rm["override"]["clauses"] if c["id"] == "validity")["enabled"] is False,
      "cláusula obrigatória tirada da lista volta desligada, nunca some em silêncio")
_, tpl = call("GET", f"/api/proposals/{p_ov['id']}/document", token=COM, expect=200)
check(next(c for c in tpl["template"]["texts"]["clauses"] if c["id"] == "validity")["isRequired"] is True,
      "o modelo continua marcando a cláusula como obrigatória (só avisa)")
_, admin_ov = content_call("PUT", f"/api/proposals/{p_ov['id']}/document/content", {"clauses": alt}, token=ADM, expect=200)
check(admin_ov["override"]["clauses"][0]["text"] == "Texto alterado", "Admin pode alterar cláusula obrigatória")
_, admin_off = content_call("PUT", f"/api/proposals/{p_ov['id']}/document/content", {"clauses": [oc("validity", "Validade", "{validade_dias} dias", False)] + std[1:]}, token=ADM, expect=200)
check(admin_off["override"]["clauses"][0]["enabled"] is False, "Admin pode desligar cláusula obrigatória (e ela fica desligada)")
content_call("PUT", f"/api/proposals/{p_ov['id']}/document/content", {"intro": "Abertura só desta proposta", "clauses": edited}, token=COM, expect=200)
# lista sem uma cláusula do modelo: ela volta desligada, nunca some em silêncio
_, missing = content_call("PUT", f"/api/proposals/{p_ov['id']}/document/content", {"clauses": [std[0], std[2]]}, token=COM, expect=200)
back = next(c for c in missing["override"]["clauses"] if c["id"] == "prazo")
check(back["enabled"] is False and back["isCustom"] is False, "cláusula do modelo que não veio na lista é mantida, desligada")
content_call("PUT", f"/api/proposals/{p_ov['id']}/document/content", {"intro": "Abertura só desta proposta", "clauses": edited}, token=COM, expect=200)

# validações do ajuste
put = lambda body, expect: content_call("PUT", f"/api/proposals/{p_ov['id']}/document/content", body, token=COM, expect=expect)
put({"intro": "Olá {inexistente}"}, 400)
put({"intro": "a" * 4001}, 400)
put({"clauses": std + [oc("x1", "A", "b", True, True), oc("x1", "C", "d", True, True)]}, 400)
put({"clauses": std + [oc("novo", "Sem texto", "  ", True, True)]}, 400)
put({"clauses": std + [oc("id inválido", "T", "x", True, True)]}, 400)
put({"clauses": std + [oc("novo", "T {errado}", "x", True, True)]}, 400)
put({"clauses": std + [oc(f"n{i}", "T", "x", True, True) for i in range(30)]}, 400)
_, still_ov = call("GET", f"/api/proposals/{p_ov['id']}/document", token=COM, expect=200)
check(still_ov["override"]["intro"] == "Abertura só desta proposta" and len(still_ov["override"]["clauses"]) == 4, "ajuste recusado não altera o que já estava salvo")

# o cliente vê o resultado final, sem dados do editor; depois do link enviado o texto trava
p_shared = new_proposal(deliverables=[3])
generate_call(f"/api/proposals/{p_shared['id']}/document/generate", {}, token=COM, expect=200)
content_call("PUT", f"/api/proposals/{p_shared['id']}/document/content", {"clauses": [oc("validity", "Validade", "{validade_dias} dias", True)] + [oc(c["id"], c["title"], c["text"], c["isEnabledByDefault"]) for c in base_clauses[1:]] + [oc("x1", "Garantia", "90 dias de garantia dos serviços", True, True)]}, token=COM, expect=200)
_, before_link = call("GET", f"/api/proposals/{p_shared['id']}/document", token=COM, expect=200)
check(before_link["isShared"] is False and before_link["canRefresh"] is True, "antes do link: texto editável")
_, link_ov = call("POST", f"/api/proposals/{p_shared['id']}/share-link", token=COM, expect=200)
_, pub_ov = call("GET", f"/api/public/proposals/{link_ov['token']}/document", expect=200)
check(pub_ov["override"]["clauses"][-1]["title"] == "Garantia" and pub_ov["override"]["updatedByName"] == "" and pub_ov["override"]["updatedAt"] is None,
      "documento público traz as cláusulas ajustadas sem mostrar quem editou")
_, after_link = call("GET", f"/api/proposals/{p_shared['id']}/document", token=COM, expect=200)
check(after_link["isShared"] is True and after_link["canRefresh"] is False, "depois do link enviado: texto travado")
st, err = content_call("PUT", f"/api/proposals/{p_shared['id']}/document/content", {"intro": "tarde demais"}, token=COM)
check(st == 400 and "link" in message(err) and "revisão" in message(err), "ajustar texto depois do link → 400 mandando criar revisão")
st, err = content_call("DELETE", f"/api/proposals/{p_shared['id']}/document/content", token=COM)
check(st == 400, "restaurar o modelo depois do link também é recusado")
st, err = generate_call(f"/api/proposals/{p_shared['id']}/document/generate", {"refresh": True}, token=COM)
check(st == 400 and "link" in message(err), "usar textos atuais depois do link → 400")
generate_call(f"/api/proposals/{p_shared['id']}/document/generate", {}, token=COM, expect=200)
call("POST", f"/api/proposals/{p_shared['id']}/lock", {}, token=COM, expect=200)
_, rev_shared = call("POST", f"/api/proposals/{p_shared['id']}/revisions", {"items": ITEMS, "revisionReason": "novo texto"}, token=COM, expect=201)
call("DELETE", f"/api/proposals/{p_shared['id']}/lock", token=COM)
_, d_rev_shared = call("GET", f"/api/proposals/{rev_shared['id']}/document", token=COM, expect=200)
check(d_rev_shared["isShared"] is False and d_rev_shared["canRefresh"] is True, "a revisão nova volta a ser editável")
check(d_rev_shared["override"]["clauses"][-1]["title"] == "Garantia", "e herda os ajustes da anterior")

# cliente baixa o PDF: evento na linha do tempo (sem repetir a cada clique)
call("POST", f"/api/public/proposals/{link_ov['token']}/document/downloaded", {"decidedBy": "Dora"}, expect=204)
call("POST", f"/api/public/proposals/{link_ov['token']}/document/downloaded", {"decidedBy": "Dora"}, expect=204)
call("POST", "/api/public/proposals/token-invalido/document/downloaded", {}, expect=404)
_, ev_dl = call("GET", f"/api/proposals/{p_shared['id']}", token=COM, expect=200)
dl = [e for e in ev_dl["events"] if e["type"] == "DocumentDownloaded"]
check(len(dl) == 1 and dl[0]["userName"] == "Cliente (Dora)", "download do cliente vira um evento só (anti-repetição) com o nome informado")

# só uma pessoa edita por vez: sem a edição aberta, ninguém grava
path_ov = f"/api/proposals/{p_ov['id']}/document/content"
st, err = call("PUT", path_ov, {"intro": "sem abrir a edição"}, token=COM)
check(st == 409 and "Abra a edição" in message(err), "gravar ajuste sem a edição aberta → 409 com orientação")
call("POST", f"/api/proposals/{p_ov['id']}/lock", {}, token=ADM, expect=200)
st, err = call("PUT", path_ov, {"intro": "tentando"}, token=COM)
check(st == 409, "ajustar texto com a proposta em edição por outra pessoa → 409")
call("POST", f"/api/proposals/{p_ov['id']}/lock", {}, token=COM, expect=409)
call("DELETE", f"/api/proposals/{p_ov['id']}/lock", token=ADM)
call("POST", f"/api/proposals/{p_ov['id']}/lock", {}, token=COM, expect=200)
st, err = call("PUT", path_ov, {"intro": "Abertura só desta proposta", "clauses": edited}, token=ADM)
check(st == 409, "quem não tem a edição não grava, mesmo sendo Admin")
call("POST", f"/api/proposals/{p_ov['id']}/lock", {"force": True}, token=ADM, expect=200)
st, err = call("PUT", path_ov, {"intro": "Abertura só desta proposta", "clauses": edited}, token=COM)
check(st == 409, "depois que o Admin assume a edição, a outra pessoa não grava mais")
call("PUT", path_ov, {"intro": "Abertura só desta proposta", "clauses": edited}, token=ADM, expect=200)
call("DELETE", f"/api/proposals/{p_ov['id']}/lock", token=ADM)
st, err = generate_call(f"/api/proposals/{p_ov['id']}/document/generate", {"refresh": True}, token=COM, expect=200)
call("POST", f"/api/proposals/{p_ov['id']}/lock", {}, token=ADM, expect=200)
st, err = generate_call(f"/api/proposals/{p_ov['id']}/document/generate", {"refresh": True}, token=COM)
check(st == 409, "usar os textos atuais com a proposta em edição por outra pessoa → 409")
generate_call(f"/api/proposals/{p_ov['id']}/document/generate", {}, token=COM, expect=200)
call("DELETE", f"/api/proposals/{p_ov['id']}/lock", token=ADM)
content_call("PUT", path_ov, {"intro": "Abertura só desta proposta", "clauses": edited}, token=COM, expect=200)

# revisão herda o modelo congelado e os ajustes
call("POST", f"/api/proposals/{p_ov['id']}/lock", {}, token=COM, expect=200)
_, rev_ov = call("POST", f"/api/proposals/{p_ov['id']}/revisions", {"items": ITEMS, "revisionReason": "ajuste"}, token=COM, expect=201)
call("DELETE", f"/api/proposals/{p_ov['id']}/lock", token=COM)
_, d_rev_ov = call("GET", f"/api/proposals/{rev_ov['id']}/document", token=COM, expect=200)
check(d_rev_ov["isFrozen"] is True and d_rev_ov["override"] and d_rev_ov["override"]["intro"] == "Abertura só desta proposta", "revisão herda o modelo congelado e os ajustes")
_, old_ov = call("GET", f"/api/proposals/{p_ov['id']}/document", token=COM, expect=200)
check(old_ov["canRefresh"] is False and old_ov["override"] is not None, "revisão substituída mantém os ajustes, só leitura")
content_call("PUT", f"/api/proposals/{p_ov['id']}/document/content", {"intro": "tarde demais"}, token=COM, expect=400)
content_call("DELETE", f"/api/proposals/{p_ov['id']}/document/content", token=COM, expect=400)

# restaurar o modelo e "usar textos atuais" descartam os ajustes
_, reset = content_call("DELETE", f"/api/proposals/{rev_ov['id']}/document/content", token=COM, expect=200)
check(reset["override"] is None and reset["isFrozen"] is True, "restaurar o modelo remove os ajustes e mantém o texto congelado")
content_call("PUT", f"/api/proposals/{rev_ov['id']}/document/content", {"intro": "De novo"}, token=COM, expect=200)
_, refreshed = generate_call(f"/api/proposals/{rev_ov['id']}/document/generate", {"refresh": True}, token=COM, expect=200)
check(refreshed["override"] is None, "usar os textos atuais descarta os ajustes")
_, evs2 = call("GET", f"/api/proposals/{rev_ov['id']}", token=COM, expect=200)
check([e["toValue"] for e in evs2["events"] if e["type"] == "DocumentEdited"] == ["reset", "edited"], "linha do tempo registra restauração e novo ajuste")

# proposta aprovada não aceita ajuste, mas gera PDF
call("POST", f"/api/proposals/{rev_ov['id']}/approve", {}, token=COM, expect=200)
content_call("PUT", f"/api/proposals/{rev_ov['id']}/document/content", {"intro": "depois de aprovada"}, token=COM, expect=400)
generate_call(f"/api/proposals/{rev_ov['id']}/document/generate", {}, token=COM, expect=200)

# ---- idioma da proposta escolhe o conjunto de textos
p_en = new_proposal(language=2)
_, d_en = call("GET", f"/api/proposals/{p_en['id']}/document", token=COM, expect=200)
check(d_en["proposal"]["language"] == 2 and [c["title"] for c in d_en["template"]["texts"]["clauses"]] == ["Validity", "Lead time"], "proposta em inglês usa as cláusulas em inglês")

# ---- revisão que troca o idioma começa do modelo atual (o congelado só tem os textos do idioma antigo)
p_lang = new_proposal()
generate_call(f"/api/proposals/{p_lang['id']}/document/generate", {}, token=COM, expect=200)
content_call("PUT", f"/api/proposals/{p_lang['id']}/document/content", {"intro": "Abertura em português"}, token=COM, expect=200)
call("POST", f"/api/proposals/{p_lang['id']}/lock", {}, token=COM, expect=200)
_, rev_lang = call("POST", f"/api/proposals/{p_lang['id']}/revisions", {"items": ITEMS, "language": 2, "revisionReason": "idioma"}, token=COM, expect=201)
call("DELETE", f"/api/proposals/{p_lang['id']}/lock", token=COM)
_, d_lang = call("GET", f"/api/proposals/{rev_lang['id']}/document", token=COM, expect=200)
check(d_lang["proposal"]["language"] == 2 and d_lang["isFrozen"] is False and d_lang["override"] is None, "revisão com outro idioma não herda o texto congelado nem os ajustes")
check([c["title"] for c in d_lang["template"]["texts"]["clauses"]][:1] == ["Validity"], "revisão em inglês usa as cláusulas em inglês")

# ---- ajuste dos textos já na criação e na revisão da proposta
_, model_before = call("GET", "/api/proposal-document-template", token=COM, expect=200)
settings_version_before = settings_now()["version"]
check(model_before["isConfigured"] is True and model_before["legalName"] == GOOD["legalName"], "modelo para o comercial reflete o modelo salvo pelo Admin")
check(model_before["texts"]["pt"]["clauses"] == [{"id": c["id"], "title": c["title"], "text": c["text"], "isRequired": c["isRequired"],
                                                  "isEnabledByDefault": c["isEnabledByDefault"]} for c in CLAUSES_PT]
      and [c["id"] for c in model_before["texts"]["en"]["clauses"]] == ["validity", "prazo"], "modelo para o comercial traz as cláusulas dos dois idiomas")
check(model_before["texts"]["pt"]["intro"] == GOOD["texts"]["pt"]["intro"].replace("\r\n", "\n") or "{cliente}" in model_before["texts"]["pt"]["intro"], "modelo traz a abertura")

mc = model_before["texts"]["pt"]["clauses"]
mstd = [oc0(c["id"], c["title"], c["text"], c["isEnabledByDefault"]) for c in mc]
ov_create = {"intro": "Abertura combinada com {cliente}", "closing": "Fechamento só desta",
             "clauses": [oc0("validity", "Validade", "Texto livre da validade", False), mstd[1], mstd[2],
                         oc0("garantia", "Garantia", "90 dias de garantia", True, True)]}
n0 = count_proposals()
p_cov = new_proposal(deliverables=[1, 3], documentOverride=ov_create)
check(count_proposals() == n0 + 1, "criar com ajuste cria a proposta")
check([e["toValue"] for e in p_cov["events"] if e["type"] == "DocumentEdited"] == ["edited"], "criar com ajuste real registra DocumentEdited")
_, d_cov = call("GET", f"/api/proposals/{p_cov['id']}/document", token=COM, expect=200)
o_cov = d_cov["override"]
check(o_cov and o_cov["intro"] == "Abertura combinada com {cliente}" and o_cov["closing"] == "Fechamento só desta" and o_cov["anatelNotice"] is None,
      "ajuste da criação fica salvo e o documento o mostra")
check([c["id"] for c in o_cov["clauses"]] == ["validity", "prazo", "opcional", "garantia"]
      and o_cov["clauses"][0]["enabled"] is False and o_cov["clauses"][3]["isCustom"] is True, "comercial desliga cláusula obrigatória e cria uma nova na criação")
check(o_cov["updatedByName"] == "Comercial Teste", "ajuste da criação registra o autor")
check(d_cov["isFrozen"] is True and d_cov["template"]["texts"]["clauses"] == model_before["texts"]["pt"]["clauses"],
      "o ajuste se apoia no modelo congelado, que não muda")
check(settings_now()["version"] == settings_version_before, "criar com ajuste não altera o modelo da empresa")
call("GET", f"/api/proposals/{p_cov['id']}", token=ENG, expect=200)

# sem o campo: sem ajuste; objeto vazio e ajuste igual ao modelo: nada guardado
for label, body in (("ausente", None), ("vazio", {}), ("igual ao modelo", {"clauses": mstd})):
    kw = {} if body is None else {"documentOverride": body}
    p_x = new_proposal(**kw)
    _, d_x = call("GET", f"/api/proposals/{p_x['id']}/document", token=COM, expect=200)
    check(d_x["override"] is None and not any(e["type"] == "DocumentEdited" for e in p_x["events"]),
          f"criar com ajuste {label}: sem ajuste e sem evento")

# inválido: 400 e nada é criado
n1 = count_proposals()
invalid = {
    "campo desconhecido": ({"intro": "Oi {nao_existe}"}, "nao_existe"),
    "texto longo": ({"closing": "a" * 4001}, "4000"),
    "id de cláusula inválido": ({"clauses": [oc0("id ruim!", "T", "x", True, True)]}, "identificador"),
    "cláusula repetida": ({"clauses": [oc0("a1", "T", "x", True, True), oc0("a1", "T2", "y", True, True)]}, "repetidas"),
    "cláusula sem texto": ({"clauses": [oc0("a2", "T", "  ", True, True)]}, "obrigatório"),
    "cláusulas demais": ({"clauses": [oc0(f"c{i}", "T", "x", True, True) for i in range(31)]}, "30"),
}
for label, (body, fragment) in invalid.items():
    st, err = call("POST", "/api/proposals", {"clientId": cli["id"], "items": ITEMS, "documentOverride": body}, token=COM)
    check(st == 400 and fragment in message(err), f"criar com ajuste inválido ({label}) → 400")
check(count_proposals() == n1, "ajuste inválido na criação não cria proposta")
call("POST", "/api/proposals", {"clientId": cli["id"], "items": ITEMS, "documentOverride": {"intro": "x"}}, token=ENG, expect=403)

# revisão: sem o campo herda, com o campo substitui, com {} restaura o modelo
def revise(pid, expect=201, **extra):
    call("POST", f"/api/proposals/{pid}/lock", {}, token=COM, expect=200)
    try:
        return call("POST", f"/api/proposals/{pid}/revisions", {"items": ITEMS, "revisionReason": "ajuste", **extra}, token=COM, expect=expect)
    finally:
        call("DELETE", f"/api/proposals/{pid}/lock", token=COM)

_, rev_inh = revise(p_cov["id"])
_, d_inh = call("GET", f"/api/proposals/{rev_inh['id']}/document", token=COM, expect=200)
check(d_inh["override"] and d_inh["override"]["intro"] == "Abertura combinada com {cliente}" and d_inh["isFrozen"] is True
      and d_inh["frozenAt"] == d_cov["frozenAt"], "revisão sem documentOverride herda o ajuste e o modelo congelado")
check(not any(e["type"] == "DocumentEdited" for e in rev_inh["events"]), "herdar não registra evento de ajuste")

ov_rev = {"intro": "Abertura da revisão", "clauses": [mstd[0], oc0("prazo", "Prazo", "Prazo novo: 3 dias", True), mstd[2]]}
_, rev_new = revise(rev_inh["id"], documentOverride=ov_rev)
_, d_new = call("GET", f"/api/proposals/{rev_new['id']}/document", token=COM, expect=200)
check(d_new["override"]["intro"] == "Abertura da revisão" and d_new["override"]["closing"] is None
      and [c["id"] for c in d_new["override"]["clauses"]] == ["validity", "prazo", "opcional"], "revisão com documentOverride substitui o ajuste herdado")
check([e["toValue"] for e in rev_new["events"] if e["type"] == "DocumentEdited"] == ["edited"], "revisão com ajuste real registra DocumentEdited")
_, d_prev = call("GET", f"/api/proposals/{rev_inh['id']}/document", token=COM, expect=200)
check(d_prev["override"]["intro"] == "Abertura combinada com {cliente}", "a revisão anterior mantém o ajuste que tinha")

_, rev_reset = revise(rev_new["id"], documentOverride={})
_, d_reset = call("GET", f"/api/proposals/{rev_reset['id']}/document", token=COM, expect=200)
check(d_reset["override"] is None and d_reset["isFrozen"] is True, "revisão com {} volta ao modelo (sem ajuste) e mantém o congelado")
check(not any(e["type"] == "DocumentEdited" for e in rev_reset["events"]), "restaurar o modelo na revisão não registra ajuste")

# ajuste inválido na revisão: 400 e nenhuma revisão criada
n2 = count_proposals()
st, err = revise(rev_reset["id"], expect=None, documentOverride={"intro": "Oi {x_y}"})
check(st == 400 and "x_y" in message(err), "revisão com ajuste inválido → 400")
check(count_proposals() == n2, "ajuste inválido na revisão não cria revisão")
_, still = call("GET", f"/api/proposals/{rev_reset['id']}", token=COM, expect=200)
check(still["isCurrentRevision"] is True, "a revisão atual continua atual depois da recusa")
# a revisão continua exigindo a edição aberta
st, err = call("POST", f"/api/proposals/{rev_reset['id']}/revisions", {"items": ITEMS, "revisionReason": "x", "documentOverride": {"intro": "ok"}}, token=COM)
check(st in (400, 409), "revisão com ajuste continua exigindo a trava de edição")

# revisão sobre proposta sem congelado: congela o modelo atual junto com o ajuste
p_nofreeze = new_proposal(deliverables=[1])
_, rev_nf = revise(p_nofreeze["id"], documentOverride={"closing": "Fechamento da revisão"})
_, d_nf = call("GET", f"/api/proposals/{rev_nf['id']}/document", token=COM, expect=200)
check(d_nf["override"]["closing"] == "Fechamento da revisão" and d_nf["isFrozen"] is True, "revisão de proposta sem congelado guarda o ajuste e congela o modelo")

# troca de idioma na revisão com ajuste explícito: vale contra o modelo em inglês
p_lang_ov = new_proposal(documentOverride={"intro": "Abertura em português"})
en_std = [oc0(c["id"], c["title"], c["text"], c["isEnabledByDefault"]) for c in model_before["texts"]["en"]["clauses"]]
_, rev_en = revise(p_lang_ov["id"], language=2, documentOverride={"intro": "English opening", "clauses": [en_std[0], oc0("prazo", "Lead time", "Within 3 days", True)]})
_, d_en_ov = call("GET", f"/api/proposals/{rev_en['id']}/document", token=COM, expect=200)
check(d_en_ov["proposal"]["language"] == 2 and d_en_ov["override"]["intro"] == "English opening"
      and d_en_ov["override"]["clauses"][1]["text"] == "Within 3 days", "troca de idioma na revisão com ajuste explícito guarda o ajuste")
check([c["title"] for c in d_en_ov["template"]["texts"]["clauses"]] == ["Validity", "Lead time"] and d_en_ov["isFrozen"] is True,
      "o ajuste em inglês se apoia no modelo em inglês")
p_lang_in = new_proposal(documentOverride={"intro": "Abertura em português"})
_, rev_en_no = revise(p_lang_in["id"], language=2)
_, d_en_no = call("GET", f"/api/proposals/{rev_en_no['id']}/document", token=COM, expect=200)
check(d_en_no["override"] is None, "troca de idioma sem documentOverride continua não herdando o ajuste")
check(settings_now()["version"] == settings_version_before, "nada disso altera o modelo da empresa")

# ---- sem Anatel / sem entregáveis
p_noseal = new_proposal(deliverables=[1])
_, d_noseal = call("GET", f"/api/proposals/{p_noseal['id']}/document", token=COM, expect=200)
check(3 not in d_noseal["proposal"]["deliverables"] and 4 not in d_noseal["proposal"]["deliverables"], "proposta sem Anatel não lista selo nem certificado")
p_none = new_proposal()
_, d_none = call("GET", f"/api/proposals/{p_none['id']}/document", token=COM, expect=200)
check(d_none["proposal"]["deliverables"] == [], "proposta sem entregáveis gera documento sem eles")

# ---- revisões sem ajuste: herdam o congelado, se houver
call("POST", f"/api/proposals/{p_seal['id']}/lock", {}, token=COM, expect=200)
_, rev = call("POST", f"/api/proposals/{p_seal['id']}/revisions", {"items": ITEMS, "revisionReason": "ajuste de escopo"}, token=COM, expect=201)
call("DELETE", f"/api/proposals/{p_seal['id']}/lock", token=COM)
_, d_rev = call("GET", f"/api/proposals/{rev['id']}/document", token=COM, expect=200)
check(d_rev["isFrozen"] is True and d_rev["frozenAt"] == g_ref["frozenAt"], "revisão herda o modelo congelado da anterior")
check(d_rev["proposal"]["revision"] == 1 and "revisionReason" not in d_rev["proposal"], "documento traz o número da revisão, mas não o motivo (texto interno)")
check(d_rev["proposal"]["deliverables"] == [1, 3, 4], "revisão herda o Selo e o Certificado Anatel")
_, d_old = call("GET", f"/api/proposals/{p_seal['id']}/document", token=COM, expect=200)
check(d_old["proposal"]["isCurrentRevision"] is False and d_old["canRefresh"] is False, "revisão substituída: documento marcado e sem atualizar")
st, err = generate_call(f"/api/proposals/{p_seal['id']}/document/generate", {"refresh": True}, token=COM)
check(st == 400 and "revisão atual" in message(err), "não atualiza textos de revisão substituída")
generate_call(f"/api/proposals/{p_seal['id']}/document/generate", {}, token=COM, expect=200)
generate_call(f"/api/proposals/{rev['id']}/document/generate", {"refresh": True}, token=COM, expect=200)

# ---- aprovada: pode gerar, não pode atualizar textos
generate_call(f"/api/proposals/{p_noseal['id']}/document/generate", {}, token=COM, expect=200)
call("POST", f"/api/proposals/{p_noseal['id']}/approve", {}, token=COM, expect=200)
_, d_appr = call("GET", f"/api/proposals/{p_noseal['id']}/document", token=COM, expect=200)
check(d_appr["canRefresh"] is False, "proposta aprovada não permite trocar os textos")
generate_call(f"/api/proposals/{p_noseal['id']}/document/generate", {"refresh": True}, token=COM, expect=400)
generate_call(f"/api/proposals/{p_noseal['id']}/document/generate", {}, token=COM, expect=200)

# ---- gerar não depende da trava de edição de outra pessoa
call("POST", f"/api/proposals/{p_none['id']}/lock", {}, token=COM, expect=200)
generate_call(f"/api/proposals/{p_none['id']}/document/generate", {}, token=ADM, expect=200)
call("DELETE", f"/api/proposals/{p_none['id']}/lock", token=COM)

# ---- link público: congela ao criar o link, sem login, sem dados internos
p_pub = new_proposal(deliverables=[3])
_, link = call("POST", f"/api/proposals/{p_pub['id']}/share-link", token=COM, expect=200)
_, d_after_link = call("GET", f"/api/proposals/{p_pub['id']}/document", token=COM, expect=200)
check(d_after_link["isFrozen"] is True and d_after_link["generatedCount"] == 0, "criar o link congela o modelo sem contar como geração")
_, pub = call("GET", f"/api/public/proposals/{link['token']}/document", expect=200)
check(pub["proposal"]["deliverables"] == [3] and pub["template"]["legalName"] == "Laboratório Teste Ltda", "cliente vê o documento com o selo")
check(pub["template"]["logoDataUrl"].startswith("data:image/png"), "cliente vê a logo")
check(pub["isFrozen"] is True and pub["canRefresh"] is False and pub["generatedCount"] == 0 and pub["lastGeneratedBy"] == "", "cliente não vê dados internos de geração")
internal = {"criticalanalysiscontent", "criticalanalysistitle", "engineerhours", "technicianhours", "internalvalue", "subcontractedvalue",
            "basepriceatthime", "events", "userid", "passwordhash", "cpf", "rolehours", "editlock"}
check(not (internal & keys(pub)), f"documento público sem dados internos ({sorted(internal & keys(pub))})")
check("análise interna sigilosa" not in json.dumps(pub, ensure_ascii=False), "análise crítica não vaza no documento público")
call("GET", "/api/public/proposals/token-invalido/document", expect=404)
_, link_tampered = call("POST", f"/api/proposals/{p_pub['id']}/share-link", token=COM, expect=200)
call("GET", f"/api/public/proposals/{link_tampered['token'][:-3]}abc/document", expect=404)

# ---- engenheiro não vê nada do documento, mas vê o evento na linha do tempo
_, full_eng = call("GET", f"/api/proposals/{p_seal['id']}", token=ENG, expect=200)
check(any(e["type"] == "DocumentGenerated" for e in full_eng["events"]), "engenheiro vê que o documento foi gerado, sem ver o documento")

# ---- excluir proposta com documento gerado e ajustes
call("DELETE", f"/api/proposals/{p_en['id']}", token=COM, expect=204)
call("GET", f"/api/proposals/{p_en['id']}/document", token=COM, expect=404)

# ---- remover logo
cur = settings_now()
call("DELETE", f"/api/proposal-document-settings/logo?version=1", token=ADM, expect=409)
_, no_logo = call("DELETE", f"/api/proposal-document-settings/logo?version={cur['version']}", token=ADM, expect=200)
check(no_logo["logoDataUrl"] == "", "logo removida")
_, d_nologo = call("GET", f"/api/proposals/{p_new['id']}/document", token=COM, expect=200)
check(d_nologo["template"]["logoDataUrl"] == "", "proposta ainda não gerada deixa de mostrar a logo removida")

# ---- selo Anatel: imagem ao lado do entregável, só nas propostas que incluem o selo
SEAL = PNG + b"\x00\x00"  # hash próprio, diferente da logo
cur = settings_now()
check(cur["sealDataUrl"] == "" and cur["sealImageOnly"] is False, "modelo sem imagem do selo")
st, err = put_settings({**GOOD, "sealImageOnly": True}, expect=None)
check(st == 400 and message(err) == SEAL_ONLY_MSG, "só a imagem sem imagem → 400 com orientação")
cur = settings_now()
for name, content, ctype in (("s.gif", b"GIF89a" + b"\x00" * 20, "image/gif"),
                             ("fake.png", b"isto nao e uma imagem" * 5, "image/png"),
                             ("svg.png", b"<svg xmlns='http://www.w3.org/2000/svg'><script>alert(1)</script></svg>", "image/png"),
                             ("big.png", PNG + b"\x00" * (300 * 1024), "image/png"),
                             ("vazio.png", b"", "image/png")):
    st, err = upload(f"/api/proposal-document-settings/seal?version={cur['version']}", name, content, ctype, ADM)
    check(st == 400 and "selo" in message(err).lower() and "logo" not in message(err).lower(), f"selo recusado ({name}): {message(err)}")
st, _ = upload("/api/proposal-document-settings/seal?version=1", "s.png", SEAL, "image/png", ADM)
check(st == 409, "selo com versão velha → 409")
st, _ = upload("/api/proposal-document-settings/seal", "s.png", SEAL, "image/png", ADM)
check(st == 409, "selo sem informar a versão (modelo já salvo) → 409")
call("DELETE", "/api/proposal-document-settings/seal?version=1", token=ADM, expect=409)
check(settings_now()["version"] == cur["version"], "uploads recusados não criam versão")

st, seal1 = upload(f"/api/proposal-document-settings/seal?version={cur['version']}", "s.png", SEAL, "image/png", ADM)
check(st == 200 and seal1["sealDataUrl"].startswith("data:image/png;base64,") and seal1["sealImageOnly"] is False, "PNG válido é aceito como selo e volta como data URL")
check(seal1["version"] == cur["version"] + 1 and seal1["logoDataUrl"] == "", "enviar o selo cria uma versão e não mexe na logo")
SEAL1_URL = seal1["sealDataUrl"]
SEAL1_SHA = hashlib.sha256(SEAL).hexdigest()

# a opção "só a imagem" é gravada junto do modelo e só vale com imagem
_, only = put_settings({**GOOD, "sealImageOnly": True}, expect=200)
check(only["sealImageOnly"] is True and only["sealDataUrl"] == SEAL1_URL, "com imagem, \"só a imagem\" é aceito e a imagem continua")
_, plain = put_settings(GOOD, expect=200)
check(plain["sealImageOnly"] is False and plain["sealDataUrl"] == SEAL1_URL, "salvar sem a opção desliga \"só a imagem\" e mantém a imagem")
_, vers_seal = call("GET", "/api/proposal-document-settings/versions", token=ADM, expect=200)
check(vers_seal[0]["snapshot"]["sealSha256"] == SEAL1_SHA and vers_seal[0]["snapshot"]["sealImageOnly"] is False, "histórico guarda o hash do selo e a opção")
check(vers_seal[1]["snapshot"]["sealImageOnly"] is True and vers_seal[2]["snapshot"]["sealSha256"] == SEAL1_SHA, "histórico registra a mudança da opção")
check(vers_seal[3]["snapshot"]["sealSha256"] == "" and "data:image" not in json.dumps(vers_seal), "histórico registra o envio do selo, só pelo hash (nunca a imagem)")

# remover o selo desliga "só a imagem"
put_settings({**GOOD, "sealImageOnly": True}, expect=200)
_, rem = call("DELETE", f"/api/proposal-document-settings/seal?version={settings_now()['version']}", token=ADM, expect=200)
check(rem["sealDataUrl"] == "" and rem["sealImageOnly"] is False, "remover o selo também desliga \"só a imagem\"")
_, vers_rem = call("GET", "/api/proposal-document-settings/versions", token=ADM, expect=200)
check(vers_rem[0]["snapshot"]["sealSha256"] == "" and vers_rem[0]["snapshot"]["sealImageOnly"] is False and vers_rem[1]["snapshot"]["sealImageOnly"] is True,
      "histórico registra a remoção do selo e o fim da opção")
check(sql_scalar(f"SELECT COUNT(*) FROM DocumentLogos WHERE Sha256 = '{SEAL1_SHA}'") == "1", "a imagem removida do modelo continua guardada (propostas congeladas podem apontar para ela)")

# restaurar uma versão antiga com "só a imagem": a opção só volta se ainda há imagem
_, only_ver = next((None, v) for v in vers_rem if v["snapshot"].get("sealImageOnly") is True and v["snapshot"]["sealSha256"])
cur = settings_now()
_, rest_noseal = call("POST", "/api/proposal-document-settings/restore", {"version": only_ver["version"], "currentVersion": cur["version"]}, token=ADM, expect=200)
check(rest_noseal["sealImageOnly"] is False and rest_noseal["sealDataUrl"] == "", "restaurar versão com \"só a imagem\" sem imagem atual: opção fica desligada (e não dá erro)")
st, seal1 = upload(f"/api/proposal-document-settings/seal?version={settings_now()['version']}", "s.png", SEAL, "image/png", ADM)
check(st == 200 and seal1["sealDataUrl"] == SEAL1_URL, "mesma imagem enviada de novo volta como o mesmo conteúdo (guardada uma vez)")
check(sql_scalar(f"SELECT COUNT(*) FROM DocumentLogos WHERE Sha256 = '{SEAL1_SHA}'") == "1", "a mesma imagem não é duplicada na tabela")
_, rest_seal = call("POST", "/api/proposal-document-settings/restore", {"version": only_ver["version"], "currentVersion": settings_now()["version"]}, token=ADM, expect=200)
check(rest_seal["sealImageOnly"] is True and rest_seal["sealDataUrl"] == SEAL1_URL, "restaurar com imagem atual: a opção volta e a imagem é mantida")

# versões antigas (gravadas antes do selo) continuam legíveis e restauráveis
old_ver = vers_rem[-1]["version"]
sql(f"UPDATE EntityVersions SET SnapshotJson = JSON_REMOVE(SnapshotJson, '$.sealSha256', '$.sealImageOnly') WHERE EntityName = 'ProposalDocumentSettings' AND Version = {old_ver}")
_, vers_old = call("GET", "/api/proposal-document-settings/versions", token=ADM, expect=200)
old_snap = next(v for v in vers_old if v["version"] == old_ver)["snapshot"]
check("sealSha256" not in old_snap and "sealImageOnly" not in old_snap, "versão antiga não tem campos do selo")
_, rest_old = call("POST", "/api/proposal-document-settings/restore", {"version": old_ver, "currentVersion": settings_now()["version"]}, token=ADM, expect=200)
check(rest_old["sealImageOnly"] is False and rest_old["sealDataUrl"] == SEAL1_URL, "restaurar versão sem campos do selo: opção desligada, imagem mantida")
put_settings({**GOOD, "sealImageOnly": True}, expect=200)

# propostas: a imagem só vai no documento de quem inclui o Selo Anatel (3)
p_s3 = new_proposal(deliverables=[1, 3])
p_s4 = new_proposal(deliverables=[1, 4])
p_s0 = new_proposal(deliverables=[1])
_, d3 = call("GET", f"/api/proposals/{p_s3['id']}/document", token=COM, expect=200)
_, d4 = call("GET", f"/api/proposals/{p_s4['id']}/document", token=COM, expect=200)
_, d0 = call("GET", f"/api/proposals/{p_s0['id']}/document", token=COM, expect=200)
check(d3["template"]["sealDataUrl"] == SEAL1_URL and d3["template"]["sealImageOnly"] is True and d3["template"]["sealSha256"] == SEAL1_SHA,
      "prévia: proposta com Selo Anatel traz a imagem, a opção e o hash")
check(d4["template"]["sealDataUrl"] == "" and d0["template"]["sealDataUrl"] == "", "prévia: sem Selo Anatel (só certificado ou nenhum) a imagem não vai no documento")

# congelar guarda só o hash e a opção; o cliente recebe a imagem pelo link
_, g3 = generate_call(f"/api/proposals/{p_s3['id']}/document/generate", {}, token=COM, expect=200)
check(g3["isFrozen"] is True and g3["template"]["sealDataUrl"] == SEAL1_URL and g3["template"]["sealImageOnly"] is True, "gerar com selo: documento congelado traz a imagem")
snap = sql_scalar(f"SELECT DocumentSnapshotJson FROM Proposals WHERE Id = '{p_s3['id']}'")
check(f'"sealSha256":"{SEAL1_SHA}"' in snap and '"sealImageOnly":true' in snap and "data:image" not in snap, "o congelado guarda o hash do selo e a opção, nunca a imagem")
_, g4 = generate_call(f"/api/proposals/{p_s4['id']}/document/generate", {}, token=COM, expect=200)
check(g4["template"]["sealDataUrl"] == "" and g4["template"]["sealSha256"] == SEAL1_SHA, "congelado sem Selo Anatel: hash guardado, imagem não enviada")
_, l3 = call("POST", f"/api/proposals/{p_s3['id']}/share-link", token=COM, expect=200)
_, l4 = call("POST", f"/api/proposals/{p_s4['id']}/share-link", token=COM, expect=200)
_, l0 = call("POST", f"/api/proposals/{p_s0['id']}/share-link", token=COM, expect=200)
_, pub3 = call("GET", f"/api/public/proposals/{l3['token']}/document", expect=200)
_, pub4 = call("GET", f"/api/public/proposals/{l4['token']}/document", expect=200)
_, pub0 = call("GET", f"/api/public/proposals/{l0['token']}/document", expect=200)
check(pub3["template"]["sealDataUrl"] == SEAL1_URL and pub3["template"]["sealImageOnly"] is True, "link do cliente: proposta com Selo Anatel recebe a imagem do selo")
check(pub4["template"]["sealDataUrl"] == "" and pub0["template"]["sealDataUrl"] == "", "link do cliente: sem Selo Anatel, a imagem do selo não vai")
check(pub3["templateChangedSinceFrozen"] is False and pub3["isFrozen"] is True, "cliente não vê o aviso de modelo alterado")

# trocar o selo ou a opção conta como mudança do modelo; congelados mantêm o visual antigo
_, d3a = call("GET", f"/api/proposals/{p_s3['id']}/document", token=COM, expect=200)
check(d3a["templateChangedSinceFrozen"] is False, "modelo igual ao congelado: sem aviso")
put_settings(GOOD, expect=200)
_, d3b = call("GET", f"/api/proposals/{p_s3['id']}/document", token=COM, expect=200)
check(d3b["templateChangedSinceFrozen"] is True and d3b["template"]["sealImageOnly"] is True, "mudar só a opção do selo conta como mudança do modelo; o congelado não muda")
put_settings({**GOOD, "sealImageOnly": True}, expect=200)
check(call("GET", f"/api/proposals/{p_s3['id']}/document", token=COM, expect=200)[1]["templateChangedSinceFrozen"] is False, "voltando a opção, o aviso some")
SEAL2 = PNG + b"\x00\x00\x00"
st, seal2 = upload(f"/api/proposal-document-settings/seal?version={settings_now()['version']}", "s2.png", SEAL2, "image/png", ADM)
check(st == 200 and seal2["sealDataUrl"] != SEAL1_URL and seal2["sealImageOnly"] is True, "trocar a imagem do selo mantém a opção")
_, d3c = call("GET", f"/api/proposals/{p_s3['id']}/document", token=COM, expect=200)
check(d3c["templateChangedSinceFrozen"] is True and d3c["template"]["sealDataUrl"] == SEAL1_URL, "trocar a imagem conta como mudança do modelo; a proposta congelada mantém a imagem antiga")
_, pub3b = call("GET", f"/api/public/proposals/{l3['token']}/document", expect=200)
check(pub3b["template"]["sealDataUrl"] == SEAL1_URL, "o cliente continua vendo a imagem congelada")
p_s3_new = new_proposal(deliverables=[3])
_, d3n = call("GET", f"/api/proposals/{p_s3_new['id']}/document", token=COM, expect=200)
check(d3n["template"]["sealDataUrl"] == seal2["sealDataUrl"], "proposta ainda não gerada usa o selo novo")

# "usar textos atuais" traz o selo atual junto
p_ref = new_proposal(deliverables=[3])
generate_call(f"/api/proposals/{p_ref['id']}/document/generate", {}, token=COM, expect=200)
call("DELETE", f"/api/proposal-document-settings/seal?version={settings_now()['version']}", token=ADM, expect=200)
_, d_ref0 = call("GET", f"/api/proposals/{p_ref['id']}/document", token=COM, expect=200)
check(d_ref0["template"]["sealDataUrl"] == seal2["sealDataUrl"] and d_ref0["templateChangedSinceFrozen"] is True, "selo removido do modelo depois: o congelado ainda mostra a imagem e avisa a mudança")
_, d_ref1 = generate_call(f"/api/proposals/{p_ref['id']}/document/generate", {"refresh": True}, token=COM, expect=200)
check(d_ref1["template"]["sealDataUrl"] == "" and d_ref1["template"]["sealImageOnly"] is False and d_ref1["templateChangedSinceFrozen"] is False, "usar textos atuais atualiza também o selo (agora sem imagem)")
upload(f"/api/proposal-document-settings/seal?version={settings_now()['version']}", "s.png", SEAL, "image/png", ADM)
_, d_ref2 = generate_call(f"/api/proposals/{p_ref['id']}/document/generate", {"refresh": True}, token=COM, expect=200)
check(d_ref2["template"]["sealDataUrl"] == SEAL1_URL and d_ref2["templateChangedSinceFrozen"] is False, "usar textos atuais traz a imagem do selo atual")

# documento congelado antes do selo existir (sem os campos) continua abrindo, sem selo
p_old = new_proposal(deliverables=[1, 3])
generate_call(f"/api/proposals/{p_old['id']}/document/generate", {}, token=COM, expect=200)
sql(f"UPDATE Proposals SET DocumentSnapshotJson = JSON_REMOVE(DocumentSnapshotJson, '$.sealSha256', '$.sealDataUrl', '$.sealImageOnly') WHERE Id = '{p_old['id']}'")
check('"sealSha256"' not in sql_scalar(f"SELECT DocumentSnapshotJson FROM Proposals WHERE Id = '{p_old['id']}'"), "simulação: congelado sem campos do selo")
_, d_old_seal = call("GET", f"/api/proposals/{p_old['id']}/document", token=COM, expect=200)
check(d_old_seal["isFrozen"] is True and d_old_seal["template"]["legalName"] == "Laboratório Teste Ltda", "congelado antigo abre normalmente")
check(d_old_seal["template"]["sealSha256"] == "" and d_old_seal["template"]["sealDataUrl"] == "" and d_old_seal["template"]["sealImageOnly"] is False, "congelado antigo: sem selo e com a opção desligada")
check(d_old_seal["templateChangedSinceFrozen"] is True, "modelo com selo agora difere do congelado antigo (pode atualizar)")
_, l_old = call("POST", f"/api/proposals/{p_old['id']}/share-link", token=COM, expect=200)
_, pub_old = call("GET", f"/api/public/proposals/{l_old['token']}/document", expect=200)
check(pub_old["template"]["sealDataUrl"] == "" and pub_old["isFrozen"] is True, "cliente abre o documento congelado antigo, sem selo")

# revisão herda o congelado com o selo
call("POST", f"/api/proposals/{p_s3['id']}/lock", {}, token=COM, expect=200)
_, rev_s3 = call("POST", f"/api/proposals/{p_s3['id']}/revisions", {"items": ITEMS, "revisionReason": "ajuste"}, token=COM, expect=201)
call("DELETE", f"/api/proposals/{p_s3['id']}/lock", token=COM)
_, d_rev_s3 = call("GET", f"/api/proposals/{rev_s3['id']}/document", token=COM, expect=200)
check(d_rev_s3["template"]["sealDataUrl"] == SEAL1_URL and d_rev_s3["template"]["sealImageOnly"] is True, "revisão herda o selo congelado")

# ---- selo Inmetro: segunda imagem do modelo, entregável 5 independente do Anatel (3 e 4)
INM = PNG + b"\x00\x00\x00\x00"  # hash próprio, diferente da logo e do selo Anatel
INM_SHA = hashlib.sha256(INM).hexdigest()
cur = settings_now()
check(cur["inmetroSealDataUrl"] == "", "modelo sem imagem do selo Inmetro")
for name, content, ctype in (("s.gif", b"GIF89a" + b"\x00" * 20, "image/gif"),
                             ("fake.png", b"isto nao e uma imagem" * 5, "image/png"),
                             ("svg.png", b"<svg xmlns='http://www.w3.org/2000/svg'><script>alert(1)</script></svg>", "image/png"),
                             ("big.png", PNG + b"\x00" * (300 * 1024), "image/png"),
                             ("vazio.png", b"", "image/png")):
    st, err = upload(f"/api/proposal-document-settings/inmetro-seal?version={cur['version']}", name, content, ctype, ADM)
    check(st == 400 and "selo do inmetro" in message(err).lower() and "logo" not in message(err).lower(), f"selo Inmetro recusado ({name}): {message(err)}")
st, _ = upload("/api/proposal-document-settings/inmetro-seal?version=1", "i.png", INM, "image/png", ADM)
check(st == 409, "selo Inmetro com versão velha → 409")
st, _ = upload("/api/proposal-document-settings/inmetro-seal", "i.png", INM, "image/png", ADM)
check(st == 409, "selo Inmetro sem informar a versão (modelo já salvo) → 409")
call("DELETE", "/api/proposal-document-settings/inmetro-seal?version=1", token=ADM, expect=409)
check(settings_now()["version"] == cur["version"], "uploads do selo Inmetro recusados não criam versão")

# estado de partida: com o selo Anatel e a opção "só a imagem" ligada, sem imagem do Inmetro
cur = settings_now()
check(cur["sealDataUrl"] == SEAL1_URL, "partida: selo Anatel com imagem")
put_settings({**GOOD, "sealImageOnly": True}, expect=200)
st, inm1 = upload(f"/api/proposal-document-settings/inmetro-seal?version={settings_now()['version']}", "i.png", INM, "image/png", ADM)
check(st == 200 and inm1["inmetroSealDataUrl"].startswith("data:image/png;base64,") and inm1["sealDataUrl"] == SEAL1_URL
      and inm1["logoDataUrl"] == "" and inm1["sealImageOnly"] is True, "PNG válido é aceito como selo Inmetro, sem mexer na logo, no selo Anatel nem na opção")
INM_URL = inm1["inmetroSealDataUrl"]
check(inm1["version"] == settings_now()["version"], "enviar o selo Inmetro cria uma versão")
_, vers_inm = call("GET", "/api/proposal-document-settings/versions", token=ADM, expect=200)
check(vers_inm[0]["snapshot"]["inmetroSealSha256"] == INM_SHA and vers_inm[1]["snapshot"].get("inmetroSealSha256", "") == ""
      and "data:image" not in json.dumps(vers_inm), "histórico guarda o hash do selo Inmetro, nunca a imagem")
check(sql_scalar(f"SELECT COUNT(*) FROM DocumentLogos WHERE Sha256 = '{INM_SHA}'") == "1", "a imagem do selo Inmetro fica guardada uma vez")

# "só a imagem" é compartilhada: vale com qualquer uma das imagens
_, rm_anatel = call("DELETE", f"/api/proposal-document-settings/seal?version={settings_now()['version']}", token=ADM, expect=200)
check(rm_anatel["sealDataUrl"] == "" and rm_anatel["inmetroSealDataUrl"] == INM_URL and rm_anatel["sealImageOnly"] is True,
      "remover o selo Anatel com imagem do Inmetro ainda presente mantém \"só a imagem\"")
_, rm_inm = call("DELETE", f"/api/proposal-document-settings/inmetro-seal?version={settings_now()['version']}", token=ADM, expect=200)
check(rm_inm["inmetroSealDataUrl"] == "" and rm_inm["sealImageOnly"] is False, "remover a última imagem de selo (Inmetro) desliga \"só a imagem\"")
st, err = put_settings({**GOOD, "sealImageOnly": True}, expect=None)
check(st == 400 and message(err) == SEAL_ONLY_MSG, "sem nenhuma imagem de selo, \"só a imagem\" → 400")
st, _ = upload(f"/api/proposal-document-settings/inmetro-seal?version={settings_now()['version']}", "i.png", INM, "image/png", ADM)
_, only_inm = put_settings({**GOOD, "sealImageOnly": True}, expect=200)
check(st == 200 and only_inm["sealImageOnly"] is True and only_inm["sealDataUrl"] == "" and only_inm["inmetroSealDataUrl"] == INM_URL,
      "só com a imagem do Inmetro, \"só a imagem\" é aceito")
V_INM_ONLY = settings_now()["version"]
upload(f"/api/proposal-document-settings/seal?version={settings_now()['version']}", "s.png", SEAL, "image/png", ADM)
_, rm_inm2 = call("DELETE", f"/api/proposal-document-settings/inmetro-seal?version={settings_now()['version']}", token=ADM, expect=200)
check(rm_inm2["sealDataUrl"] == SEAL1_URL and rm_inm2["inmetroSealDataUrl"] == "" and rm_inm2["sealImageOnly"] is True,
      "remover o selo Inmetro com imagem do Anatel presente mantém \"só a imagem\"")
_, rm_anatel2 = call("DELETE", f"/api/proposal-document-settings/seal?version={settings_now()['version']}", token=ADM, expect=200)
check(rm_anatel2["sealImageOnly"] is False, "remover a última imagem de selo (Anatel) desliga \"só a imagem\"")

# restaurar mantém as imagens atuais; a opção só volta se algum selo tem imagem
cur = settings_now()
_, rest_none = call("POST", "/api/proposal-document-settings/restore", {"version": V_INM_ONLY, "currentVersion": cur["version"]}, token=ADM, expect=200)
check(rest_none["sealImageOnly"] is False and rest_none["inmetroSealDataUrl"] == "", "restaurar versão com a imagem do Inmetro sem nenhum selo atual: opção desligada, sem erro")
upload(f"/api/proposal-document-settings/inmetro-seal?version={settings_now()['version']}", "i.png", INM, "image/png", ADM)
_, rest_inm = call("POST", "/api/proposal-document-settings/restore", {"version": V_INM_ONLY, "currentVersion": settings_now()["version"]}, token=ADM, expect=200)
check(rest_inm["sealImageOnly"] is True and rest_inm["inmetroSealDataUrl"] == INM_URL and rest_inm["sealDataUrl"] == "",
      "restaurar com a imagem atual do Inmetro: a opção volta e a imagem é mantida")
sql(f"UPDATE EntityVersions SET SnapshotJson = JSON_REMOVE(SnapshotJson, '$.inmetroSealSha256') WHERE EntityName = 'ProposalDocumentSettings' AND Version = {V_INM_ONLY}")
_, rest_oldv = call("POST", "/api/proposal-document-settings/restore", {"version": V_INM_ONLY, "currentVersion": settings_now()["version"]}, token=ADM, expect=200)
check(rest_oldv["inmetroSealDataUrl"] == INM_URL, "restaurar versão sem o campo do selo Inmetro: imagem atual mantida")

# propostas: cada imagem só vai no documento de quem inclui o seu entregável
upload(f"/api/proposal-document-settings/seal?version={settings_now()['version']}", "s.png", SEAL, "image/png", ADM)
put_settings({**GOOD, "sealImageOnly": True}, expect=200)
p_i3 = new_proposal(deliverables=[1, 3])
p_i5 = new_proposal(deliverables=[1, 5])
p_i35 = new_proposal(deliverables=[3, 5])
p_i4 = new_proposal(deliverables=[1, 4])
p_i0 = new_proposal(deliverables=[1])
docs = {k: call("GET", f"/api/proposals/{p['id']}/document", token=COM, expect=200)[1]
        for k, p in (("3", p_i3), ("5", p_i5), ("35", p_i35), ("4", p_i4), ("0", p_i0))}
t = {k: d["template"] for k, d in docs.items()}
check(t["3"]["sealDataUrl"] == SEAL1_URL and t["3"]["inmetroSealDataUrl"] == "", "prévia: só Selo Anatel recebe só a imagem do Anatel")
check(t["5"]["inmetroSealDataUrl"] == INM_URL and t["5"]["inmetroSealSha256"] == INM_SHA and t["5"]["sealDataUrl"] == "" and t["5"]["sealSha256"] == SEAL1_SHA,
      "prévia: só Selo Inmetro recebe só a imagem do Inmetro (o hash do Anatel não vira imagem)")
check(t["35"]["sealDataUrl"] == SEAL1_URL and t["35"]["inmetroSealDataUrl"] == INM_URL, "prévia: com os dois selos, as duas imagens vão")
check(t["4"]["sealDataUrl"] == "" and t["4"]["inmetroSealDataUrl"] == "" and t["0"]["sealDataUrl"] == "" and t["0"]["inmetroSealDataUrl"] == "",
      "prévia: só certificado Anatel ou nenhum entregável de selo: nenhuma imagem")
check(all(t[k]["sealImageOnly"] is True for k in t), "a opção \"só a imagem\" vale para o documento inteiro")

# congelar guarda só os hashes; o cliente recebe cada imagem pelo link, só com o seu entregável
gen = {k: generate_call(f"/api/proposals/{p['id']}/document/generate", {}, token=COM, expect=200)[1]
       for k, p in (("3", p_i3), ("5", p_i5), ("35", p_i35), ("4", p_i4), ("0", p_i0))}
check(gen["35"]["template"]["sealDataUrl"] == SEAL1_URL and gen["35"]["template"]["inmetroSealDataUrl"] == INM_URL, "gerar com os dois selos: documento congelado traz as duas imagens")
snap35 = sql_scalar(f"SELECT DocumentSnapshotJson FROM Proposals WHERE Id = '{p_i35['id']}'")
check(f'"inmetroSealSha256":"{INM_SHA}"' in snap35 and f'"sealSha256":"{SEAL1_SHA}"' in snap35 and "data:image" not in snap35,
      "o congelado guarda os hashes dos dois selos, nunca as imagens")
pub = {}
for k, p in (("3", p_i3), ("5", p_i5), ("35", p_i35), ("4", p_i4), ("0", p_i0)):
    _, lk = call("POST", f"/api/proposals/{p['id']}/share-link", token=COM, expect=200)
    pub[k] = call("GET", f"/api/public/proposals/{lk['token']}/document", expect=200)[1]
    if k == "35":
        TOKEN35 = lk["token"]
pt = {k: d["template"] for k, d in pub.items()}
check(pt["3"]["sealDataUrl"] == SEAL1_URL and pt["3"]["inmetroSealDataUrl"] == "", "link do cliente: só Anatel recebe só a imagem do Anatel")
check(pt["5"]["inmetroSealDataUrl"] == INM_URL and pt["5"]["sealDataUrl"] == "", "link do cliente: só Inmetro recebe só a imagem do Inmetro")
check(pt["35"]["sealDataUrl"] == SEAL1_URL and pt["35"]["inmetroSealDataUrl"] == INM_URL, "link do cliente: com os dois, as duas imagens")
check(pt["4"]["sealDataUrl"] == "" and pt["4"]["inmetroSealDataUrl"] == "" and pt["0"]["inmetroSealDataUrl"] == "", "link do cliente: sem selo, nenhuma imagem")
check(pub["35"]["proposal"]["deliverables"] == [3, 5] and pub["35"]["templateChangedSinceFrozen"] is False, "cliente vê os dois entregáveis e nenhum aviso de modelo alterado")

# trocar a imagem do Inmetro conta como mudança do modelo; o congelado mantém a imagem antiga
_, d35a = call("GET", f"/api/proposals/{p_i35['id']}/document", token=COM, expect=200)
check(d35a["templateChangedSinceFrozen"] is False, "modelo igual ao congelado (com o Inmetro): sem aviso")
p_rf = new_proposal(deliverables=[3, 5])  # gerada, mas sem link enviado: ainda aceita "usar textos atuais"
generate_call(f"/api/proposals/{p_rf['id']}/document/generate", {}, token=COM, expect=200)
INM2 = PNG + b"\x00\x00\x00\x00\x00"
st, inm2 = upload(f"/api/proposal-document-settings/inmetro-seal?version={settings_now()['version']}", "i2.png", INM2, "image/png", ADM)
check(st == 200 and inm2["inmetroSealDataUrl"] != INM_URL and inm2["sealImageOnly"] is True, "trocar a imagem do selo Inmetro mantém a opção")
_, d35b = call("GET", f"/api/proposals/{p_i35['id']}/document", token=COM, expect=200)
check(d35b["templateChangedSinceFrozen"] is True and d35b["template"]["inmetroSealDataUrl"] == INM_URL, "trocar o selo Inmetro conta como mudança do modelo; o congelado mantém a imagem antiga")
check(call("GET", f"/api/public/proposals/{TOKEN35}/document", expect=200)[1]["template"]["inmetroSealDataUrl"] == INM_URL, "o cliente continua vendo a imagem congelada")
_, d_rf0 = call("GET", f"/api/proposals/{p_rf['id']}/document", token=COM, expect=200)
check(d_rf0["templateChangedSinceFrozen"] is True and d_rf0["template"]["inmetroSealDataUrl"] == INM_URL, "proposta gerada antes da troca: o congelado mantém a imagem antiga e avisa a mudança")
_, d35c = generate_call(f"/api/proposals/{p_rf['id']}/document/generate", {"refresh": True}, token=COM, expect=200)
check(d35c["template"]["inmetroSealDataUrl"] == inm2["inmetroSealDataUrl"] and d35c["templateChangedSinceFrozen"] is False, "usar textos atuais traz a imagem atual do selo Inmetro")

# documento congelado antes do selo Inmetro existir (sem os campos) continua abrindo, sem imagem
p_oldi = new_proposal(deliverables=[3, 5])
generate_call(f"/api/proposals/{p_oldi['id']}/document/generate", {}, token=COM, expect=200)
sql(f"UPDATE Proposals SET DocumentSnapshotJson = JSON_REMOVE(DocumentSnapshotJson, '$.inmetroSealSha256', '$.inmetroSealDataUrl') WHERE Id = '{p_oldi['id']}'")
check('"inmetroSealSha256"' not in sql_scalar(f"SELECT DocumentSnapshotJson FROM Proposals WHERE Id = '{p_oldi['id']}'"), "simulação: congelado sem o campo do selo Inmetro")
_, d_oldi = call("GET", f"/api/proposals/{p_oldi['id']}/document", token=COM, expect=200)
check(d_oldi["isFrozen"] is True and d_oldi["template"]["legalName"] == "Laboratório Teste Ltda", "congelado antigo (sem o campo do Inmetro) abre normalmente")
check(d_oldi["template"]["inmetroSealSha256"] == "" and d_oldi["template"]["inmetroSealDataUrl"] == "" and d_oldi["template"]["sealDataUrl"] == SEAL1_URL,
      "congelado antigo: sem imagem do Inmetro, o selo Anatel segue normal")
check(d_oldi["templateChangedSinceFrozen"] is True, "modelo com selo Inmetro agora difere do congelado antigo")
_, l_oldi = call("POST", f"/api/proposals/{p_oldi['id']}/share-link", token=COM, expect=200)
_, pub_oldi = call("GET", f"/api/public/proposals/{l_oldi['token']}/document", expect=200)
check(pub_oldi["isFrozen"] is True and pub_oldi["template"]["inmetroSealDataUrl"] == "", "cliente abre o congelado antigo, sem imagem do Inmetro")

# revisão herda o entregável 5 e o congelado com os dois selos
call("POST", f"/api/proposals/{p_i35['id']}/lock", {}, token=COM, expect=200)
_, rev_i35 = call("POST", f"/api/proposals/{p_i35['id']}/revisions", {"items": ITEMS, "revisionReason": "ajuste"}, token=COM, expect=201)
call("DELETE", f"/api/proposals/{p_i35['id']}/lock", token=COM)
check(rev_i35["deliverables"] == [3, 5], "revisão herda o Selo Inmetro (5)")
_, d_rev_i35 = call("GET", f"/api/proposals/{rev_i35['id']}/document", token=COM, expect=200)
check(d_rev_i35["template"]["sealDataUrl"] == SEAL1_URL and d_rev_i35["template"]["inmetroSealDataUrl"] == INM_URL
      and d_rev_i35["proposal"]["deliverables"] == [3, 5], "revisão herda os dois selos congelados")

print()
if fails:
    print(f"{len(fails)} falha(s):")
    for f in fails:
        print(" -", f)
    raise SystemExit(1)
print("Bateria documento: tudo certo.")
