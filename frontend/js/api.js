// Set this to the URL where the ASP.NET API is running.
const API_BASE_URL = "http://localhost:5000";

async function getBookings() {
  const response = await fetch(`${API_BASE_URL}/api/bookings`);
  if (!response.ok) throw new Error("Could not load bookings.");
  return response.json();
}

async function createBooking(booking) {
  const response = await fetch(`${API_BASE_URL}/api/bookings`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(booking)
  });
  if (!response.ok) throw new Error("Could not send booking request.");
  return response.json();
}

document.addEventListener("DOMContentLoaded", async () => {
  const list = document.querySelector("#booking-list");
  const status = document.querySelector("#admin-status");
  if (!list || !status) return;

  try {
    const bookings = await getBookings();
    if (bookings.length === 0) {
      status.textContent = "No booking requests yet.";
      return;
    }
    list.innerHTML = bookings.map((booking) => `
      <tr>
        <td>${escapeHtml(booking.name ?? "")}</td>
        <td>${escapeHtml(booking.checkIn ?? "")} – ${escapeHtml(booking.checkOut ?? "")}</td>
        <td>${escapeHtml(String(booking.guests ?? ""))}</td>
        <td>${escapeHtml(booking.status ?? "Pending")}</td>
      </tr>`).join("");
    status.textContent = "";
  } catch (error) {
    status.textContent = `${error.message} Check that the API is running.`;
  }
});

function escapeHtml(value) {
  return value.replace(/[&<>"']/g, (character) => ({
    "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
  })[character]);
}
