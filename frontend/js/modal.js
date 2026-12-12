const dialog = document.querySelector("#booking-dialog");
const bookingForm = document.querySelector("#booking-form");
const bookingMsg = document.querySelector("#booking-message");
const tableSelect = document.querySelector("#booking-table");
const submitBtn = document.querySelector("#submit-booking");
const successBox = document.querySelector("#booking-success");

// ── Open modal ──
document.querySelector("#open-booking")?.addEventListener("click", async () => {
  await populateTables();
  successBox.hidden = true;
  bookingForm.style.display = "";
  dialog.showModal();
});

// ── Close modal (X button) ──
document
  .querySelector("#close-booking")
  ?.addEventListener("click", () => dialog.close());

// ── Close modal (click backdrop) ──
dialog?.addEventListener("click", (e) => {
  if (e.target === dialog && window.innerWidth > 540) {
    dialog.close();
  }
});

// ── Done button in success box ──
document
  .querySelector("#done-btn")
  ?.addEventListener("click", () => dialog.close());

// ── Reset on close ──
dialog?.addEventListener("close", () => {
  bookingForm.reset();
  bookingForm.style.display = "";
  successBox.hidden = true;
  showMessage("", "");
});

// ── Load tables ──
async function populateTables() {
  if (tableSelect.options.length > 1) return;
  try {
    const tables = await getTables();
    tableSelect.innerHTML = '<option value="">— Select a table —</option>';
    for (const t of tables) {
      const opt = document.createElement("option");
      opt.value = t.id;
      opt.textContent = `${t.name} · ${t.zone} · up to ${t.capacity}`;
      tableSelect.appendChild(opt);
    }
  } catch (err) {
    tableSelect.innerHTML = `<option value="">Failed to load tables</option>`;
    showMessage(err.message, "error");
  }
}

// ── Submit ──
bookingForm?.addEventListener("submit", async (e) => {
  e.preventDefault();
  if (!bookingForm.reportValidity()) return;

  setLoading(true);
  showMessage("Sending your booking…", "");
  successBox.hidden = true;

  const data = Object.fromEntries(new FormData(bookingForm).entries());
  const booking = {
    tableId: Number(data.tableId),
    name: data.name.trim(),
    phone: data.phone.trim(),
    bookingDate: data.bookingDate,
  };

  try {
    await createBooking(booking);

    // Hide the form, show success (outside the form now)
    bookingForm.style.display = "none";
    successBox.hidden = false;

    // Auto-close after 4 seconds
    setTimeout(() => {
      if (dialog.open) dialog.close();
    }, 4000);
  } catch (err) {
    showMessage(`❌ ${err.message}`, "error");
  } finally {
    setLoading(false);
  }
});

// ── Helpers ──
function showMessage(text, kind) {
  bookingMsg.textContent = text;
  bookingMsg.className = "form-message" + (kind ? ` ${kind}` : "");
}

function setLoading(isLoading) {
  submitBtn.disabled = isLoading;
  submitBtn.textContent = isLoading ? "Sending…" : "Confirm Booking";
}
