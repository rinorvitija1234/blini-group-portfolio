// 1. Dark mode toggle
const themeBtn = document.getElementById('themeToggle');
if (themeBtn) {
  themeBtn.addEventListener('click', () => {
    document.body.classList.toggle('dark-mode');
    themeBtn.textContent = document.body.classList.contains('dark-mode')
      ? 'Light Mode'
      : 'Dark Mode';
  });
}

// 2. Expandable project cards + simple form message
document.addEventListener('DOMContentLoaded', () => {

  // Expand buttons
  const expandButtons = document.querySelectorAll('.expand-btn');
  expandButtons.forEach(btn => {
    btn.addEventListener('click', () => {
      const extra = btn.nextElementSibling;
      extra.classList.toggle('hidden');
      btn.textContent = extra.classList.contains('hidden')
        ? 'Read more'
        : 'Show less';
    });
  });

  // Contact form (fake – shows message)
  const form = document.getElementById('contactForm');
  if (form) {
    form.addEventListener('submit', (e) => {
      e.preventDefault();
      document.getElementById('formMessage').textContent =
        "Thank you! Your message has been sent (simulation).";
      form.reset();
    });
  }

});
