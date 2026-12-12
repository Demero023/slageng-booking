const token = localStorage.getItem("slageng_admin_token");
if (!token) {
  window.location.href = "index.html";
}

// Changed variable name to avoid collisions with auth.js
const DASH_API_BASE = "https://slageng-booking.onrender.com";
let allBookings = [];
let currentFilter = "pending";

async function authFetch(url, options = {}) {
  const res = await fetch(url, {
    ...options,
    headers: {
      ...(options.headers || {}),
      Authorization: `Bearer ${token}`,
    },
  });
  if (res.status === 401) {
    localStorage.removeItem("slageng_admin_token");
    window.location.href = "index.html";
    throw new Error("Session expired.");
  }
  return res;
}

function escapeHtml(v) {
  return String(v ?? "").replace(
    /[&<>"']/g,
    (c) =>
      ({
        "&": "&amp;",
        "<": "&lt;",
        ">": "&gt;",
        '"': "&quot;",
        "'": "&#39;",
      })[c],
  );
}

function formatDate(iso) {
  if (!iso) return "";
  const [y, m, d] = iso.split("-");
  return new Date(Number(y), Number(m) - 1, Number(d)).toLocaleDateString(
    "en-ZA",
    { day: "numeric", month: "short", year: "numeric" },
  );
}

document.querySelector("#logout-link")?.addEventListener("click", (e) => {
  e.preventDefault();
  localStorage.removeItem("slageng_admin_token");
  window.location.href = "index.html";
});

document.querySelectorAll(".filter-btn").forEach((btn) => {
  btn.addEventListener("click", () => {
    document
      .querySelectorAll(".filter-btn")
      .forEach((b) => b.classList.remove("active"));
    btn.classList.add("active");
    currentFilter = btn.dataset.filter;
    renderBookings();
  });
});

async function loadDashboard() {
  try {
    // 1. Get user info and show welcome message
    const meRes = await authFetch(`${DASH_API_BASE}/api/auth/me`);
    const me = await meRes.json();

    const welcomeMsg = document.querySelector("#welcome-message");
    const sidebarUser = document.querySelector("#sidebar-user");

    if (welcomeMsg)
      welcomeMsg.textContent = `Welcome back, ${me.username}! Here is what's happening tonight.`;
    if (sidebarUser) sidebarUser.textContent = `${me.username} (${me.role})`;

    // 2. Load bookings
    const res = await authFetch(`${DASH_API_BASE}/api/bookings`);
    allBookings = await res.json();
    updateStats();
    renderBookings();

    // 3. Load tables (if the function exists)
    if (typeof loadTables === "function") loadTables();
  } catch (err) {
    console.error("Dashboard error:", err);
    const statusEl = document.querySelector("#bookings-status");
    if (statusEl) {
      statusEl.textContent = err.message;
      statusEl.className = "form-message error";
    }
  }
}

function updateStats() {
  const setText = (sel, val) => {
    const el = document.querySelector(sel);
    if (el) el.textContent = val;
  };
  setText(
    "#stat-pending",
    allBookings.filter((b) => b.status === "pending").length,
  );
  setText(
    "#stat-confirmed",
    allBookings.filter((b) => b.status === "confirmed").length,
  );
  setText(
    "#stat-cancelled",
    allBookings.filter((b) => b.status === "cancelled").length,
  );
  setText("#stat-total", allBookings.length);
}

function renderBookings() {
  const list = document.querySelector("#bookings-list");
  const status = document.querySelector("#bookings-status");
  if (!list) return;

  const filtered =
    currentFilter === "all"
      ? allBookings
      : allBookings.filter((b) => b.status === currentFilter);

  if (filtered.length === 0) {
    status.textContent = `No ${currentFilter === "all" ? "" : currentFilter} bookings.`;
    status.className = "form-message";
    list.innerHTML = "";
    return;
  }

  status.textContent = "";
  list.innerHTML = filtered
    .map((b) => {
      const waNumber = b.phone.replace(/\D/g, "");
      const tableName = `VIP ${b.table_id}`;
      const waText = `Hi ${b.name}, this is Slageng. Thank you for booking ${tableName} for ${formatDate(b.booking_date)}. Could you please confirm a few details so we can finalize your reservation?`;
      const waUrl = `https://wa.me/${waNumber}?text=${encodeURIComponent(waText)}`;

      const actionButtons =
        b.status === "pending"
          ? `
      <a class="action-btn wa-btn" href="${waUrl}" target="_blank" rel="noopener">WhatsApp</a>
      <button class="action-btn confirm-btn" data-id="${b.id}" data-action="confirm">✅ Confirm</button>
      <button class="action-btn cancel-btn" data-id="${b.id}" data-action="cancel">❌ Cancel</button>
      `
          : "";

      return `
      <div class="booking-card">
        <div class="booking-info">
          <div class="booking-row-1">
            <span class="booking-table">${escapeHtml(tableName)}</span>
            <span class="status-pill status-${b.status}">${b.status}</span>
          </div>
          <div class="booking-row-2">
            <span>${escapeHtml(b.name)}</span> · <span>${escapeHtml(b.phone)}</span> · <span>${formatDate(b.booking_date)}</span>
          </div>
        </div>
        <div class="booking-actions">${actionButtons}</div>
      </div>
    `;
    })
    .join("");

  list
    .querySelectorAll(".confirm-btn")
    .forEach((btn) =>
      btn.addEventListener("click", () =>
        updateBooking(btn.dataset.id, "confirm"),
      ),
    );
  list
    .querySelectorAll(".cancel-btn")
    .forEach((btn) =>
      btn.addEventListener("click", () =>
        updateBooking(btn.dataset.id, "cancel"),
      ),
    );
}

async function updateBooking(id, action) {
  try {
    const res = await authFetch(
      `${DASH_API_BASE}/api/admin/bookings/${id}/${action}`,
      { method: "PATCH" },
    );
    if (!res.ok) throw new Error(`Failed to ${action}.`);
    const booking = allBookings.find((b) => b.id === id);
    if (booking)
      booking.status = action === "confirm" ? "confirmed" : "cancelled";
    updateStats();
    renderBookings();
  } catch (err) {
    alert(err.message);
  }
}

// ─────────────────────────────────────────────
// TABLES MANAGEMENT
// ─────────────────────────────────────────────
const createTableDialog = document.querySelector("#create-table-dialog");
const createTableForm = document.querySelector("#create-table-form");
const tablesList = document.querySelector("#tables-list");
const tablesStatus = document.querySelector("#tables-status");
let allTables = [];

// Open create-table modal
document.querySelector("#open-create-table")?.addEventListener("click", () => {
  createTableDialog.showModal();
});

// Close create-table modal
document
  .querySelector("#close-create-table")
  ?.addEventListener("click", () => createTableDialog.close());
createTableDialog?.addEventListener("click", (e) => {
  if (e.target === createTableDialog) createTableDialog.close();
});

// Submit create-table form
createTableForm?.addEventListener("submit", async (e) => {
  e.preventDefault();
  const btn = document.querySelector("#create-table-submit");
  const msg = document.querySelector("#create-table-message");

  const payload = {
    name: document.querySelector("#table-name").value.trim(),
    capacity: Number(document.querySelector("#table-capacity").value),
    zone: document.querySelector("#table-zone").value,
  };

  msg.textContent = "Creating…";
  msg.className = "form-message";
  btn.disabled = true;

  try {
    const res = await authFetch(`${DASH_API_BASE}/api/admin/tables`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(payload),
    });

    if (!res.ok) {
      const err = await res.json().catch(() => ({}));
      throw new Error(err.error || "Create failed.");
    }

    msg.textContent = "✅ Table created!";
    msg.className = "form-message success";

    setTimeout(() => {
      createTableDialog.close();
      createTableForm.reset();
      msg.textContent = "";
      loadTables();
    }, 800);
  } catch (err) {
    msg.textContent = `❌ ${err.message}`;
    msg.className = "form-message error";
    btn.disabled = false;
  }
});

// Load all tables (including inactive)
async function loadTables() {
  if (tablesStatus) tablesStatus.textContent = "Loading tables...";

  try {
    const res = await authFetch(`${DASH_API_BASE}/api/admin/tables`);
    allTables = await res.json();
    renderTables();
    if (tablesStatus) tablesStatus.textContent = "";
  } catch (err) {
    if (tablesStatus) {
      tablesStatus.textContent = err.message;
      tablesStatus.className = "form-message error";
    }
  }
}

function renderTables() {
  if (!tablesList) return;

  if (allTables.length === 0) {
    tablesStatus.textContent = "No tables yet.";
    tablesList.innerHTML = "";
    return;
  }

  tablesStatus.textContent = `${allTables.length} table${allTables.length === 1 ? "" : "s"}`;

  tablesList.innerHTML = allTables
    .map((t) => {
      const actions = t.active
        ? `<button class="action-btn cancel-btn" data-id="${t.id}" data-action="deactivate">🗑 Deactivate</button>`
        : `<button class="action-btn confirm-btn" data-id="${t.id}" data-action="activate">✅ Reactivate</button>`;

      const statusPill = t.active
        ? `<span class="status-pill status-confirmed">active</span>`
        : `<span class="status-pill status-cancelled">inactive</span>`;

      return `
      <div class="booking-card">
        <div class="booking-info">
          <div class="booking-row-1">
            <span class="booking-table">${escapeHtml(t.name)}</span>
            ${statusPill}
          </div>
          <div class="booking-row-2">
            <span>${escapeHtml(t.zone)}</span>
            <span>·</span>
            <span>Up to ${t.capacity} guests</span>
          </div>
        </div>
        <div class="booking-actions">${actions}</div>
      </div>
    `;
    })
    .join("");

  tablesList.querySelectorAll("[data-action]").forEach((btn) => {
    btn.addEventListener("click", () =>
      toggleTable(btn.dataset.id, btn.dataset.action),
    );
  });
}

async function toggleTable(id, action) {
  try {
    const res = await authFetch(
      `${DASH_API_BASE}/api/admin/tables/${id}/${action}`,
      {
        method: "PATCH",
      },
    );
    if (!res.ok) throw new Error(`Failed to ${action}.`);
    await loadTables();
  } catch (err) {
    alert(err.message);
  }
}

// ─────────────────────────────────────────────
// INITIALIZE DASHBOARD ON LOAD
// ─────────────────────────────────────────────
async function initDashboard() {
  await loadDashboard();
  await loadTables();
}

initDashboard();
