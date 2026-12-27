export async function api(path, method = "GET", body) {
  const r = await fetch(path, {
    method,
    headers: { "X-Stockroom": "1", "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });
  if (r.status === 401) {
    location.replace("/login.html");
    throw Error("Session expired");
  }
  if (!r.ok)
    throw Error(
      r.status === 409
        ? "Duplicate SKU or stock changed. Refresh and retry."
        : "Check the values and available stock.",
    );
  return r.status === 204 ? null : r.json();
}
