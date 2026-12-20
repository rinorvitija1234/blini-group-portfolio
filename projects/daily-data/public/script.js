document.addEventListener('DOMContentLoaded', () => {
  const form = document.getElementById('entryForm');
  const entriesDiv = document.getElementById('entries');

  // Load entries on page load
  loadEntries();

  // Handle form submission
  form.addEventListener('submit', async (e) => {
    e.preventDefault();
    const date = document.getElementById('date').value;
    const title = document.getElementById('title').value;
    const content = document.getElementById('content').value;

    await addEntry({ date, title, content });
    form.reset();
    loadEntries();
  });

  async function loadEntries() {
    try {
      const response = await fetch('/api/days');
      const entries = await response.json();
      displayEntries(entries);
    } catch (error) {
      console.error('Error loading entries:', error);
    }
  }

  function displayEntries(entries) {
    entriesDiv.innerHTML = '';
    entries.forEach(entry => {
      const entryDiv = document.createElement('div');
      entryDiv.className = 'entry';
      entryDiv.innerHTML = `
        <h3>${entry.title}</h3>
        <p><strong>Date:</strong> ${entry.date}</p>
        <p>${entry.content}</p>
        <div class="actions">
          <button onclick="editEntry(${entry.id})">Edit</button>
          <button onclick="deleteEntry(${entry.id})">Delete</button>
        </div>
      `;
      entriesDiv.appendChild(entryDiv);
    });
  }

  async function addEntry(entry) {
    try {
      await fetch('/api/days', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(entry)
      });
    } catch (error) {
      console.error('Error adding entry:', error);
    }
  }

  window.editEntry = async (id) => {
    // For simplicity, prompt for new values
    const newTitle = prompt('New title:');
    const newContent = prompt('New content:');
    if (newTitle && newContent) {
      try {
        await fetch(`/api/days/${id}`, {
          method: 'PUT',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ date: new Date().toISOString().split('T')[0], title: newTitle, content: newContent })
        });
        loadEntries();
      } catch (error) {
        console.error('Error editing entry:', error);
      }
    }
  };

  window.deleteEntry = async (id) => {
    if (confirm('Are you sure you want to delete this entry?')) {
      try {
        await fetch(`/api/days/${id}`, { method: 'DELETE' });
        loadEntries();
      } catch (error) {
        console.error('Error deleting entry:', error);
      }
    }
  };
});
