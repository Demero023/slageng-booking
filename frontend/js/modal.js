const dialog = document.querySelector("#booking-dialog");
const bookingForm = document.querySelector("#booking-form");
const bookingMsg = document.querySelector("#booking-message");
const tableSelect = document.querySelector("#booking-table");
const submitBtn = document.querySelector("#submit-booking");

// Open/close modal
document.querySelector("#open-booking")?.addEventListener("click", async () => {
  await populateTables();
  dialog.showModal();
});
document
  .querySelector("#close-booking")
  ?.addEventListener("click", () => dialog.close());
dialog?.addEventListener("click", (e) => {
  if (e.target === dialog) dialog.close();
});

// Load tables into the dropdown
async function populateTables() {
  if (tableSelect.options.length > 1) return; // already loaded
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

// Handle form submit
bookingForm?.addEventListener("submit", async (e) => {
  e.preventDefault();
  if (!bookingForm.reportValidity()) return;

  setLoading(true);
  showMessage("Sending your booking…", "");

  const data = Object.fromEntries(new FormData(bookingForm).entries());
  const booking = {
    tableId: Number(data.tableId),
    name: data.name.trim(),
    phone: data.phone.trim(),
    bookingDate: data.bookingDate,
  };

  try {
    await createBooking(booking);
    showMessage("✅ Booking confirmed! See you soon.", "success");
    setTimeout(() => {
      dialog.close();
      bookingForm.reset();
    }, 1500);
  } catch (err) {
    showMessage(`❌ ${err.message}`, "error");
  } finally {
    setLoading(false);
  }
});

function showMessage(text, kind) {
  bookingMsg.textContent = text;
  bookingMsg.className = "form-message" + (kind ? ` ${kind}` : "");
}

function setLoading(isLoading) {
  submitBtn.disabled = isLoading;
  submitBtn.textContent = isLoading ? "Sending…" : "Confirm Booking";
}
