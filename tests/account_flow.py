"""Run after dotnet build backend/AgriSense.Web -c Release. Requires requests and a dev certificate."""
from contextlib import closing
import sqlite3, html, os, re, secrets, subprocess, tempfile, time
from pathlib import Path
import requests

web = Path(__file__).resolve().parents[1] / "backend/AgriSense.Web"
base = "https://localhost:5196"
session = requests.Session()
session.trust_env = False

def field(page, name):
    return html.unescape(re.search(f'name="{name}"[^>]*value="([^"]+)"', page.text)[1])

def post(page, action, **data):
    data["__RequestVerificationToken"] = field(page, "__RequestVerificationToken")
    result = session.post(base + "/account/" + action, data=data, timeout=10)
    result.raise_for_status()
    return result

def run(mail):
    email = "farmer@example.com"
    password = secrets.token_hex(14) + "!Aa2"
    register = session.get(base + "/account/register")
    verify = post(register, "register", email=email)
    assert "/confirm-email" in verify.url, verify.url
    code = mail.read_text()
    for entered, pw in [(code, "weak"), ("000000", password)]:
        failed = post(verify, "confirm-email", code=entered, password=pw, confirmPassword=pw)
        assert 'role="alert"' in failed.text
    home = post(verify, "confirm-email", code=code, password=password, confirmPassword=password)
    endpoint = base + "/api/readings?device=esp32-garden"
    assert session.get(endpoint).status_code == 403
    with closing(sqlite3.connect(mail.parent / "accounts.db")) as db, db:
        db.execute("INSERT INTO Bindings VALUES ('esp32-garden','another-owner',0)")
    assert session.get(endpoint + "&csv=true").status_code == 403
    csrf = field(home, "__RequestVerificationToken")
    for route in ["devices/calibrate", "devices/select", "plants/save"]:
        result = session.post(base + "/" + route, data=dict(__RequestVerificationToken=csrf,
            id="" if route=="plants/save" else "esp32-garden", device="esp32-garden",
            name="test", dry=3200, wet=900, version=0))
        assert result.status_code == 403, (route, result.status_code)
    assert session.post(base + "/devices/select", data={"id":"esp32-garden"}).status_code == 400
    with closing(sqlite3.connect(mail.parent / "accounts.db")) as db, db:
        db.execute("UPDATE Bindings SET OwnerId=(SELECT Id FROM AspNetUsers WHERE Email=?)", (email,))
    assert session.get(endpoint).status_code == 200
    print("PASS device isolation, CSV, calibration, selection, plant assignment and CSRF")
    login = post(home, "logout")
    assert session.get(base + "/api/readings").status_code == 401
    home = post(login, "login", email=email, password=password)
    login = post(home, "logout")
    reset = post(login, "forgot-password", email=email)
    assert "/reset-password" in reset.url, reset.url
    change = post(reset, "reset-password", code=mail.read_text())
    new = password + "B"
    login = post(change, "reset-password/new", email=email, token=field(change, "token"),
                 password=new, confirmPassword=new)
    assert login.url.endswith("/login")
    assert 'role="alert"' in post(login, "login", email=email, password=password).text
    post(login, "login", email=email, password=new)
    assert session.get(base + "/api/readings").status_code == 200
    print("PASS registration, validation, automatic sign-in, logout, login, reset and password replacement")

with tempfile.TemporaryDirectory() as directory:
    session.verify = str(Path(directory, "dev.pem"))
    subprocess.run(["dotnet","dev-certs","https","--export-path",session.verify,"--format","PEM"],check=True)
    server = subprocess.Popen(["dotnet","bin/Release/net10.0/AgriSense.Web.dll","--urls",base],
        cwd=web, env=dict(os.environ, AGRISENSE_TEST="1", LOCALAPPDATA=directory),
        stdout=subprocess.DEVNULL)
    try:
        for _ in range(50):
            assert server.poll() is None
            try:
                session.get(base + "/account/login", timeout=3).raise_for_status()
                break
            except requests.ConnectionError:
                time.sleep(.2)
        else:
            raise RuntimeError("Test server did not start")
        run(Path(directory,"AgriSense/Test/test-mail"))
    finally:
        server.terminate()
        server.wait()
