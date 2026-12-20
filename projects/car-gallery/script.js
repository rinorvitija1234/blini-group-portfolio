const themeToggle = document.getElementById('themeToggle');
const form = document.getElementById('contactForm');
const formResponse = document.getElementById('formResponse');

const storedTheme = localStorage.getItem('lamboTheme');
if (storedTheme) {
  document.documentElement.setAttribute('data-theme', storedTheme);
  themeToggle.textContent = storedTheme === 'light' ? 'Dark Mode' : 'Light Mode';
}

themeToggle.addEventListener('click', () => {
  const current = document.documentElement.getAttribute('data-theme');
  const nextTheme = current === 'light' ? 'dark' : 'light';
  document.documentElement.setAttribute('data-theme', nextTheme);
  localStorage.setItem('lamboTheme', nextTheme);
  themeToggle.textContent = nextTheme === 'light' ? 'Dark Mode' : 'Light Mode';
});

form.addEventListener('submit', (event) => {
  event.preventDefault();
  const name = document.getElementById('name').value.trim();
  const email = document.getElementById('email').value.trim();
  const message = document.getElementById('message').value.trim();

  if (!name || !email || !message) {
    formResponse.textContent = 'Ju lutem plotësoni të gjitha fushat.';
    return;
  }

  formResponse.textContent = `Faleminderit, ${name}! Mesazhi juaj u dërgua me sukses.`;
  form.reset();
});
