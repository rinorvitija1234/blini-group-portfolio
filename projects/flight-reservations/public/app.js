const state = {
  currentView: "passenger-reservations",
};

const elements = {
  passengerTotal: document.querySelector("#passengerTotal"),
  flightTotal: document.querySelector("#flightTotal"),
  reservationTotal: document.querySelector("#reservationTotal"),
  paidTotal: document.querySelector("#paidTotal"),
  viewHead: document.querySelector("#viewHead"),
  viewBody: document.querySelector("#viewBody"),
  paidReservations: document.querySelector("#paidReservations"),
  refreshBtn: document.querySelector("#refreshBtn"),
  flightForm: document.querySelector("#flightForm"),
  formMessage: document.querySelector("#formMessage"),
  tabs: document.querySelectorAll(".tab"),
};

async function fetchJson(url, options) {
  const response = await fetch(url, options);
  const data = await response.json();

  if (!response.ok) {
    throw new Error(data.error || "Ndodhi nje gabim.");
  }

  return data;
}

function renderTotals(totals) {
  elements.passengerTotal.textContent = totals.passengers;
  elements.flightTotal.textContent = totals.flights;
  elements.reservationTotal.textContent = totals.reservations;
  elements.paidTotal.textContent = totals.paid;
}

function prettyName(key) {
  return key
    .replaceAll("_", " ")
    .replace(/\b\w/g, (letter) => letter.toUpperCase());
}

function renderTable(rows) {
  elements.viewHead.innerHTML = "";
  elements.viewBody.innerHTML = "";

  if (!rows.length) {
    elements.viewBody.innerHTML = "<tr><td>Nuk ka te dhena.</td></tr>";
    return;
  }

  const columns = Object.keys(rows[0]);
  elements.viewHead.innerHTML = `<tr>${columns.map((column) => `<th>${prettyName(column)}</th>`).join("")}</tr>`;
  elements.viewBody.innerHTML = rows
    .map((row) => (
      `<tr>${columns.map((column) => `<td>${row[column]}</td>`).join("")}</tr>`
    ))
    .join("");
}

function renderPaidReservations(items) {
  elements.paidReservations.innerHTML = items
    .map((item) => (
      `<article class="reservation-card">
        <div>
          <strong>${item.full_name}</strong>
          <span>${item.flight_code} per ${item.destination} - ${item.amount} EUR</span>
        </div>
        <span class="badge">${item.payment_status}</span>
      </article>`
    ))
    .join("");
}

async function loadDashboard() {
  const dashboard = await fetchJson("/api/dashboard");
  renderTotals(dashboard.totals);
  renderPaidReservations(dashboard.paidReservations);
}

async function loadView(viewKey = state.currentView) {
  state.currentView = viewKey;
  const view = await fetchJson(`/api/views/${viewKey}`);
  renderTable(view.rows);
}

function setActiveTab(viewKey) {
  elements.tabs.forEach((tab) => {
    tab.classList.toggle("is-active", tab.dataset.view === viewKey);
  });
}

async function refreshAll() {
  elements.formMessage.textContent = "";
  await loadDashboard();
  await loadView();
}

elements.tabs.forEach((tab) => {
  tab.addEventListener("click", async () => {
    const viewKey = tab.dataset.view;
    setActiveTab(viewKey);
    await loadView(viewKey);
  });
});

elements.refreshBtn.addEventListener("click", refreshAll);

elements.flightForm.addEventListener("submit", async (event) => {
  event.preventDefault();
  elements.formMessage.classList.remove("is-error");
  elements.formMessage.textContent = "Duke ruajtur...";

  const formData = new FormData(elements.flightForm);
  const payload = Object.fromEntries(formData.entries());

  try {
    const result = await fetchJson("/api/flights", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(payload),
    });

    elements.formMessage.textContent = result.message;
    elements.flightForm.reset();
    await refreshAll();
  } catch (error) {
    elements.formMessage.classList.add("is-error");
    elements.formMessage.textContent = error.message;
  }
});

refreshAll().catch((error) => {
  elements.formMessage.classList.add("is-error");
  elements.formMessage.textContent = error.message;
});
