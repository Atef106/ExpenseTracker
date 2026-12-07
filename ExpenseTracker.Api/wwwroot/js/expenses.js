// Expenses page: list, add, edit and delete the signed-in user's expenses.

let currentUser = null;
let categories = [];
let expenses = [];
let editingId = null;

const els = {
  avatar: document.getElementById('avatar'),
  email: document.getElementById('user-email'),
  roleBadge: document.getElementById('role-badge'),
  adminLink: document.getElementById('admin-link'),
  logout: document.getElementById('logout'),
  form: document.getElementById('expense-form'),
  formTitle: document.getElementById('form-title'),
  date: document.getElementById('date'),
  description: document.getElementById('description'),
  category: document.getElementById('category'),
  amount: document.getElementById('amount'),
  submit: document.getElementById('submit'),
  cancel: document.getElementById('cancel'),
  rows: document.getElementById('rows'),
  empty: document.getElementById('empty'),
  tableWrap: document.getElementById('table-wrap'),
  ownerCol: document.getElementById('owner-col'),
  tableCaption: document.getElementById('table-caption'),
  statTotal: document.getElementById('stat-total'),
  statCount: document.getElementById('stat-count'),
  statCategory: document.getElementById('stat-category'),
  pageTitle: document.getElementById('page-title'),
  pageSubtitle: document.getElementById('page-subtitle')
};

async function start() {
  currentUser = await App.get('/api/auth/me');

  els.email.textContent = currentUser.email;
  els.avatar.textContent = App.initials(currentUser.displayName || currentUser.email);
  els.roleBadge.style.display = currentUser.isAdmin ? '' : 'none';
  els.adminLink.style.display = currentUser.isAdmin ? '' : 'none';
  els.ownerCol.style.display = currentUser.isAdmin ? '' : 'none';

  if (currentUser.isAdmin) {
    els.pageTitle.textContent = 'All expenses';
    els.pageSubtitle.textContent = 'Admin view: every expense from every user.';
    els.tableCaption.textContent = 'Showing all users';
  }

  els.date.value = App.today();

  categories = await App.get('/api/categories');
  els.category.innerHTML = categories
    .map(c => `<option value="${c.id}">${App.escape(c.name)}</option>`)
    .join('');

  await loadExpenses();
}

async function loadExpenses() {
  expenses = await App.get('/api/expenses');
  render();
}

function render() {
  const total = expenses.reduce((sum, e) => sum + e.amount, 0);
  els.statTotal.textContent = App.money(total);
  els.statCount.textContent = expenses.length;

  const byCategory = {};
  expenses.forEach(e => {
    byCategory[e.categoryName] = (byCategory[e.categoryName] || 0) + e.amount;
  });
  const top = Object.entries(byCategory).sort((a, b) => b[1] - a[1])[0];
  els.statCategory.textContent = top ? top[0] : '—';

  if (expenses.length === 0) {
    els.tableWrap.style.display = 'none';
    els.empty.style.display = '';
    return;
  }

  els.tableWrap.style.display = '';
  els.empty.style.display = 'none';

  els.rows.innerHTML = expenses.map(expense => `
    <tr>
      <td class="muted">${App.date(expense.date)}</td>
      <td>${App.escape(expense.description)}</td>
      <td><span class="pill">${App.escape(expense.categoryName)}</span></td>
      <td class="muted mono" style="${currentUser.isAdmin ? '' : 'display:none'}">${App.escape(expense.userEmail)}</td>
      <td class="amount" style="text-align:right">${App.money(expense.amount)}</td>
      <td>
        <div class="row-actions">
          <button class="btn-ghost btn-sm" data-edit="${expense.id}">Edit</button>
          <button class="btn-danger btn-sm" data-delete="${expense.id}">Delete</button>
        </div>
      </td>
    </tr>
  `).join('');
}

function startEdit(expense) {
  editingId = expense.id;
  els.formTitle.textContent = 'Edit expense';
  els.date.value = expense.date;
  els.description.value = expense.description;
  els.category.value = String(expense.categoryId);
  els.amount.value = expense.amount;
  els.submit.textContent = 'Save changes';
  els.cancel.style.display = '';
  els.description.focus();
}

function resetForm() {
  editingId = null;
  els.formTitle.textContent = 'Add an expense';
  els.form.reset();
  els.date.value = App.today();
  if (categories.length > 0) {
    els.category.value = String(categories[0].id);
  }
  els.submit.textContent = 'Add';
  els.cancel.style.display = 'none';
}

els.form.addEventListener('submit', async event => {
  event.preventDefault();
  App.hideAlert('alert');

  const payload = {
    amount: parseFloat(els.amount.value),
    description: els.description.value.trim(),
    date: els.date.value || App.today(),
    categoryId: parseInt(els.category.value, 10)
  };

  if (!payload.description) {
    App.showAlert('alert', 'Add a short description.');
    return;
  }

  if (!(payload.amount > 0)) {
    App.showAlert('alert', 'The amount must be greater than zero.');
    return;
  }

  els.submit.disabled = true;

  try {
    if (editingId === null) {
      await App.post('/api/expenses', payload);
      App.showAlert('alert', 'Expense added.', 'ok');
    } else {
      await App.put(`/api/expenses/${editingId}`, payload);
      App.showAlert('alert', 'Expense updated.', 'ok');
    }

    resetForm();
    await loadExpenses();
  } catch (error) {
    App.showAlert('alert', error.message);
  } finally {
    els.submit.disabled = false;
  }
});

els.cancel.addEventListener('click', () => {
  resetForm();
  App.hideAlert('alert');
});

els.rows.addEventListener('click', async event => {
  const editButton = event.target.closest('[data-edit]');
  if (editButton) {
    const expense = expenses.find(e => e.id === Number(editButton.dataset.edit));
    if (expense) startEdit(expense);
    return;
  }

  const deleteButton = event.target.closest('[data-delete]');
  if (deleteButton) {
    const id = Number(deleteButton.dataset.delete);
    const expense = expenses.find(e => e.id === id);
    if (!expense) return;

    if (!confirm(`Delete "${expense.description}" (${App.money(expense.amount)})?`)) {
      return;
    }

    try {
      await App.del(`/api/expenses/${id}`);
      if (editingId === id) resetForm();
      App.showAlert('alert', 'Expense deleted.', 'ok');
      await loadExpenses();
    } catch (error) {
      App.showAlert('alert', error.message);
    }
  }
});

els.logout.addEventListener('click', async () => {
  try {
    await App.post('/api/auth/logout');
  } catch {
    // The cookie may already be gone; either way the user lands on the login page.
  }
  window.location.href = '/login.html';
});

start().catch(error => {
  if (error.status === 403) {
    window.location.href = '/expenses.html';
    return;
  }
  App.showAlert('alert', error.message || 'Could not load the page.');
});
