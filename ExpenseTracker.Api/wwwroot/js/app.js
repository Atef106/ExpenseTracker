// Shared helpers for the ExpenseTracker UI. No frameworks, no build step.

const App = {
  async request(method, path, body) {
    const options = {
      method,
      credentials: 'same-origin',
      headers: { 'Content-Type': 'application/json' }
    };
    if (body !== undefined) {
      options.body = JSON.stringify(body);
    }

    const response = await fetch(path, options);

    if (response.status === 401) {
      window.location.href = '/login.html';
      throw new Error('Not signed in');
    }

    let data = null;
    const text = await response.text();
    if (text) {
      try { data = JSON.parse(text); } catch { data = text; }
    }

    if (!response.ok) {
      const error = new Error((data && data.message) || `Request failed (${response.status})`);
      error.status = response.status;
      error.data = data;
      throw error;
    }

    return data;
  },

  get(path) { return this.request('GET', path); },
  post(path, body) { return this.request('POST', path, body); },
  put(path, body) { return this.request('PUT', path, body); },
  del(path) { return this.request('DELETE', path); },

  money(value) {
    return new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' }).format(value || 0);
  },

  date(value) {
    if (!value) return '';
    return new Date(value + 'T00:00:00').toLocaleDateString('en-GB', {
      day: '2-digit', month: 'short', year: 'numeric'
    });
  },

  today() {
    const now = new Date();
    const offset = now.getTimezoneOffset();
    return new Date(now.getTime() - offset * 60000).toISOString().slice(0, 10);
  },

  escape(value) {
    return String(value ?? '').replace(/[&<>"']/g, ch => ({
      '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'
    }[ch]));
  },

  initials(email) {
    return (email || '?').slice(0, 2).toUpperCase();
  },

  showAlert(id, message, kind = 'error') {
    const box = document.getElementById(id);
    if (!box) return;
    box.textContent = message;
    box.className = `alert ${kind} show`;
  },

  hideAlert(id) {
    const box = document.getElementById(id);
    if (box) box.className = 'alert';
  }
};
