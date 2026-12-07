// Admin page: every account with its roles and spending totals.

async function start() {
  const me = await App.get('/api/auth/me');

  if (!me.isAdmin) {
    window.location.href = '/expenses.html';
    return;
  }

  document.getElementById('user-email').textContent = me.email;
  document.getElementById('avatar').textContent = App.initials(me.displayName || me.email);

  const users = await App.get('/api/admin/users');

  const totalExpenses = users.reduce((sum, u) => sum + u.expenseCount, 0);
  const totalAmount = users.reduce((sum, u) => sum + u.totalAmount, 0);

  document.getElementById('stat-users').textContent = users.length;
  document.getElementById('stat-expenses').textContent = totalExpenses;
  document.getElementById('stat-total').textContent = App.money(totalAmount);

  const rows = document.getElementById('rows');
  const empty = document.getElementById('empty');

  if (users.length === 0) {
    rows.innerHTML = '';
    empty.style.display = '';
    return;
  }

  rows.innerHTML = users.map(user => `
    <tr>
      <td>${App.escape(user.email)}</td>
      <td>${App.escape(user.displayName || '—')}</td>
      <td>
        ${user.roles.map(role => `<span class="pill ${role === 'Admin' ? 'admin' : ''}">${App.escape(role)}</span>`).join(' ') || '<span class="muted">—</span>'}
      </td>
      <td style="text-align:right">${user.expenseCount}</td>
      <td class="amount" style="text-align:right">${App.money(user.totalAmount)}</td>
      <td class="muted">${App.date(user.createdAt.slice(0, 10))}</td>
    </tr>
  `).join('');
}

document.getElementById('logout').addEventListener('click', async () => {
  try {
    await App.post('/api/auth/logout');
  } catch {
    // Ignore: the user is going to the login page either way.
  }
  window.location.href = '/login.html';
});

start().catch(error => {
  App.showAlert('alert', error.message || 'Could not load the page.');
});
