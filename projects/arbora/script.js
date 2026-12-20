const nav = document.querySelector(".nav");
const toggle = document.querySelector(".menu-toggle");
const navLinks = document.querySelectorAll(".nav-links a");
const form = document.querySelector("#reservationForm");
const formMessage = document.querySelector("#formMessage");
const dateInput = document.querySelector('input[name="date"]');

if (dateInput) {
  const today = new Date().toISOString().split("T")[0];
  dateInput.min = today;
}

toggle?.addEventListener("click", () => {
  const isOpen = nav.classList.toggle("open");
  toggle.setAttribute("aria-expanded", String(isOpen));
});

navLinks.forEach((link) => {
  link.addEventListener("click", () => {
    nav.classList.remove("open");
    toggle?.setAttribute("aria-expanded", "false");
  });
});

form?.addEventListener("submit", (event) => {
  event.preventDefault();

  const data = new FormData(form);
  const name = data.get("name");
  const date = data.get("date");
  const time = data.get("time");

  formMessage.textContent = `Faleminderit, ${name}. Kerkesa per ${date} ne ${time} u regjistrua.`;
  form.reset();

  if (dateInput) {
    dateInput.min = new Date().toISOString().split("T")[0];
  }
});
