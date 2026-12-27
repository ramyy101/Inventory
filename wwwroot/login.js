const form = document.querySelector("form");
form.onsubmit = async (event) => {
  event.preventDefault();
  const submit = form.querySelector("button");
  const error = form.querySelector(".error");
  submit.disabled = true;
  try {
    const response = await fetch("/session", {
      method: "POST",
      headers: { "Content-Type": "application/json", "X-Stockroom": "1" },
      body: JSON.stringify({ password: form.elements.password.value }),
    });
    if (response.ok) {
      location.replace("/");
      return;
    }
    error.textContent =
      response.status === 429
        ? "Too many attempts. Try again in one minute."
        : "Sign-in failed. Check the password.";
  } catch {
    error.textContent = "Server unavailable. Try again.";
  } finally {
    form.reset();
    submit.disabled = false;
  }
};
