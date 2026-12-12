const API_BASE_URL = "https://slageng-booking.onrender.com";

async function getTables() {
  const res = await fetch(`${API_BASE_URL}/api/tables`);
  if (!res.ok) throw new Error("Could not load tables.");
  return res.json();
}

async function createBooking(booking) {
  const res = await fetch(`${API_BASE_URL}/api/bookings`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(booking),
  });

  const data = await res.json().catch(() => ({}));

  if (!res.ok) {
    throw new Error(data.error || `Booking failed (${res.status})`);
  }
  return data;
}
