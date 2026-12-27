import json, urllib.request, urllib.error
import http.cookiejar, os

client = urllib.request.build_opener(
    urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar())
)


def login(password):
    request = urllib.request.Request(
        "http://127.0.0.1:5011/session",
        data=json.dumps({"password": password}).encode(),
        headers={"Content-Type": "application/json", "X-Stockroom": "1"},
    )
    with client.open(request, timeout=10) as r:
        assert r.status == 204


def call(method, path="", data=None, expected=200):
    req = urllib.request.Request(
        "http://127.0.0.1:5011/items" + path,
        method=method,
        data=json.dumps(data).encode() if data else None,
        headers={"Content-Type": "application/json", "X-Stockroom": "1"},
    )
    try:
        response = client.open(req, timeout=10)
    except urllib.error.HTTPError as error:
        response = error
    with response:
        assert response.status == expected, (response.status, expected)
        raw = response.read()
        if raw and expected == 200:
            return json.loads(raw)


if __name__ == "__main__":
    call("GET", expected=401)
    call("POST", data={"name": "Blocked", "quantity": 3}, expected=401)
    try:
        login("incorrect-password-test")
    except urllib.error.HTTPError as e:
        assert e.code == 401
    else:
        raise AssertionError("Invalid password accepted")
    login(os.environ["INVENTORY_PASSWORD"])
    call("POST", data={"name": " ", "quantity": 5}, expected=400)
    call("POST", data={"name": "Demo", "quantity": -1}, expected=400)
    created = call("POST", data={"name": "Demo", "quantity": 1})
    key = "/" + str(created["id"])
    assert created in call("GET")
    call("PUT", key, {"name": "Stale", "quantity": 2}, 400)
    edited = call(
        "PUT", key, {"name": "Revised", "quantity": 2, "version": created["version"]}
    )
    assert edited["quantity"] == 2 and edited in call("GET")
    call("DELETE", key, expected=204)
    call("DELETE", key, expected=404)
    assert edited not in call("GET")
    print("Inventory CRUD and input checks passed")

    from uuid import uuid4

    data = dict(
        name="Check stock", quantity=4, sku=uuid4().hex, costCents=100, reorderPoint=5
    )
    stock = call("POST", data=data)
    call("POST", data=data, expected=409)
    key = "/" + str(stock["id"])
    call("POST", key + "/move", dict(delta=-5, reason="Excess"), 400)
    call("POST", key + "/move", dict(delta=3, reason="Receipt"))
    call("PUT", key, stock, 409)
    assert call("POST", key + "/move", dict(delta=-7, reason="Sale"))["quantity"] == 0
    call("DELETE", key, expected=204)
    print("Stock guards and movement checks passed")
