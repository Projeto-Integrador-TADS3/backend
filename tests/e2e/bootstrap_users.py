"""Cria admin (se banco vazio), comercial e engenheiro de teste."""
import os
import json, urllib.request, urllib.error
B = os.environ.get("E2E_API", "http://localhost:5099")
def post(path, body, token=None):
    r = urllib.request.Request(B + path, data=json.dumps(body).encode(), method="POST", headers={"Content-Type": "application/json", **({"Authorization": "Bearer " + token} if token else {})})
    try:
        with urllib.request.urlopen(r) as x: return x.status, json.loads(x.read() or b"null")
    except urllib.error.HTTPError as e: return e.code, e.read()[:200]
def user(n, e, c, r): return {"name": n, "email": e, "cpf": c, "password": "Password123!", "confirmPassword": "Password123!", "role": r}
print("admin", post("/api/auth/register", user("Admin Teste", "admin@t.com", "11122233341", "Admin"))[0])
_, a = post("/api/auth/login", {"email": "admin@t.com", "password": "Password123!"})
for n, e, c, r in [("Comercial Teste", "comercial@t.com", "11122233342", "Comercial"), ("Engenheiro Teste", "engenheiro@t.com", "11122233343", "Engenheiro")]:
    print(r, post("/api/auth/register", user(n, e, c, r), a["token"])[0])
