import { api } from "./api.js";

const $ = (q) => document.querySelector(q),
  modal = $("dialog"),
  form = $("form"),
  money = (n) =>
    "EGP " + (n / 100).toLocaleString("en-US", { maximumFractionDigits: 2 });
const esc = (s) =>
  String(s)
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll('"', "&quot;");
let items = [],
  log = [],
  tab = 0;
async function refresh() {
  try {
    [items, log] = await Promise.all([api("/items"), api("/movements")]);
    $("#msg").textContent = "";
    render();
  } catch (e) {
    $("#msg").textContent = "Could not load stock. Refresh to retry.";
  }
}
const statusOf = (x) =>
  !x.quantity
    ? "Out of stock"
    : x.quantity <= x.reorderPoint
      ? "Low stock"
      : "In stock";
function render() {
  document
    .querySelectorAll("nav button:not(#logout)")
    .forEach((b, i) => b.classList.toggle("on", i === tab));
  $("h1").textContent = [
    "Inventory overview",
    "Reorder list",
    "Stock movements",
  ][tab];
  $("#desc").textContent = [
    "Monitor stock levels and record incoming and outgoing goods.",
    "Suggested receipts bring each item to twice its minimum, or at least one unit.",
    "Latest 200 entries, including opening balances and adjustments.",
  ][tab];
  const low = items.filter((x) => x.quantity <= x.reorderPoint),
    out = low.filter((x) => !x.quantity).length;
  $("section").innerHTML = [
    ["Products", items.length, "Distinct SKUs"],
    [
      "Units on hand",
      items.reduce((a, x) => a + x.quantity, 0).toLocaleString("en-US"),
      "Across all products",
    ],
    [
      "Stock value",
      money(items.reduce((a, x) => a + x.quantity * x.costCents, 0)),
      "At unit cost",
    ],
    [
      "Needs attention",
      low.length,
      out + " out of stock · " + (low.length - out) + " running low",
    ],
  ]
    .map(
      ([k, v, s]) =>
        "<article>" + k + "<b>" + v + "</b><small>" + s + "</small></article>",
    )
    .join("");
  $("#filter").hidden = tab !== 0;
  const rows = [items, low, log][tab].filter(
    (x) =>
      (x.name + " " + x.sku)
        .toLowerCase()
        .includes($("#search").value.trim().toLowerCase()) &&
      (tab ||
        !$("#filter").selectedIndex ||
        statusOf(x) === $("#filter").value),
  );
  $("thead").innerHTML =
    "<tr>" +
    (tab === 2
      ? ["Product", "Recorded (UTC)", "Reason", "Change", "Balance"]
      : [
          "Product",
          "On hand",
          "Minimum",
          "Unit cost",
          tab ? "Suggested order" : "Stock value",
          "Status",
          "",
        ]
    )
      .map((x) => "<th>" + x + "</th>")
      .join("") +
    "</tr>";
  $("tbody").innerHTML = rows
    .map((x) => {
      const name =
        "<tr><td><b>" +
        esc(x.name) +
        "</b><small>" +
        esc(x.sku) +
        "</small></td>";
      if (tab === 2)
        return (
          name +
          "<td>" +
          esc(x.createdAt.slice(0, 16).replace("T", " ")) +
          "</td><td>" +
          esc(x.reason) +
          '</td><td class="' +
          (x.delta > 0 ? "plus" : "minus") +
          '">' +
          (x.delta > 0 ? "+" : "") +
          x.delta +
          "</td><td>" +
          x.balance +
          "</td></tr>"
        );
      const count = Math.max(1, x.reorderPoint * 2 - x.quantity);
      return (
        name +
        "<td>" +
        x.quantity +
        '<meter min="0" max="' +
        Math.max(1, x.reorderPoint * 2, x.quantity) +
        '" value="' +
        x.quantity +
        '"></meter></td><td>' +
        x.reorderPoint +
        "</td><td>" +
        money(x.costCents) +
        "</td><td>" +
        (tab
          ? count + " units · " + money(count * x.costCents)
          : money(x.quantity * x.costCents)) +
        '</td><td><em class="' +
        (!x.quantity ? "out" : x.quantity <= x.reorderPoint ? "low" : "") +
        '">' +
        statusOf(x) +
        '</em></td><td data-id="' +
        x.id +
        '"><button>' +
        (tab ? "Receive" : "Move stock") +
        "</button><button>Edit</button></td></tr>"
      );
    })
    .join("");
  $("footer").textContent = rows.length
    ? rows.length + (tab === 2 ? " entries" : " products")
    : "No results. Try another search or filter.";
}
document.querySelectorAll("nav button:not(#logout)").forEach(
  (b, i) =>
    (b.onclick = () => {
      tab = i;
      $("#search").value = "";
      $("#filter").selectedIndex = 0;
      render();
    }),
);
$("#search").oninput = $("#filter").onchange = render;
$("#refresh").onclick = refresh;
$("#add").onclick = () => show("Add product", {});
$("tbody").onclick = (e) => {
  if (e.target.tagName === "BUTTON")
    show(
      e.target.textContent,
      items.find((x) => x.id === Number(e.target.parentNode.dataset.id)),
    );
};
$("#cancel").onclick = () => modal.close();
function show(action, x) {
  const move = ["Receive", "Move stock"].includes(action),
    remove = action === "Remove";
  $("dialog h2").textContent = action;
  $("dialog p").textContent = x.id
    ? x.name + " · " + x.quantity + " on hand"
    : "Enter the opening count and minimum stock level.";
  const field = (label, key, value, attrs) =>
    "<label>" +
    label +
    '<input required name="' +
    key +
    '" value="' +
    esc(value) +
    '" ' +
    attrs +
    "></label>";
  const num = 'type="number" min="0" max="1000000"';
  $("#fields").innerHTML = remove
    ? "This will remove the item and record its closing balance."
    : move
      ? '<label>Direction<select name="direction"><option value="1">Receive stock</option><option value="-1">Issue stock</option></select></label>' +
        field(
          "Units",
          "units",
          tab === 1 ? Math.max(1, 2 * x.reorderPoint - x.quantity) : 1,
          'type="number" min="1" max="1000000"',
        ) +
        field(
          "Reason or reference",
          "reason",
          "",
          'maxlength="120" placeholder="Purchase order or dispatch reference"',
        )
      : field("Product name", "name", x.name || "", 'maxlength="120"') +
        field("SKU", "sku", x.sku || "", 'pattern="[a-zA-Z0-9_\\-]{1,32}"') +
        field("Quantity", "quantity", x.quantity ?? 0, num) +
        field("Minimum", "reorderPoint", x.reorderPoint ?? 0, num) +
        field(
          "Unit cost (EGP)",
          "cost",
          (x.costCents || 0) / 100,
          num + ' step="0.01"',
        ) +
        (x.id ? '<button type="button" id="remove">Remove item</button>' : "");
  if ($("#remove")) $("#remove").onclick = () => show("Remove", x);
  const btn = $("form [type=submit]");
  btn.textContent = remove
    ? "Confirm removal"
    : move
      ? "Record movement"
      : "Save product";
  $("form .error").textContent = "";
  form.onsubmit = async (e) => {
    e.preventDefault();
    const d = Object.fromEntries(new FormData(form));
    btn.disabled = true;
    try {
      await api(
        "/items" + (x.id ? "/" + x.id : "") + (move ? "/move" : ""),
        remove ? "DELETE" : move || !x.id ? "POST" : "PUT",
        remove
          ? undefined
          : move
            ? { delta: d.direction * d.units, reason: d.reason }
            : {
                name: d.name,
                sku: d.sku,
                quantity: +d.quantity,
                reorderPoint: +d.reorderPoint,
                costCents: Math.round(100 * d.cost),
                version: x.version,
              },
      );
      modal.close();
      await refresh();
    } catch (e) {
      $("form .error").textContent = e.message;
    } finally {
      btn.disabled = false;
    }
  };
  if (!modal.open) modal.showModal();
}

$("#logout").onclick = async () => {
  try {
    await api("/session", "DELETE");
    location.replace("/login.html");
  } catch {
    $("#msg").textContent = "Could not sign out. Retry.";
  }
};
refresh();
