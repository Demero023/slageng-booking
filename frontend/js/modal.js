const dialog = document.querySelector("#booking-dialog");
const bookingForm = document.querySelector("#booking-form");
const bookingMessage = document.querySelector("#booking-message");

document.querySelector("#open-booking")?.addEventListener("click", () => dialog?.showModal());
document.querySelector("#close-booking")?.addEventListener("click", () => dialog?.close());
dialog?.addEventListener("click", (event) => {
  if (event.target === dialog) dialog.close();
});

bookingForm?.addEventListener("submit", async (event) => {
  event.preventDefault();
  if (!bookingForm.reportValidity()) return;
  bookingMessage.textContent = "Sending your request…";
  const booking = Object.fromEntries(new FormData(bookingForm).entries());
  booking.guests = Number(booking.guests);

  try {
    await createBooking(booking);
    bookingMessage.textContent = "Request sent. We’ll be in touch soon.";
    bookingForm.reset();
  } catch (error) {
    bookingMessage.textContent = `${error.message} Please try again later.`;
  }
});
