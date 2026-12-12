const TOKEN_KEY = "slageng_admin_token";
const AUTH_API_BASE = "https://slageng-booking.onrender.com";

function logout() {
  localStorage.removeItem(TOKEN_KEY);
  window.location.href = "index.html";
}

const loginForm = document.querySelector("#login-form");
if (loginForm) {
  if (localStorage.getItem(TOKEN_KEY)) {
    window.location.href = "dashboard.html";
  }

  loginForm.addEventListener("submit", async (e) => {
    e.preventDefault();
    const btn = document.querySelector("#login-btn");
    const msg = document.querySelector("#login-message");

    const username = document.querySelector("#username").value.trim();
    const password = document.querySelector("#password").value;

    msg.textContent = "Signing in…";
    msg.className = "form-message";
    btn.disabled = true;

    try {
      const res = await fetch(`${AUTH_API_BASE}/api/auth/login`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ username, password }),
      });

      if (!res.ok) {
        msg.textContent = "Invalid username or password.";
        msg.className = "form-message error";
        btn.disabled = false;
        return;
      }

      const data = await res.json();
      localStorage.setItem(TOKEN_KEY, data.token);
      window.location.href = "dashboard.html";
    } catch (err) {
      msg.textContent = "Could not reach the server.";
      msg.className = "form-message error";
      btn.disabled = false;
    }
  });
}
