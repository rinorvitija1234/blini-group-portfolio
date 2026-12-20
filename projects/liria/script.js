const header = document.querySelector("[data-header]");
const nav = document.querySelector("[data-nav]");
const navToggle = document.querySelector("[data-nav-toggle]");
const tabs = document.querySelectorAll("[data-filter]");
const cards = document.querySelectorAll("[data-category]");
const form = document.querySelector("[data-reservation-form]");
const formMessage = document.querySelector("[data-form-message]");
const dateInput = document.querySelector('input[name="date"]');

const setHeaderState = () => {
  header.classList.toggle("is-scrolled", window.scrollY > 20);
};

setHeaderState();
window.addEventListener("scroll", setHeaderState, { passive: true });

navToggle.addEventListener("click", () => {
  const isOpen = nav.classList.toggle("is-open");
  navToggle.setAttribute("aria-expanded", String(isOpen));
});

nav.querySelectorAll("a").forEach((link) => {
  link.addEventListener("click", () => {
    nav.classList.remove("is-open");
    navToggle.setAttribute("aria-expanded", "false");
  });
});

tabs.forEach((tab) => {
  tab.addEventListener("click", () => {
    const filter = tab.dataset.filter;

    tabs.forEach((item) => item.classList.remove("active"));
    tab.classList.add("active");

    cards.forEach((card) => {
      const shouldShow = filter === "all" || card.dataset.category === filter;
      card.classList.toggle("is-hidden", !shouldShow);
    });
  });
});

if (dateInput) {
  const today = new Date();
  const isoDate = today.toISOString().split("T")[0];
  dateInput.min = isoDate;
}

form.addEventListener("submit", (event) => {
  event.preventDefault();

  const data = new FormData(form);
  const name = String(data.get("name") || "").trim();
  const phone = String(data.get("phone") || "").trim();
  const date = String(data.get("date") || "");
  const time = String(data.get("time") || "");
  const guests = String(data.get("guests") || "");

  if (!name || !phone || !date || !time || !guests) {
    formMessage.textContent = "Ju lutem plotesoni fushat e nevojshme.";
    formMessage.style.color = "#6f263d";
    return;
  }

  formMessage.textContent = `Faleminderit, ${name}. Kerkesa per rezervim u regjistrua dhe do te konfirmohet me telefon.`;
  formMessage.style.color = "#17483c";
  form.reset();
  dateInput.min = new Date().toISOString().split("T")[0];
});
